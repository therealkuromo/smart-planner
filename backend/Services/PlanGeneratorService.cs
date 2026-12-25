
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

        if (request.SelectedCourseIds.Distinct().Count() !=
            request.SelectedCourseIds.Count)
            return (new(), "یک درس بیش از یک بار انتخاب شده است.");

        if (request.MinCredits > request.MaxCredits)
            return (new(), "حداقل واحد نمی‌تواند بیشتر از حداکثر واحد باشد.");

        if (request.MinCredits < 1 || request.MaxCredits > 30)
            return (new(), "محدوده واحدهای انتخابی نامعتبر است.");

        if (request.PreferredTimeSlots.Any(x =>
            x.StartTime >= x.EndTime))
            return (new(), "بازه زمانی ترجیحی نامعتبر است.");

        if (request.PreferredGroups.Any(x =>
            x.GroupId == Guid.Empty ||
            x.Rating < 1 ||
            x.Rating > 5))
            return (new(), "اولویت گروه‌های درسی نامعتبر است.");

        if (request.PreferredGroups
            .GroupBy(x => x.GroupId)
            .Any(x => x.Count() > 1))
            return (new(), "برای یک گروه بیش از یک اولویت ثبت شده است.");

        if (request.PreferredDays.Any(x =>
            !Enum.IsDefined(typeof(WeekDay), x)))
            return (new(), "روزهای انتخاب‌شده نامعتبر هستند.");

        var activeTerm = await _db.AcademicTerms
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Status == AcademicTermStatus.Active);

        if (activeTerm == null)
            return (new(), "هیچ نیمسال فعالی تعریف نشده است.");

        var selectedIds = request.SelectedCourseIds.ToHashSet();
        var passedIds = request.PassedCourseIds.ToHashSet();

        var courses = await _db.Courses
            .AsNoTracking()
            .Where(x =>
                selectedIds.Contains(x.Id) &&
                x.AcademicTermId == activeTerm.Id &&
                x.IsActive)
            .ToListAsync();

        if (courses.Count != selectedIds.Count)
            return (new(),
                "بعضی از درس‌های انتخاب‌شده وجود ندارند یا در نیمسال فعال ارائه نشده‌اند.");

        var courseDictionary = courses.ToDictionary(x => x.Id);

        var relations = await _db.CourseRelations
            .AsNoTracking()
            .Where(x =>
                selectedIds.Contains(x.CourseId) ||
                (x.Type == CourseRelationType.Corequisite &&
                 selectedIds.Contains(x.RelatedCourseId)))
            .ToListAsync();

        foreach (var relation in relations)
        {
            if (relation.Type == CourseRelationType.Prerequisite &&
                selectedIds.Contains(relation.CourseId) &&
                !passedIds.Contains(relation.RelatedCourseId))
            {
                return (new(),
                    $"پیش‌نیاز یکی از درس‌های انتخابی پاس نشده است. شناسه درس وابسته: {relation.CourseId}");
            }

            if (relation.Type == CourseRelationType.Corequisite)
            {
                var otherCourseId = selectedIds.Contains(relation.CourseId)
                    ? relation.RelatedCourseId
                    : relation.CourseId;

                if (!passedIds.Contains(otherCourseId) &&
                    !selectedIds.Contains(otherCourseId))
                {
                    return (new(),
                        $"هم‌نیاز یکی از درس‌ها باید قبلاً پاس شده یا در همین ترم انتخاب شود. شناسه درس وابسته: {relation.CourseId}");
                }
            }
        }

        var groups = await _db.CourseGroups
            .AsNoTracking()
            .Where(x => selectedIds.Contains(x.CourseId))
            .Include(x => x.Meetings)
            .Include(x => x.Instructor)
            .ToListAsync();

        var groupsByCourse = groups
            .Where(x => x.Meetings.Any())
            .GroupBy(x => x.CourseId)
            .ToDictionary(x => x.Key, x => x.ToList());

        foreach (var course in courses)
        {
            if (!groupsByCourse.ContainsKey(course.Id) ||
                groupsByCourse[course.Id].Count == 0)
            {
                return (new(),
                    $"برای درس {course.Name} هیچ گروه دارای برنامه زمانی تعریف نشده است.");
            }
        }

        var preferredGroupIds = request.PreferredGroups
            .Select(x => x.GroupId)
            .ToHashSet();

        var existingGroupIds = groups.Select(x => x.Id).ToHashSet();

        if (preferredGroupIds.Any(x =>
            !existingGroupIds.Contains(x)))
        {
            return (new(),
                "یکی از گروه‌های اولویت‌دار وجود ندارد یا متعلق به درس‌های انتخاب‌شده نیست.");
        }

        var preferences = request.PreferredGroups
            .ToDictionary(x => x.GroupId, x => x.Rating);

        var orderedCourses = courses
            .OrderBy(x => groupsByCourse[x.Id].Count)
            .ThenByDescending(x => x.Credits)
            .ToList();

        // ابتدا فقط گروه‌های انتخابی دانشجو بررسی می‌شوند.
        var plans = SearchPlans(
            orderedCourses,
            groupsByCourse,
            courseDictionary,
            request,
            preferences,
            true
        );

        // فقط اگر هیچ برنامه معتبری پیدا نشد،
        // سایر گروه‌های ارائه‌شده نیز بررسی می‌شوند.
        if (plans.Count == 0 && preferredGroupIds.Count > 0)
        {
            plans = SearchPlans(
                orderedCourses,
                groupsByCourse,
                courseDictionary,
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
        {
            return (new(),
                "هیچ برنامه معتبری با شرایط انتخاب‌شده پیدا نشد. محدودیت واحدها، گروه‌ها و زمان کلاس‌ها را بررسی کنید.");
        }

        return (result, null);
    }

    private List<GeneratedPlanResponse> SearchPlans(
        List<Course> courses,
        Dictionary<Guid, List<CourseGroup>> groupsByCourse,
        Dictionary<Guid, Course> courseDictionary,
        GeneratePlanRequest request,
        Dictionary<Guid, int> preferences,
        bool preferredOnly)
    {
        var results = new List<GeneratedPlanResponse>();

        var selectedGroups = new List<CourseGroup>();

        var selectedMeetings =
            new List<(Course Course, CourseGroup Group, ClassMeeting Meeting)>();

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

                var plan = BuildPlan(
                    selectedGroups,
                    selectedMeetings,
                    courseDictionary,
                    request,
                    preferences,
                    totalCredits
                );

                results.Add(plan);
                return;
            }

            var course = courses[index];

            var candidates = groupsByCourse[course.Id];

            if (preferredOnly)
            {
                var preferredCandidates = candidates
                    .Where(x => preferences.ContainsKey(x.Id))
                    .ToList();

                // اگر برای این درس گروهی انتخاب شده باشد،
                // فقط همان گروه‌های انتخاب‌شده بررسی می‌شوند.
                // در غیر این صورت تمام گروه‌های درس مجاز هستند.
                if (preferredCandidates.Count > 0)
                    candidates = preferredCandidates;
            }

            // گروه‌های با امتیاز بیشتر زودتر بررسی می‌شوند.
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

                Search(
                    index + 1,
                    totalCredits + course.Credits
                );

                // فقط جلساتی که در همین مرحله اضافه شده‌اند حذف می‌شوند.
                selectedMeetings.RemoveRange(
                    selectedMeetings.Count - addedMeetingCount,
                    addedMeetingCount
                );

                selectedGroups.RemoveAt(
                    selectedGroups.Count - 1
                );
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
        List<(Course Course, CourseGroup Group, ClassMeeting Meeting)> meetings,
        Dictionary<Guid, Course> courseDictionary,
        GeneratePlanRequest request,
        Dictionary<Guid, int> preferences,
        int totalCredits)
    {
        double score = 0;

        // امتیاز گروه‌های انتخابی دانشجو
        foreach (var group in groups)
        {
            if (preferences.TryGetValue(group.Id, out var rating))
                score += rating * 20;
        }

        var preferredDays = request.PreferredDays.ToHashSet();

        // امتیاز روزها و ساعت‌های ترجیحی
        foreach (var meeting in meetings)
        {
            if (preferredDays.Contains(meeting.Meeting.DayOfWeek))
                score += 10;

            if (request.PreferredTimeSlots.Any(slot =>
                meeting.Meeting.StartTime >= slot.StartTime &&
                meeting.Meeting.EndTime <= slot.EndTime))
            {
                score += 10;
            }
        }

        // کاهش تعداد روزهای حضور در دانشگاه
        var distinctDays = meetings
            .Select(x => x.Meeting.DayOfWeek)
            .Distinct()
            .Count();

        score -= distinctDays * 5;

        // کاهش فاصله‌های خالی بین کلاس‌ها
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
                var course = courseDictionary[group.CourseId];

                return new GeneratedCourseResponse
                {
                    CourseId = course.Id,
                    Code = course.Code,
                    Name = course.Name,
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
                    CourseName = x.Course.Name,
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
