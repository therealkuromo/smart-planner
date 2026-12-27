using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.Models;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/admin/legacy-course-import")]
public class LegacyCourseImportController : ControllerBase
{
    private readonly AppDbContext _db;

    public LegacyCourseImportController(AppDbContext db)
    {
        _db = db;
    }

    public class ImportRequest
    {
        public Guid AcademicTermId { get; set; }
        public Guid AcademicProgramId { get; set; }
    }

    [HttpPost("preview")]
    public async Task<IActionResult> Preview(ImportRequest request)
    {
        var term = await _db.AcademicTerms
            .FirstOrDefaultAsync(x => x.Id == request.AcademicTermId);

        var program = await _db.AcademicPrograms
            .FirstOrDefaultAsync(x => x.Id == request.AcademicProgramId);

        if (term is null || program is null)
            return BadRequest(new { Message = "نیمسال یا رشته پیدا نشد." });

        if (term.UniversityId != program.UniversityId)
            return BadRequest(new { Message = "نیمسال و رشته متعلق به یک دانشگاه نیستند." });

        var courses = await _db.Courses
            .AsNoTracking()
            .Where(x => x.AcademicTermId == term.Id)
            .OrderBy(x => x.Code)
            .Select(x => new
            {
                x.Id,
                x.Code,
                x.Name,
                x.Credits,
                x.Type,
                x.IsActive,
                GroupsCount = _db.CourseGroups.Count(g => g.CourseId == x.Id)
            })
            .ToListAsync();

        return Ok(new
        {
            Term = term.Code,
            Program = program.Name,
            TotalCourses = courses.Count,
            Courses = courses
        });
    }

    [HttpPost("import")]
    public async Task<IActionResult> Import(ImportRequest request)
    {
        var term = await _db.AcademicTerms
            .FirstOrDefaultAsync(x => x.Id == request.AcademicTermId);

        var program = await _db.AcademicPrograms
            .FirstOrDefaultAsync(x => x.Id == request.AcademicProgramId);

        if (term is null || program is null)
            return BadRequest(new { Message = "نیمسال یا رشته پیدا نشد." });

        if (term.UniversityId != program.UniversityId)
            return BadRequest(new { Message = "نیمسال و رشته متعلق به یک دانشگاه نیستند." });

        var legacyCourses = await _db.Courses
            .Where(x => x.AcademicTermId == term.Id)
            .OrderBy(x => x.Code)
            .ToListAsync();

        if (legacyCourses.Count == 0)
            return BadRequest(new { Message = "در نیمسال انتخاب‌شده هیچ درس قدیمی وجود ندارد." });

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        try
        {
            var programCourseMap = new Dictionary<Guid, ProgramCourse>();

            var newCatalogCount = 0;
            var newProgramCourseCount = 0;
            var newOfferingCount = 0;
            var linkedGroupCount = 0;
            var skippedGroupCount = 0;
            var newRelationCount = 0;

            foreach (var oldCourse in legacyCourses)
            {
                // ابتدا درس را با کد محلی در رشته پیدا می‌کنیم.
                var programCourse = await _db.ProgramCourses
                    .Include(x => x.CatalogCourse)
                    .FirstOrDefaultAsync(x =>
                        x.AcademicProgramId == program.Id &&
                        x.LocalCode == oldCourse.Code);

                if (programCourse is null)
                {
                    // جست‌وجوی درس در بانک مرکزی با کد واردشده از سامانه قدیمی
                    var courseCode = await _db.CourseCodes
                        .Include(x => x.CatalogCourse)
                        .FirstOrDefaultAsync(x =>
                            x.Source == "LegacyImport" &&
                            x.Code == oldCourse.Code);

                    var catalogCourse = courseCode?.CatalogCourse;

                    if (catalogCourse is null)
                    {
                        catalogCourse = new CatalogCourse
                        {
                            Title = oldCourse.Name.Trim()
                        };

                        _db.CatalogCourses.Add(catalogCourse);

                        catalogCourse.Codes.Add(new CourseCode
                        {
                            Code = oldCourse.Code.Trim(),
                            Source = "LegacyImport"
                        });

                        newCatalogCount++;
                    }
                    else
                    {
                        catalogCourse.Title = oldCourse.Name.Trim();
                    }

                    programCourse = new ProgramCourse
                    {
                        AcademicProgramId = program.Id,
                        CatalogCourse = catalogCourse,
                        LocalCode = oldCourse.Code.Trim(),
                        Credits = oldCourse.Credits,
                        Type = oldCourse.Type,
                        IsMandatory = true,
                        IsActive = oldCourse.IsActive
                    };

                    _db.ProgramCourses.Add(programCourse);
                    newProgramCourseCount++;
                }
                else
                {
                    // اطلاعات قدیمی پنل مدیریت مرجع این انتقال هستند.
                    programCourse.CatalogCourse.Title =
                        oldCourse.Name.Trim();

                    programCourse.Credits = oldCourse.Credits;
                    programCourse.Type = oldCourse.Type;
                    programCourse.IsActive = oldCourse.IsActive;
                }

                programCourseMap[oldCourse.Id] = programCourse;

                var offering = await _db.TermCourseOfferings
                    .FirstOrDefaultAsync(x =>
                        x.AcademicTermId == term.Id &&
                        x.ProgramCourseId == programCourse.Id);

                if (offering is null)
                {
                    offering = new TermCourseOffering
                    {
                        AcademicTermId = term.Id,
                        ProgramCourse = programCourse,
                        IsActive = oldCourse.IsActive
                    };

                    _db.TermCourseOfferings.Add(offering);
                    newOfferingCount++;
                }
                else
                {
                    offering.IsActive = oldCourse.IsActive;
                }
            }

            // ذخیره اولیه برای تولید شناسه‌های رکوردهای جدید
            await _db.SaveChangesAsync();

            // اتصال گروه‌های قدیمی به ارائه‌های جدید
            foreach (var oldCourse in legacyCourses)
            {
                var programCourse = programCourseMap[oldCourse.Id];

                var offering = await _db.TermCourseOfferings
                    .FirstAsync(x =>
                        x.AcademicTermId == term.Id &&
                        x.ProgramCourseId == programCourse.Id);

                var groups = await _db.CourseGroups
                    .Where(x => x.CourseId == oldCourse.Id)
                    .ToListAsync();

                foreach (var group in groups)
                {
                    if (group.TermCourseOfferingId == offering.Id)
                        continue;

                    var duplicate = await _db.CourseGroups.AnyAsync(x =>
                        x.TermCourseOfferingId == offering.Id &&
                        x.GroupNumber == group.GroupNumber &&
                        x.Id != group.Id);

                    if (duplicate)
                    {
                        skippedGroupCount++;
                        continue;
                    }

                    group.TermCourseOfferingId = offering.Id;
                    linkedGroupCount++;
                }
            }

            // انتقال روابط پیش‌نیاز و هم‌نیاز
            var oldRelations = await _db.CourseRelations
                .Where(x => legacyCourses.Select(c => c.Id)
                    .Contains(x.CourseId))
                .ToListAsync();

            foreach (var oldRelation in oldRelations)
            {
                if (!programCourseMap.TryGetValue(
                        oldRelation.CourseId, out var source))
                    continue;

                if (!programCourseMap.TryGetValue(
                        oldRelation.RelatedCourseId, out var related))
                    continue;

                var exists = await _db.ProgramCourseRelations
                    .AnyAsync(x =>
                        x.ProgramCourseId == source.Id &&
                        x.RelatedProgramCourseId == related.Id);

                if (exists)
                    continue;

                _db.ProgramCourseRelations.Add(new ProgramCourseRelation
                {
                    ProgramCourseId = source.Id,
                    RelatedProgramCourseId = related.Id,
                    Type = oldRelation.Type
                });

                newRelationCount++;
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                Message = "انتقال اطلاعات با موفقیت انجام شد.",
                ImportedCourses = legacyCourses.Count,
                NewCatalogCourses = newCatalogCount,
                NewProgramCourses = newProgramCourseCount,
                NewTermOfferings = newOfferingCount,
                LinkedGroups = linkedGroupCount,
                SkippedGroups = skippedGroupCount,
                NewRelations = newRelationCount
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();

            return StatusCode(500, new
            {
                Message = "انتقال انجام نشد و تغییرات این عملیات بازگردانده شد.",
                Error = ex.InnerException?.Message ?? ex.Message
            });
        }
    }
}