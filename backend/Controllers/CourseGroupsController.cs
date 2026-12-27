
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/course-groups")]
public class CourseGroupsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CourseGroupsController(AppDbContext db)
    {
        _db = db;
    }

    // GET: api/course-groups?courseId={id}
    // GET: api/course-groups?termCourseOfferingId={id}
    // GET: api/course-groups?academicTermId={id}
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? courseId,
        [FromQuery] Guid? termCourseOfferingId,
        [FromQuery] Guid? academicTermId)
    {
        if (!courseId.HasValue &&
            !termCourseOfferingId.HasValue &&
            !academicTermId.HasValue)
        {
            return BadRequest(new
            {
                Message = "شناسه درس، ارائه درس یا نیمسال الزامی است."
            });
        }

        var query = _db.CourseGroups
            .AsNoTracking()
            .AsQueryable();

        if (courseId.HasValue)
        {
            var courseExists = await _db.Courses
                .AnyAsync(x => x.Id == courseId.Value);

            if (!courseExists)
            {
                return NotFound(new
                {
                    Message = "درس موردنظر پیدا نشد."
                });
            }

            query = query.Where(x =>
                x.CourseId == courseId.Value);
        }

        if (termCourseOfferingId.HasValue)
        {
            var offeringExists = await _db.TermCourseOfferings
                .AnyAsync(x => x.Id == termCourseOfferingId.Value);

            if (!offeringExists)
            {
                return NotFound(new
                {
                    Message = "ارائه درس موردنظر پیدا نشد."
                });
            }

            query = query.Where(x =>
                x.TermCourseOfferingId == termCourseOfferingId.Value);
        }

        if (academicTermId.HasValue)
        {
            var termExists = await _db.AcademicTerms
                .AnyAsync(x => x.Id == academicTermId.Value);

            if (!termExists)
            {
                return NotFound(new
                {
                    Message = "نیمسال موردنظر پیدا نشد."
                });
            }

            query = query.Where(x =>
                x.TermCourseOffering != null &&
                x.TermCourseOffering.AcademicTermId == academicTermId.Value);
        }

        var groups = await query
            .OrderBy(x => x.GroupNumber)
            .Select(x => new
            {
                x.Id,
                x.CourseId,
                x.TermCourseOfferingId,
                x.GroupNumber,
                x.Capacity,
                x.InstructorId,

                Instructor = x.Instructor == null
                    ? null
                    : new
                    {
                        x.Instructor.Id,
                        FullName = x.Instructor.FirstName + " " +
                                   x.Instructor.LastName
                    },

                Meetings = x.Meetings
                    .OrderBy(m => m.DayOfWeek)
                    .ThenBy(m => m.StartTime)
                    .Select(m => new
                    {
                        m.Id,
                        DayOfWeek = m.DayOfWeek.ToString(),
                        m.StartTime,
                        m.EndTime
                    })
                    .ToList()
            })
            .ToListAsync();

        return Ok(groups);
    }

    // POST: api/course-groups
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateCourseGroupRequest request)
    {
        if (request.CourseId == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "شناسه درس الزامی است."
            });
        }

        var course = await _db.Courses
            .Include(x => x.AcademicTerm)
            .FirstOrDefaultAsync(x => x.Id == request.CourseId);

        if (course is null)
        {
            return NotFound(new
            {
                Message = "درس موردنظر پیدا نشد."
            });
        }

        var exists = await _db.CourseGroups
            .AnyAsync(x =>
                x.CourseId == request.CourseId &&
                x.GroupNumber == request.GroupNumber);

        if (exists)
        {
            return Conflict(new
            {
                Message = "این شماره گروه قبلاً برای این درس ثبت شده است."
            });
        }

        var group = new CourseGroup
        {
            CourseId = request.CourseId,
            GroupNumber = request.GroupNumber,
            Capacity = request.Capacity
        };

        _db.CourseGroups.Add(group);

        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetAll),
            new { courseId = group.CourseId },
            group
        );
    }

    // PUT: api/course-groups/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateCourseGroupRequest request)
    {
        var group = await _db.CourseGroups
            .FirstOrDefaultAsync(x => x.Id == id);

        if (group is null)
        {
            return NotFound(new
            {
                Message = "گروه موردنظر پیدا نشد."
            });
        }

        var duplicate = await _db.CourseGroups
            .AnyAsync(x =>
                x.CourseId == group.CourseId &&
                x.GroupNumber == request.GroupNumber &&
                x.Id != id);

        if (duplicate)
        {
            return Conflict(new
            {
                Message = "این شماره گروه قبلاً برای این درس ثبت شده است."
            });
        }

        group.GroupNumber = request.GroupNumber;
        group.Capacity = request.Capacity;
        group.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(group);
    }

    // DELETE: api/course-groups/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var group = await _db.CourseGroups
            .FirstOrDefaultAsync(x => x.Id == id);

        if (group is null)
        {
            return NotFound(new
            {
                Message = "گروه موردنظر پیدا نشد."
            });
        }

        _db.CourseGroups.Remove(group);

        await _db.SaveChangesAsync();

        return NoContent();
    }
}
