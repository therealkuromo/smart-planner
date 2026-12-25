
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;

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
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid courseId)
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

        var groups = await _db.CourseGroups
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .OrderBy(x => x.GroupNumber)
            .Select(x => new
            {
                x.Id,
                x.CourseId,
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

        if (course.AcademicTerm.Status == AcademicTermStatus.Archived)
        {
            return BadRequest(new
            {
                Message = "امکان ثبت گروه برای نیمسال بایگانی‌شده وجود ندارد."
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
