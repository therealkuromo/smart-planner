
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/course-relations")]
public class CourseRelationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CourseRelationsController(AppDbContext db)
    {
        _db = db;
    }

    // دریافت روابط آموزشی یک درس
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] Guid courseId)
    {
        if (courseId == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "شناسه درس الزامی است."
            });
        }

        var courseExists = await _db.Courses
            .AnyAsync(x => x.Id == courseId);

        if (!courseExists)
        {
            return NotFound(new
            {
                Message = "درس موردنظر پیدا نشد."
            });
        }

        var relations = await _db.CourseRelations
            .Where(x => x.CourseId == courseId)
            .Include(x => x.RelatedCourse)
            .OrderBy(x => x.Type)
            .Select(x => new
            {
                x.Id,
                x.CourseId,
                x.RelatedCourseId,
                RelatedCourseCode = x.RelatedCourse.Code,
                RelatedCourseName = x.RelatedCourse.Name,
                x.Type,
                x.CreatedAt
            })
            .ToListAsync();

        return Ok(relations);
    }

    // ثبت رابطه آموزشی
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateCourseRelationRequest request)
    {
        if (request.CourseId == Guid.Empty ||
            request.RelatedCourseId == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "شناسه هر دو درس الزامی است."
            });
        }

        if (request.CourseId == request.RelatedCourseId)
        {
            return BadRequest(new
            {
                Message = "یک درس نمی‌تواند پیش‌نیاز یا هم‌نیاز خودش باشد."
            });
        }


        var course = await _db.Courses
            .FirstOrDefaultAsync(x => x.Id == request.CourseId);

        if (course is null)
        {
            return NotFound(new
            {
                Message = "درس اصلی پیدا نشد."
            });
        }

        var relatedCourse = await _db.Courses
            .FirstOrDefaultAsync(x => x.Id == request.RelatedCourseId);

        if (relatedCourse is null)
        {
            return NotFound(new
            {
                Message = "درس مرتبط پیدا نشد."
            });
        }

        if (course.AcademicTermId != relatedCourse.AcademicTermId)
        {
            return BadRequest(new
            {
                Message = "دو درس باید متعلق به یک نیمسال باشند."
            });
        }
    if (request.Type == CourseRelationType.Prerequisite)
{
    var createsCycle = await WouldCreatePrerequisiteCycleAsync(
        request.CourseId,
        request.RelatedCourseId,
        course.AcademicTermId
    );

    if (createsCycle)
    {
        return BadRequest(new
        {
            Message = "ثبت این پیش‌نیاز باعث ایجاد چرخه در روابط پیش‌نیازی می‌شود."
        });
    }
}
        var exists = await _db.CourseRelations
            .AnyAsync(x =>
                x.CourseId == request.CourseId &&
                x.RelatedCourseId == request.RelatedCourseId);

        if (exists)
        {
            return Conflict(new
            {
                Message = "این رابطه آموزشی قبلاً ثبت شده است."
            });
        }

        var relation = new CourseRelation
        {
            CourseId = request.CourseId,
            RelatedCourseId = request.RelatedCourseId,
            Type = request.Type
        };

        _db.CourseRelations.Add(relation);

        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetAll),
            new { courseId = relation.CourseId },
            relation
        );
    }

    // حذف رابطه آموزشی
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var relation = await _db.CourseRelations.FindAsync(id);

        if (relation is null)
        {
            return NotFound(new
            {
                Message = "رابطه آموزشی موردنظر پیدا نشد."
            });
        }

        _db.CourseRelations.Remove(relation);

        await _db.SaveChangesAsync();

        return NoContent();
    }

private async Task<bool> WouldCreatePrerequisiteCycleAsync(
    Guid courseId,
    Guid relatedCourseId,
    Guid academicTermId)
{
    var relations = await _db.CourseRelations
        .Where(x =>
            x.Type == CourseRelationType.Prerequisite &&
            x.Course.AcademicTermId == academicTermId)
        .Select(x => new
        {
            x.CourseId,
            x.RelatedCourseId
        })
        .ToListAsync();

    var visited = new HashSet<Guid>();
    var queue = new Queue<Guid>();

    queue.Enqueue(relatedCourseId);

    while (queue.Count > 0)
    {
        var currentCourseId = queue.Dequeue();

        if (currentCourseId == courseId)
        {
            return true;
        }

        if (!visited.Add(currentCourseId))
        {
            continue;
        }

        var nextCourses = relations
            .Where(x => x.CourseId == currentCourseId)
            .Select(x => x.RelatedCourseId);

        foreach (var nextCourseId in nextCourses)
        {
            if (!visited.Contains(nextCourseId))
            {
                queue.Enqueue(nextCourseId);
            }
        }
    }

    return false;
}

}
