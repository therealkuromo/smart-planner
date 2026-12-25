
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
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
        {
            return (false, "حداقل یک درس باید انتخاب شود.", 0);
        }

        if (request.SelectedGroups == null)
            return (false, "گروه‌های انتخاب‌شده نامعتبر هستند.", 0);

        if (request.MinCredits < 1 ||
            request.MaxCredits > 30 ||
            request.MinCredits > request.MaxCredits)
        {
            return (false, "محدوده واحدهای انتخابی نامعتبر است.", 0);
        }

        if (request.SelectedCourseIds.Any(x => x == Guid.Empty) ||
            request.SelectedCourseIds.Distinct().Count() !=
            request.SelectedCourseIds.Count)
        {
            return (false, "فهرست درس‌های انتخابی نامعتبر یا دارای تکرار است.", 0);
        }

        if (request.PassedCourseIds != null &&
            request.PassedCourseIds.Any(x => x == Guid.Empty))
        {
            return (false, "فهرست درس‌های پاس‌شده نامعتبر است.", 0);
        }

        if (request.SelectedGroups.Any(x =>
            x.CourseId == Guid.Empty || x.GroupId == Guid.Empty))
        {
            return (false, "اطلاعات گروه‌های انتخاب‌شده نامعتبر است.", 0);
        }

        var selectedIds = request.SelectedCourseIds.ToHashSet();
        var passedIds = (request.PassedCourseIds ?? new()).ToHashSet();

        if (selectedIds.Overlaps(passedIds))
        {
            return (false,
                "یک درس نمی‌تواند هم‌زمان در فهرست درس‌های انتخابی و پاس‌شده باشد.",
                0);
        }

        var activeTerm = await _db.AcademicTerms
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Status == AcademicTermStatus.Active);

        if (activeTerm == null)
        {
            return (false, "هیچ نیمسال فعالی تعریف نشده است.", 0);
        }

        var courses = await _db.Courses
            .AsNoTracking()
            .Where(x =>
                selectedIds.Contains(x.Id) &&
                x.AcademicTermId == activeTerm.Id &&
                x.IsActive)
            .ToListAsync();

        if (courses.Count != selectedIds.Count)
        {
            return (false,
                "بعضی از درس‌ها وجود ندارند یا در نیمسال فعال ارائه نشده‌اند.",
                0);
        }

        if (request.SelectedGroups.Count != selectedIds.Count)
        {
            return (false,
                "برای هر درس باید دقیقاً یک گروه انتخاب شود.",
                0);
        }

        if (request.SelectedGroups
            .GroupBy(x => x.CourseId)
            .Any(x => x.Count() != 1))
        {
            return (false,
                "برای یک درس بیش از یک گروه انتخاب شده است.",
                0);
        }

        if (request.SelectedGroups
            .GroupBy(x => x.GroupId)
            .Any(x => x.Count() != 1))
        {
            return (false,
                "یک گروه در چند انتخاب تکرار شده است.",
                0);
        }

        var selectedGroupCourseIds = request.SelectedGroups
            .Select(x => x.CourseId)
            .ToHashSet();

        if (!selectedGroupCourseIds.SetEquals(selectedIds))
        {
            return (false,
                "گروه‌های انتخاب‌شده با فهرست درس‌ها مطابقت ندارند.",
                0);
        }

        var groupIds = request.SelectedGroups
            .Select(x => x.GroupId)
            .ToHashSet();

        var groups = await _db.CourseGroups
            .AsNoTracking()
            .Where(x => groupIds.Contains(x.Id))
            .Include(x => x.Meetings)
            .Include(x => x.Instructor)
            .ToListAsync();

        if (groups.Count != groupIds.Count)
        {
            return (false,
                "بعضی از گروه‌های انتخاب‌شده در سامانه وجود ندارند.",
                0);
        }

        foreach (var selection in request.SelectedGroups)
        {
            var group = groups.FirstOrDefault(x =>
                x.Id == selection.GroupId);

            if (group == null || group.CourseId != selection.CourseId)
            {
                return (false,
                    "یکی از گروه‌های انتخاب‌شده متعلق به درس مشخص‌شده نیست.",
                    0);
            }

            if (!group.Meetings.Any())
            {
                return (false,
                    $"برای گروه {group.GroupNumber} هیچ جلسه‌ای تعریف نشده است.",
                    0);
            }
        }

        var courseDictionary = courses.ToDictionary(x => x.Id);

        var totalCredits = courses.Sum(x => x.Credits);

        if (totalCredits < request.MinCredits ||
            totalCredits > request.MaxCredits)
        {
            return (false,
                $"مجموع واحدها {totalCredits} است و خارج از محدوده مجاز قرار دارد.",
                totalCredits);
        }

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
                return (false,
                    $"پیش‌نیاز درس {courseDictionary[relation.CourseId].Name} پاس نشده است.",
                    totalCredits);
            }

            if (relation.Type == CourseRelationType.Corequisite)
            {
                var otherCourseId = selectedIds.Contains(relation.CourseId)
                    ? relation.RelatedCourseId
                    : relation.CourseId;

                if (!passedIds.Contains(otherCourseId) &&
                    !selectedIds.Contains(otherCourseId))
                {
                    var dependentCourseName =
                        courseDictionary.TryGetValue(
                            relation.CourseId,
                            out var dependentCourse)
                            ? dependentCourse.Name
                            : "نامشخص";

                    return (false,
                        $"هم‌نیاز درس {dependentCourseName} باید پاس شده یا در همین نیمسال انتخاب شود.",
                        totalCredits);
                }
            }
        }

        var selectedMeetings = new List<(
            Guid CourseId,
            Guid GroupId,
            WeekDay Day,
            TimeOnly Start,
            TimeOnly End
        )>();

        foreach (var selection in request.SelectedGroups)
        {
            var group = groups.First(x =>
                x.Id == selection.GroupId);

            foreach (var meeting in group.Meetings)
            {
                if (meeting.StartTime >= meeting.EndTime)
                {
                    return (false,
                        $"زمان‌بندی گروه {group.GroupNumber} نامعتبر است.",
                        totalCredits);
                }

                var hasConflict = selectedMeetings.Any(existing =>
                    existing.Day == meeting.DayOfWeek &&
                    existing.Start < meeting.EndTime &&
                    meeting.StartTime < existing.End);

                if (hasConflict)
                {
                    return (false,
                        $"تداخل زمانی در برنامه درس {courseDictionary[selection.CourseId].Name} وجود دارد.",
                        totalCredits);
                }

                selectedMeetings.Add((
                    selection.CourseId,
                    group.Id,
                    meeting.DayOfWeek,
                    meeting.StartTime,
                    meeting.EndTime
                ));
            }
        }

        return (true, null, totalCredits);
    }
}
