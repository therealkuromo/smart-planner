
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Services;

public class PlanValidationService
{
    private readonly AppDbContext _db;

    public PlanValidationService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(bool IsValid, string? Error, int TotalCredits)>
        ValidateAsync(ValidatePlanRequest request)
    {
        if (request.SelectedCourseIds == null ||
            request.SelectedCourseIds.Count == 0)
            return (false, "حداقل یک درس باید انتخاب شود.", 0);

        if (request.SelectedGroups == null)
            return (false, "گروه‌های انتخاب‌شده نامعتبر هستند.", 0);

        if (request.AcademicTermId == Guid.Empty ||
            request.AcademicProgramId == Guid.Empty)
            return (false, "نیمسال یا رشته تحصیلی مشخص نشده است.", 0);

        if (request.MinCredits < 1 ||
            request.MaxCredits > 30 ||
            request.MinCredits > request.MaxCredits)
            return (false, "محدوده واحدهای انتخابی نامعتبر است.", 0);

        if (request.SelectedCourseIds.Any(x => x == Guid.Empty) ||
            request.SelectedCourseIds.Distinct().Count() !=
            request.SelectedCourseIds.Count)
            return (false, "فهرست دروس انتخابی نامعتبر یا دارای تکرار است.", 0);

        if (request.PassedCourseIds != null &&
            (request.PassedCourseIds.Any(x => x == Guid.Empty) ||
             request.PassedCourseIds.Distinct().Count() !=
             request.PassedCourseIds.Count))
            return (false, "فهرست دروس پاس‌شده نامعتبر یا دارای تکرار است.", 0);

        if (request.SelectedGroups.Any(x =>
            x.CourseId == Guid.Empty || x.GroupId == Guid.Empty))
            return (false, "اطلاعات گروه‌های انتخاب‌شده نامعتبر است.", 0);

        var selectedIds = request.SelectedCourseIds.ToHashSet();
        var passedIds = (request.PassedCourseIds ?? new()).ToHashSet();

        if (selectedIds.Overlaps(passedIds))
            return (false,
                "یک درس نمی‌تواند هم‌زمان انتخاب‌شده و پاس‌شده باشد.", 0);

        var term = await _db.AcademicTerms
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.AcademicTermId);

        if (term == null)
            return (false, "نیمسال تحصیلی موردنظر وجود ندارد.", 0);

        var program = await _db.AcademicPrograms
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.AcademicProgramId);

        if (program == null || !program.IsActive)
            return (false, "رشته تحصیلی وجود ندارد یا غیرفعال است.", 0);

        if (term.UniversityId == null ||
            term.UniversityId != program.UniversityId)
            return (false,
                "نیمسال و رشته متعلق به یک دانشگاه نیستند.", 0);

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
            return (false,
                "بعضی از دروس وجود ندارند یا در این رشته و نیمسال فعال ارائه نشده‌اند.", 0);

        if (request.SelectedGroups.Count != selectedIds.Count)
            return (false,
                "برای هر درس باید دقیقاً یک گروه انتخاب شود.", 0);

        if (request.SelectedGroups.GroupBy(x => x.CourseId)
            .Any(x => x.Count() != 1))
            return (false, "برای یک درس بیش از یک گروه انتخاب شده است.", 0);

        if (request.SelectedGroups.GroupBy(x => x.GroupId)
            .Any(x => x.Count() != 1))
            return (false, "یک گروه در چند انتخاب تکرار شده است.", 0);

        var selectedGroupCourseIds = request.SelectedGroups
            .Select(x => x.CourseId)
            .ToHashSet();

        if (!selectedGroupCourseIds.SetEquals(selectedIds))
            return (false,
                "گروه‌های انتخاب‌شده با فهرست دروس مطابقت ندارند.", 0);

        if (passedIds.Count > 0)
        {
            var validPassedCount = await _db.ProgramCourses
                .AsNoTracking()
                .CountAsync(x =>
                    passedIds.Contains(x.Id) &&
                    x.AcademicProgramId == request.AcademicProgramId);

            if (validPassedCount != passedIds.Count)
                return (false,
                    "بعضی از دروس پاس‌شده متعلق به رشته انتخاب‌شده نیستند.", 0);
        }

        var groupIds = request.SelectedGroups
            .Select(x => x.GroupId)
            .ToHashSet();

        var groups = await _db.CourseGroups
            .AsNoTracking()
            .Where(x =>
                groupIds.Contains(x.Id) &&
                x.TermCourseOffering != null &&
                x.TermCourseOffering.AcademicTermId == request.AcademicTermId &&
                x.TermCourseOffering.IsActive &&
                x.TermCourseOffering.ProgramCourse.AcademicProgramId ==
                    request.AcademicProgramId &&
                x.TermCourseOffering.ProgramCourse.IsActive)
            .Include(x => x.TermCourseOffering)
                .ThenInclude(x => x!.ProgramCourse)
                    .ThenInclude(x => x.CatalogCourse)
            .Include(x => x.Meetings)
            .ToListAsync();

        if (groups.Count != groupIds.Count)
            return (false,
                "بعضی از گروه‌ها وجود ندارند یا در این نیمسال و رشته ارائه نشده‌اند.", 0);

        foreach (var selection in request.SelectedGroups)
        {
            var group = groups.FirstOrDefault(x => x.Id == selection.GroupId);

            if (group == null ||
                group.TermCourseOffering?.ProgramCourseId != selection.CourseId)
                return (false,
                    "یکی از گروه‌های انتخاب‌شده متعلق به درس مشخص‌شده نیست.", 0);

            if (!group.Meetings.Any())
                return (false,
                    $"برای گروه {group.GroupNumber} هیچ جلسه‌ای تعریف نشده است.", 0);
        }

        var courseDictionary = courses.ToDictionary(x => x.Id);
        var totalCredits = courses.Sum(x => x.Credits);

        if (totalCredits < request.MinCredits ||
            totalCredits > request.MaxCredits)
            return (false,
                $"مجموع واحدها {totalCredits} است و خارج از محدوده مجاز قرار دارد.",
                totalCredits);

        var relations = await _db.ProgramCourseRelations
            .AsNoTracking()
            .Where(x =>
                x.ProgramCourse.AcademicProgramId == request.AcademicProgramId &&
                x.RelatedProgramCourse.AcademicProgramId == request.AcademicProgramId &&
                (selectedIds.Contains(x.ProgramCourseId) ||
                 selectedIds.Contains(x.RelatedProgramCourseId)))
            .ToListAsync();

        foreach (var relation in relations)
        {
            if (relation.Type == CourseRelationType.Prerequisite &&
                selectedIds.Contains(relation.ProgramCourseId) &&
                !passedIds.Contains(relation.RelatedProgramCourseId))
            {
                var courseName = courseDictionary[relation.ProgramCourseId]
                    .CatalogCourse.Title;

                return (false,
                    $"پیش‌نیاز درس «{courseName}» پاس نشده است.",
                    totalCredits);
            }

            if (relation.Type == CourseRelationType.Corequisite)
            {
                var firstSelected = selectedIds.Contains(relation.ProgramCourseId);
                var secondSelected = selectedIds.Contains(relation.RelatedProgramCourseId);

                if (firstSelected && secondSelected)
                    continue;

                if (firstSelected &&
                    !passedIds.Contains(relation.RelatedProgramCourseId))
                {
                    var name = courseDictionary[relation.ProgramCourseId]
                        .CatalogCourse.Title;

                    return (false,
                        $"هم‌نیاز درس «{name}» باید پاس شده یا در همین نیمسال انتخاب شود.",
                        totalCredits);
                }

                if (secondSelected &&
                    !passedIds.Contains(relation.ProgramCourseId))
                {
                    var name = courseDictionary[relation.RelatedProgramCourseId]
                        .CatalogCourse.Title;

                    return (false,
                        $"هم‌نیاز درس «{name}» باید پاس شده یا در همین نیمسال انتخاب شود.",
                        totalCredits);
                }
            }
        }

        var selectedMeetings = new List<(
            WeekDay Day,
            TimeOnly Start,
            TimeOnly End
        )>();

        foreach (var selection in request.SelectedGroups)
        {
            var group = groups.First(x => x.Id == selection.GroupId);

            foreach (var meeting in group.Meetings)
            {
                if (meeting.StartTime >= meeting.EndTime)
                    return (false,
                        $"زمان‌بندی گروه {group.GroupNumber} نامعتبر است.",
                        totalCredits);

                var hasConflict = selectedMeetings.Any(existing =>
                    existing.Day == meeting.DayOfWeek &&
                    existing.Start < meeting.EndTime &&
                    meeting.StartTime < existing.End);

                if (hasConflict)
                {
                    var courseName = courseDictionary[selection.CourseId]
                        .CatalogCourse.Title;

                    return (false,
                        $"تداخل زمانی در برنامه درس «{courseName}» وجود دارد.",
                        totalCredits);
                }

                selectedMeetings.Add((
                    meeting.DayOfWeek,
                    meeting.StartTime,
                    meeting.EndTime
                ));
            }
        }

        return (true, null, totalCredits);
    }
}
