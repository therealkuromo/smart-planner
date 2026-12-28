using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/program-courses")]
public class ProgramCoursesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProgramCoursesController(AppDbContext db)
    {
        _db = db;
    }

    // GET: api/program-courses
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? academicProgramId,
        [FromQuery] bool? isActive,
        [FromQuery] string? search)
    {
        var query = _db.ProgramCourses
            .AsNoTracking()
            .Include(x => x.CatalogCourse)
            .Include(x => x.AcademicProgram)
                .ThenInclude(x => x.University)
            .AsQueryable();

        if (academicProgramId.HasValue)
            query = query.Where(x =>
                x.AcademicProgramId == academicProgramId.Value);

        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();

            query = query.Where(x =>
                x.LocalCode.Contains(term) ||
                x.CatalogCourse.Title.Contains(term) ||
                (x.CatalogCourse.EnglishTitle != null &&
                 x.CatalogCourse.EnglishTitle.Contains(term)));
        }

        var result = await query
            .OrderBy(x => x.AcademicProgram.Name)
            .ThenBy(x => x.LocalCode)
            .Select(x => new
            {
                x.Id,
                x.AcademicProgramId,
                ProgramName = x.AcademicProgram.Name,
                UniversityId = x.AcademicProgram.UniversityId,
                UniversityName = x.AcademicProgram.University.Name,
                x.CatalogCourseId,
                CatalogTitle = x.CatalogCourse.Title,
                x.LocalCode,
                x.Credits,
                x.Type,
                x.IsMandatory,
                x.RecommendedSemester,
                x.IsActive,
                Relations = x.Relations.Select(r => new
                {
                    RelatedProgramCourseId = r.RelatedProgramCourseId,
                    r.Type,
                    RelatedCourse = new
                    {
                        r.RelatedProgramCourse.LocalCode,
                        Title = r.RelatedProgramCourse.CatalogCourse.Title,
                        r.RelatedProgramCourse.Credits
                    }
                }).Concat(_db.ProgramCourseRelations
                    .Where(r => r.RelatedProgramCourseId == x.Id &&
                                r.Type == CourseRelationType.Corequisite)
                    .Select(r => new
                    {
                        RelatedProgramCourseId = r.ProgramCourseId,
                        r.Type,
                        RelatedCourse = new
                        {
                            r.ProgramCourse.LocalCode,
                            Title = r.ProgramCourse.CatalogCourse.Title,
                            r.ProgramCourse.Credits
                        }
                    })).ToList(),
                RelationsCount = x.Relations.Count
            })
            .ToListAsync();

        return Ok(result);
    }

    // GET: api/program-courses/{id}
    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var course = await _db.ProgramCourses
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.AcademicProgramId,
                ProgramName = x.AcademicProgram.Name,
                UniversityId = x.AcademicProgram.UniversityId,
                UniversityName = x.AcademicProgram.University.Name,

                x.CatalogCourseId,
                CatalogTitle = x.CatalogCourse.Title,
                EnglishTitle = x.CatalogCourse.EnglishTitle,

                Codes = x.CatalogCourse.Codes.Select(c => new
                {
                    c.Code,
                    c.Source
                }).ToList(),

                x.LocalCode,
                x.Credits,
                x.Type,
                x.IsMandatory,
                x.RecommendedSemester,
                x.IsActive,

                Relations = x.Relations.Select(r => new
                {
                    r.Id,
                    r.ProgramCourseId,
                    r.RelatedProgramCourseId,
                    r.Type,
                    RelatedCourse = new
                    {
                        r.RelatedProgramCourse.LocalCode,
                        Title = r.RelatedProgramCourse.CatalogCourse.Title,
                        r.RelatedProgramCourse.Credits
                    },
                    r.CreatedAt
                }).Concat(_db.ProgramCourseRelations
                    .Where(r => r.RelatedProgramCourseId == x.Id &&
                                r.Type == CourseRelationType.Corequisite)
                    .Select(r => new
                    {
                        r.Id,
                        r.ProgramCourseId,
                        RelatedProgramCourseId = r.ProgramCourseId,
                        r.Type,
                        RelatedCourse = new
                        {
                            r.ProgramCourse.LocalCode,
                            Title = r.ProgramCourse.CatalogCourse.Title,
                            r.ProgramCourse.Credits
                        },
                        r.CreatedAt
                    })).ToList()
            })
            .FirstOrDefaultAsync();

        if (course is null)
        {
            return NotFound(new
            {
                Message = "درس در برنامه آموزشی پیدا نشد."
            });
        }

        return Ok(course);
    }

    // POST: api/program-courses
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateProgramCourseRequest request)
    {
        var programExists = await _db.AcademicPrograms
            .AnyAsync(x =>
                x.Id == request.AcademicProgramId &&
                x.IsActive);

        if (!programExists)
            return BadRequest(new
            {
                Message = "برنامه آموزشی وجود ندارد یا غیرفعال است."
            });

        var catalogExists = await _db.CatalogCourses
            .AnyAsync(x => x.Id == request.CatalogCourseId);

        if (!catalogExists)
            return BadRequest(new
            {
                Message = "درس انتخاب‌شده در بانک مرکزی وجود ندارد."
            });

        var localCode = request.LocalCode.Trim();

        if (await _db.ProgramCourses.AnyAsync(x =>
            x.AcademicProgramId == request.AcademicProgramId &&
            (x.LocalCode == localCode ||
             x.CatalogCourseId == request.CatalogCourseId)))
        {
            return Conflict(new
            {
                Message = "این درس یا کد محلی قبلاً به برنامه آموزشی اضافه شده است."
            });
        }

        var course = new ProgramCourse
        {
            AcademicProgramId = request.AcademicProgramId,
            CatalogCourseId = request.CatalogCourseId,
            LocalCode = localCode,
            Credits = request.Credits,
            Type = request.Type,
            IsMandatory = request.IsMandatory,
            RecommendedSemester = request.RecommendedSemester
        };

        _db.ProgramCourses.Add(course);
        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = course.Id },
            course);
    }

    // PUT: api/program-courses/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateProgramCourseRequest request)
    {
        var course = await _db.ProgramCourses.FindAsync(id);

        if (course is null)
            return NotFound(new
            {
                Message = "درس برنامه آموزشی پیدا نشد."
            });

        var localCode = request.LocalCode.Trim();

        if (await _db.ProgramCourses.AnyAsync(x =>
            x.Id != id &&
            x.AcademicProgramId == course.AcademicProgramId &&
            x.LocalCode == localCode))
        {
            return Conflict(new
            {
                Message = "این کد محلی برای درس دیگری در همین برنامه استفاده شده است."
            });
        }

        course.LocalCode = localCode;
        course.Credits = request.Credits;
        course.Type = request.Type;
        course.IsMandatory = request.IsMandatory;
        course.RecommendedSemester = request.RecommendedSemester;
        course.IsActive = request.IsActive;

        await _db.SaveChangesAsync();

        return Ok(course);
    }

    // DELETE: api/program-courses/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!await _db.ProgramCourses.AnyAsync(x => x.Id == id))
            return NotFound(new { Message = "درس برنامه آموزشی پیدا نشد." });

        await using var transaction = await _db.Database.BeginTransactionAsync();
        await SmartPlanner.API.Services.AdminCascadeDelete.DeleteProgramCourseAsync(_db, id);
        await transaction.CommitAsync();
        return NoContent();
    }
    [HttpPost("{id:guid}/relations")]
    public async Task<IActionResult> AddRelation(
        Guid id,
        [FromBody] CreateProgramCourseRelationRequest request)
    {
        if (id == request.RelatedProgramCourseId)
            return BadRequest(new
            {
                Message = "یک درس نمی‌تواند پیش‌نیاز یا هم‌نیاز خودش باشد."
            });

        var courses = await _db.ProgramCourses
            .Where(x =>
                x.Id == id ||
                x.Id == request.RelatedProgramCourseId)
            .Select(x => new
            {
                x.Id,
                x.AcademicProgramId
            })
            .ToListAsync();

        if (courses.Count != 2)
            return BadRequest(new
            {
                Message = "یکی از درس‌های انتخاب‌شده وجود ندارد."
            });

        if (courses[0].AcademicProgramId !=
            courses[1].AcademicProgramId)
        {
            return BadRequest(new
            {
                Message = "رابطه فقط بین درس‌های یک برنامه آموزشی مجاز است."
            });
        }

        if (await _db.ProgramCourseRelations.AnyAsync(x =>
            (x.ProgramCourseId == id &&
             x.RelatedProgramCourseId == request.RelatedProgramCourseId) ||
            (x.ProgramCourseId == request.RelatedProgramCourseId &&
             x.RelatedProgramCourseId == id)))
        {
            return Conflict(new
            {
                Message = "بین این دو درس قبلاً رابطه‌ای در همین یا جهت معکوس ثبت شده است."
            });
        }

        var relation = new ProgramCourseRelation
        {
            ProgramCourseId = id,
            RelatedProgramCourseId = request.RelatedProgramCourseId,
            Type = request.Type
        };

        _db.ProgramCourseRelations.Add(relation);
        await _db.SaveChangesAsync();

        return Ok(relation);
    }

    // DELETE: api/program-courses/{id}/relations/{relationId}
    [HttpDelete("{id:guid}/relations/{relationId:guid}")]
    public async Task<IActionResult> DeleteRelation(
        Guid id,
        Guid relationId)
    {
        var relation = await _db.ProgramCourseRelations
            .FirstOrDefaultAsync(x =>
                x.Id == relationId &&
                (x.ProgramCourseId == id ||
                 (x.RelatedProgramCourseId == id &&
                  x.Type == CourseRelationType.Corequisite)));

        if (relation is null)
            return NotFound(new
            {
                Message = "رابطه موردنظر پیدا نشد."
            });

        _db.ProgramCourseRelations.Remove(relation);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
