using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;

namespace SmartPlanner.API.Services;

public static class AdminCascadeDelete
{
    public static async Task DeleteGroupAsync(AppDbContext db, Guid groupId)
    {
        await db.StudentPlanCourses.Where(x => x.GroupId == groupId).ExecuteDeleteAsync();
        await db.ClassMeetings.Where(x => x.CourseGroupId == groupId).ExecuteDeleteAsync();
        await db.CourseGroups.Where(x => x.Id == groupId).ExecuteDeleteAsync();
    }

    public static async Task DeleteOfferingAsync(AppDbContext db, Guid offeringId)
    {
        var groupIds = await db.CourseGroups.Where(x => x.TermCourseOfferingId == offeringId)
            .Select(x => x.Id).ToListAsync();
        foreach (var groupId in groupIds)
            await DeleteGroupAsync(db, groupId);
        await db.TermCourseOfferings.Where(x => x.Id == offeringId).ExecuteDeleteAsync();
    }

    public static async Task DeleteProgramCourseAsync(AppDbContext db, Guid programCourseId)
    {
        var offeringIds = await db.TermCourseOfferings.Where(x => x.ProgramCourseId == programCourseId)
            .Select(x => x.Id).ToListAsync();
        foreach (var offeringId in offeringIds)
            await DeleteOfferingAsync(db, offeringId);

        await db.StudentPlanCourses.Where(x => x.ProgramCourseId == programCourseId).ExecuteDeleteAsync();
        await db.StudentPlanPassedCourses.Where(x => x.ProgramCourseId == programCourseId).ExecuteDeleteAsync();
        await db.ProgramCourseRelations.Where(x =>
            x.ProgramCourseId == programCourseId || x.RelatedProgramCourseId == programCourseId)
            .ExecuteDeleteAsync();
        await db.ProgramCourses.Where(x => x.Id == programCourseId).ExecuteDeleteAsync();
    }

    public static async Task DeleteTermAsync(AppDbContext db, Guid termId)
    {
        var planIds = await db.StudentPlans.Where(x => x.AcademicTermId == termId)
            .Select(x => x.Id).ToListAsync();
        if (planIds.Count > 0)
        {
            await db.StudentPlanCourses.Where(x => planIds.Contains(x.StudentPlanId)).ExecuteDeleteAsync();
            await db.StudentPlanPassedCourses.Where(x => planIds.Contains(x.StudentPlanId)).ExecuteDeleteAsync();
            await db.StudentPlans.Where(x => planIds.Contains(x.Id)).ExecuteDeleteAsync();
        }

        var offeringIds = await db.TermCourseOfferings.Where(x => x.AcademicTermId == termId)
            .Select(x => x.Id).ToListAsync();
        foreach (var offeringId in offeringIds)
            await DeleteOfferingAsync(db, offeringId);

        var legacyCourseIds = await db.Courses.Where(x => x.AcademicTermId == termId)
            .Select(x => x.Id).ToListAsync();
        if (legacyCourseIds.Count > 0)
        {
            var groupIds = await db.CourseGroups.Where(x => x.CourseId.HasValue && legacyCourseIds.Contains(x.CourseId.Value))
                .Select(x => x.Id).ToListAsync();
            foreach (var groupId in groupIds)
                await DeleteGroupAsync(db, groupId);
            await db.CourseRelations.Where(x =>
                legacyCourseIds.Contains(x.CourseId) || legacyCourseIds.Contains(x.RelatedCourseId))
                .ExecuteDeleteAsync();
            await db.StudentPlanCourses.Where(x => x.CourseId.HasValue && legacyCourseIds.Contains(x.CourseId.Value))
                .ExecuteDeleteAsync();
            await db.StudentPlanPassedCourses.Where(x => x.CourseId.HasValue && legacyCourseIds.Contains(x.CourseId.Value))
                .ExecuteDeleteAsync();
            await db.Courses.Where(x => legacyCourseIds.Contains(x.Id)).ExecuteDeleteAsync();
        }

        await db.AcademicTerms.Where(x => x.Id == termId).ExecuteDeleteAsync();
    }
}