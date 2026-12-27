
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Services;

public class PlanGeneratorService
{
    private readonly AppDbContext _db;

    private const int MaxSearchNodes = 200000;

    public PlanGeneratorService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(List<GeneratedPlanResponse> Plans, string? Error)>
        GenerateAsync(GeneratePlanRequest request)
    {
        if (request.SelectedCourseIds == null ||
            request.SelectedCourseIds.Count == 0)
            return (new(), "حداقل یک درس باید انتخاب شود.");

        if (request.AcademicTermId == Guid.Empty ||
            request.AcademicProgramId == Guid.Empty)
            return (new(), "نیمسال یا رشته تحصیلی مشخص نشده است.");

        if (request.SelectedCourseIds.Any(x => x == Guid.Empty) ||
            request.SelectedCourseIds.Distinct().Count() !=
            request.SelectedCourseIds.Count)
            return (new(), "فهرست دروس انتخابی نامعتبر یا دارای تکرار است.");

        if (request.PassedCourseIds == null ||
            request.PassedCourseIds.Any(x => x == Guid.Empty) ||
            request.PassedCourseIds.Distinct().Count() !=
            request.PassedCourseIds.Count)
            return (new(), "فهرست دروس پاس‌شده نامعتبر یا دارای تکرار است.");

        if (request.MinCredits < 1 ||
            request.MaxCredits > 30 ||
            request.MinCredits > request.MaxCredits)
            return (new(), "محدوده واحدهای انتخابی نامعتبر است.");

        if (request.PreferredTimeSlots == null ||
            request.PreferredTimeSlots.Any(x =>
                x.StartTime >= x.EndTime))
            return (new(), "بازه زمانی ترجیحی نامعتبر است.");

        if (request.PreferredGroups == null ||
            request.PreferredGroups.Any(x =>
                x.GroupId == Guid.Empty ||
                x.Rating < 1 ||
                x.Rating > 5))
            return (new(), "اولویت گروه‌های درسی نامعتبر است.");

        if (request.PreferredGroups
            .GroupBy(x => x.GroupId)
            .Any(x => x.Count() > 1))
            return (new(), "برای یک گروه بیش از یک اولویت ثبت شده است.");

        if (request.PreferredDays == null ||
            request.PreferredDays.Any(x =>
                !Enum.IsDefined(typeof(WeekDay), x)))
            return (new(), "روزهای انتخاب‌شده نامعتبر هستند.");

        var selectedIds = request.SelectedCourseIds.ToHashSet();
        var passedIds = request.PassedCourseIds.ToHashSet();

        if (selectedIds.Overlaps(passedIds))
            return (new(),
                "یک درس نمی‌تواند هم‌زمان انتخاب‌شده و پاس‌شده باشد.");

        var term = await _db.AcademicTerms
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == request.AcademicTermId);

        if (term == null)
            return (new(), "نیمسال تحصیلی موردنظر وجود ندارد.");

        var program = await _db.AcademicPrograms
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == request.AcademicProgramId);

        if (program == null || !program.IsActive)
            return (new(), "رشته تحصیلی موردنظر وجود ندارد یا غیرفعال است.");

        if (term.UniversityId == null ||
            term.UniversityId != program.UniversityId)
            return (new(),
                "نیمسال و رشته انتخاب‌شده متعلق به یک دانشگاه نیستند.");

        var courses = await _db.ProgramCourses
            .AsNoTracking()
            .Where(x =>
                selectedIds.Contains(x.Id) &&
                x.AcademicProgramId == request.AcademicProgramId &&
                x.IsActive &&
                x.Offerings.Any(o =>
                    o.AcademicTermId == request.AcademicTermId &&
                    o.IsActive))
            .Include(x => x.CatalogCourse)
            .ToListAsync();

        if (courses.Count != selectedIds.Count)
            return (new(),
                "بعضی از دروس انتخاب‌شده وجود ندارند یا در این نیمسال ارائه نشده‌اند.");

        var courseDictionary = courses.ToDictionary(x => x.Id);

        if (passedIds.Count > 0)
        {
            var validPassedCount = await _db.ProgramCourses
                .AsNoTracking()
                .CountAsync(x =>
                    passedIds.Contains(x.Id) &&
                    x.AcademicProgramId == request.AcademicProgramId);

            if (validPassedCount != passedIds.Count)
                return (new(),
                    "بعضی از دروس پاس‌شده متعلق به رشته انتخاب‌شده نیستند.");
        }

        var relations = await _db.ProgramCourseRelations
            .AsNoTracking()
            .Where(x =>
                x.ProgramCourse.AcademicProgramId ==
                    request.AcademicProgramId &&
                x.RelatedProgramCourse.AcademicProgramId ==
                    request.AcademicProgramId &&
                (selectedIds.Contains(x.ProgramCourseId) ||
                 selectedIds.Contains(x.RelatedProgramCourseId)))
            .ToListAsync();

        foreach (var relation in relations)
        {
            if (relation.Type == CourseRelationType.Prerequisite &&
                selectedIds.Contains(relation.ProgramCourseId) &&
                !passedIds.Contains(relation.RelatedProgramCourseId))
            {
                var courseName =
                    courseDictionary[relation.ProgramCourseId]
                        .CatalogCourse.Title;

                return (new(),
                    $"پیش‌نیاز درس «{courseName}» پاس نشده است.");
            }

            if (relation.Type == CourseRelationType.Corequisite)
            {
                var firstSelected =
                    selectedIds.Contains(relation.ProgramCourseId);

                var secondSelected =
                    selectedIds.Contains(relation.RelatedProgramCourseId);

                if (firstSelected && secondSelected)
                    continue;

                if (firstSelected &&
                    !passedIds.Contains(relation.RelatedProgramCourseId))
                {
                    var name =
                        courseDictionary[relation.ProgramCourseId]
                            .CatalogCourse.Title;

                    return (new(),
                        $"هم‌نیاز درس «{name}» باید قبلاً پاس شده یا در همین نیمسال انتخاب شود.");
                }

                if (secondSelected &&
                    !passedIds.Contains(relation.ProgramCourseId))
                {
                    var name =
                        courseDictionary[relation.RelatedProgramCourseId]
                            .CatalogCourse.Title;

                    return (new(),
                        $"هم‌نیاز درس «{name}» باید قبلاً پاس شده یا در همین نیمسال انتخاب شود.");
                }
            }
        }

        var groups = await _db.CourseGroups
            .AsNoTracking()
            .Where(x =>
                x.TermCourseOffering != null &&
                selectedIds.Contains(
                    x.TermCourseOffering.ProgramCourseId) &&
                x.TermCourseOffering.AcademicTermId ==
                    request.AcademicTermId &&
                x.TermCourseOffering.IsActive &&
                x.TermCourseOffering.ProgramCourse.AcademicProgramId ==
                    request.AcademicProgramId &&
                x.TermCourseOffering.ProgramCourse.IsActive)
            .Include(x => x.TermCourseOffering)
                .ThenInclude(x => x!.ProgramCourse)
                    .ThenInclude(x => x.CatalogCourse)
            .Include(x => x.Meetings)
            .Include(x => x.Instructor)
            .ToListAsync();

        groups = groups
            .Where(group =>
                group.Meetings.Any() &&
                group.Meetings.All(meeting =>
                    meeting.StartTime < meeting.EndTime) &&
                !group.Meetings
                    .GroupBy(meeting => meeting.DayOfWeek)
                    .Any(day =>
                    {
                        var ordered = day
                            .OrderBy(x => x.StartTime)
                            .ToList();

                        for (var i = 1; i < ordered.Count; i++)
                        {
                            if (ordered[i].StartTime <
                                ordered[i - 1].EndTime)
                                return true;
                        }

                        return false;
                    }))
            .ToList();

        var groupsByCourse = groups
            .GroupBy(x => x.TermCourseOffering!.ProgramCourseId)
            .ToDictionary(x => x.Key, x => x.ToList());

        foreach (var course in courses)
        {
            if (!groupsByCourse.TryGetValue(course.Id, out var courseGroups) ||
                courseGroups.Count == 0)
                return (new(),
                    $"برای درس {course.CatalogCourse.Title} هیچ گروه دارای برنامه زمانی معتبر تعریف نشده است.");
        }

        var preferredGroupIds = request.PreferredGroups
            .Select(x => x.GroupId)
            .ToHashSet();

        var existingGroupIds = groups
            .Select(x => x.Id)
            .ToHashSet();

        if (preferredGroupIds.Any(x =>
            !existingGroupIds.Contains(x)))
            return (new(),
                "یکی از گروه‌های اولویت‌دار وجود ندارد یا متعلق به دروس انتخاب‌شده نیست.");

        var preferences = request.PreferredGroups
            .ToDictionary(x => x.GroupId, x => x.Rating);

        var orderedCourses = courses
            .OrderBy(x => groupsByCourse[x.Id].Count)
            .ThenByDescending(x => x.Credits)
            .ToList();

        var plans = SearchPlans(
            orderedCourses,
            groupsByCourse,
            request,
            preferences,
            true
        );

        if (plans.Count == 0 && preferredGroupIds.Count > 0)
        {
            plans = SearchPlans(
                orderedCourses,
                groupsByCourse,
                request,
                preferences,
                false
            );
        }

        var result = plans
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.TotalCredits)
            .Take(3)
            .ToList();

        for (var i = 0; i < result.Count; i++)
            result[i].Rank = i + 1;

        if (result.Count == 0)
            return (new(),
                "هیچ برنامه معتبری با شرایط انتخاب‌شده پیدا نشد. محدودیت واحدها، گروه‌ها و زمان کلاس‌ها را بررسی کنید.");

        return (result, null);
    }

    private List<GeneratedPlanResponse> SearchPlans(
        List<ProgramCourse> courses,
        Dictionary<Guid, List<CourseGroup>> groupsByCourse,
        GeneratePlanRequest request,
        Dictionary<Guid, int> preferences,
        bool preferredOnly)
    {
        var results = new List<GeneratedPlanResponse>();

        var selectedGroups = new List<CourseGroup>();

        var selectedMeetings =
            new List<(ProgramCourse Course, CourseGroup Group, ClassMeeting Meeting)>();

        var nodes = 0;

        void Search(int index, int totalCredits)
        {
            if (++nodes > MaxSearchNodes)
                return;

            if (totalCredits > request.MaxCredits)
                return;

            if (index == courses.Count)
            {
                if (totalCredits < request.MinCredits)
                    return;

                results.Add(BuildPlan(
                    selectedGroups,
                    selectedMeetings,
                    request,
                    preferences,
                    totalCredits
                ));

                return;
            }

            var course = courses[index];
            var candidates = groupsByCourse[course.Id];

            if (preferredOnly)
            {
                var preferredCandidates = candidates
                    .Where(x => preferences.ContainsKey(x.Id))
                    .ToList();

                if (preferredCandidates.Count > 0)
                    candidates = preferredCandidates;
            }

            candidates = candidates
                .OrderByDescending(x =>
                    preferences.TryGetValue(x.Id, out var rating)
                        ? rating
                        : 0)
                .ThenBy(x => x.GroupNumber)
                .ToList();

            foreach (var group in candidates)
            {
                var meetings = group.Meetings.ToList();

                var conflict = meetings.Any(newMeeting =>
                    selectedMeetings.Any(existing =>
                        existing.Meeting.DayOfWeek ==
                            newMeeting.DayOfWeek &&
                        existing.Meeting.StartTime <
                            newMeeting.EndTime &&
                        newMeeting.StartTime <
                            existing.Meeting.EndTime
                    )
                );

                if (conflict)
                    continue;

                selectedGroups.Add(group);

                var addedMeetingCount = meetings.Count;

                foreach (var meeting in meetings)
                {
                    selectedMeetings.Add((
                        course,
                        group,
                        meeting
                    ));
                }

                Search(index + 1, totalCredits + course.Credits);

                selectedMeetings.RemoveRange(
                    selectedMeetings.Count - addedMeetingCount,
                    addedMeetingCount
                );

                selectedGroups.RemoveAt(selectedGroups.Count - 1);
            }
        }

        Search(0, 0);

        return results
            .OrderByDescending(x => x.Score)
            .Take(20)
            .ToList();
    }

    private GeneratedPlanResponse BuildPlan(
        List<CourseGroup> groups,
        List<(ProgramCourse Course, CourseGroup Group, ClassMeeting Meeting)> meetings,
        GeneratePlanRequest request,
        Dictionary<Guid, int> preferences,
        int totalCredits)
    {
        double score = 0;

        foreach (var group in groups)
        {
            if (preferences.TryGetValue(group.Id, out var rating))
                score += rating * 20;
        }

        var preferredDays = request.PreferredDays.ToHashSet();

        foreach (var meeting in meetings)
        {
            if (preferredDays.Contains(meeting.Meeting.DayOfWeek))
                score += 10;

            if (request.PreferredTimeSlots.Any(slot =>
                meeting.Meeting.StartTime >= slot.StartTime &&
                meeting.Meeting.EndTime <= slot.EndTime))
                score += 10;
        }

        var distinctDays = meetings
            .Select(x => x.Meeting.DayOfWeek)
            .Distinct()
            .Count();

        score -= distinctDays * 5;

        foreach (var day in meetings.GroupBy(x =>
            x.Meeting.DayOfWeek))
        {
            var sorted = day
                .OrderBy(x => x.Meeting.StartTime)
                .ToList();

            for (var i = 1; i < sorted.Count; i++)
            {
                var gap = sorted[i].Meeting.StartTime -
                          sorted[i - 1].Meeting.EndTime;

                if (gap.TotalMinutes > 0)
                    score -= gap.TotalMinutes / 60.0;
            }
        }

        return new GeneratedPlanResponse
        {
            TotalCredits = totalCredits,
            Score = Math.Round(score, 2),

            Courses = groups.Select(group =>
            {
                var course = group.TermCourseOffering!.ProgramCourse;

                return new GeneratedCourseResponse
                {
                    ProgramCourseId = course.Id,
                    Code = course.LocalCode,
                    Name = course.CatalogCourse.Title,
                    Credits = course.Credits,
                    GroupId = group.Id,
                    GroupNumber = group.GroupNumber,

                    InstructorName = group.Instructor == null
                        ? null
                        : $"{group.Instructor.FirstName} {group.Instructor.LastName}"
                };
            }).ToList(),

            Meetings = meetings
                .Select(x => new GeneratedMeetingResponse
                {
                    MeetingId = x.Meeting.Id,
                    GroupId = x.Group.Id,
                    CourseName = x.Course.CatalogCourse.Title,
                    DayOfWeek = x.Meeting.DayOfWeek,
                    StartTime = x.Meeting.StartTime,
                    EndTime = x.Meeting.EndTime
                })
                .OrderBy(x => x.DayOfWeek)
                .ThenBy(x => x.StartTime)
                .ToList()
        };
    }
}
