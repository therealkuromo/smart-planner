
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/class-meetings")]
public class ClassMeetingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ClassMeetingsController(AppDbContext db)
    {
        _db = db;
    }

    // GET: api/class-meetings?courseGroupId={id}
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid courseGroupId)
    {
        if (courseGroupId == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "شناسه گروه درسی الزامی است."
            });
        }

        var groupExists = await _db.CourseGroups
            .AnyAsync(x => x.Id == courseGroupId);

        if (!groupExists)
            return NotFound(new { Message = "گروه درسی پیدا نشد." });

        var meetings = await _db.ClassMeetings
            .AsNoTracking()
            .Where(x => x.CourseGroupId == courseGroupId)
            .OrderBy(x => x.DayOfWeek)
            .ThenBy(x => x.StartTime)
            .ToListAsync();

        return Ok(meetings);
    }

    // POST: api/class-meetings
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateClassMeetingRequest request)
    {
        if (request.StartTime >= request.EndTime)
        {
            return BadRequest(new
            {
                Message = "زمان پایان باید بعد از زمان شروع باشد."
            });
        }

        var groupExists = await _db.CourseGroups
            .AnyAsync(x => x.Id == request.CourseGroupId);

        if (!groupExists)
            return NotFound(new { Message = "گروه درسی پیدا نشد." });

        var hasConflict = await _db.ClassMeetings.AnyAsync(x =>
            x.CourseGroupId == request.CourseGroupId &&
            x.DayOfWeek == request.DayOfWeek &&
            x.StartTime < request.EndTime &&
            request.StartTime < x.EndTime
        );

        if (hasConflict)
        {
            return Conflict(new
            {
                Message = "این جلسه با جلسه دیگری از همین گروه تداخل دارد."
            });
        }

        var meeting = new ClassMeeting
        {
            CourseGroupId = request.CourseGroupId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime
        };

        _db.ClassMeetings.Add(meeting);
        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetAll),
            new { courseGroupId = meeting.CourseGroupId },
            meeting
        );
    }

    // PUT: api/class-meetings/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateClassMeetingRequest request)
    {
        var meeting = await _db.ClassMeetings
            .FirstOrDefaultAsync(x => x.Id == id);

        if (meeting == null)
            return NotFound(new { Message = "جلسه پیدا نشد." });

        if (request.StartTime >= request.EndTime)
        {
            return BadRequest(new
            {
                Message = "زمان پایان باید بعد از زمان شروع باشد."
            });
        }

        var hasConflict = await _db.ClassMeetings.AnyAsync(x =>
            x.CourseGroupId == meeting.CourseGroupId &&
            x.Id != id &&
            x.DayOfWeek == request.DayOfWeek &&
            x.StartTime < request.EndTime &&
            request.StartTime < x.EndTime
        );

        if (hasConflict)
        {
            return Conflict(new
            {
                Message = "این جلسه با جلسه دیگری از همین گروه تداخل دارد."
            });
        }

        meeting.DayOfWeek = request.DayOfWeek;
        meeting.StartTime = request.StartTime;
        meeting.EndTime = request.EndTime;

        await _db.SaveChangesAsync();

        return Ok(meeting);
    }

    // DELETE: api/class-meetings/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var meeting = await _db.ClassMeetings
            .FirstOrDefaultAsync(x => x.Id == id);

        if (meeting == null)
            return NotFound(new { Message = "جلسه پیدا نشد." });

        _db.ClassMeetings.Remove(meeting);
        await _db.SaveChangesAsync();

        return Ok(new { Message = "جلسه با موفقیت حذف شد." });
    }
}
