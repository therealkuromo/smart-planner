using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/term-course-offerings/{offeringId:guid}/groups/{groupId:guid}/meetings")]
public class TermCourseOfferingMeetingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public TermCourseOfferingMeetingsController(AppDbContext db)
    {
        _db = db;
    }

    private async Task<CourseGroup?> FindGroup(Guid offeringId, Guid groupId)
    {
        return await _db.CourseGroups
            .Include(x => x.TermCourseOffering)
                .ThenInclude(x => x!.AcademicTerm)
            .FirstOrDefaultAsync(x =>
                x.Id == groupId &&
                x.TermCourseOfferingId == offeringId);
    }

    private IActionResult? ValidateOffering(CourseGroup group)
    {
        var offering = group.TermCourseOffering;

        if (offering is null)
            return NotFound(new { Message = "ارائه درس پیدا نشد." });

        if (!offering.IsActive)
            return BadRequest(new { Message = "ارائه درس غیرفعال است." });

        if (offering.AcademicTerm.Status == AcademicTermStatus.Archived)
            return BadRequest(new
            {
                Message = "امکان تغییر جلسات در نیمسال بایگانی‌شده وجود ندارد."
            });

        return null;
    }

    private static bool IsValidMeeting(
        WeekDay day,
        TimeOnly start,
        TimeOnly end)
    {
        return Enum.IsDefined(typeof(WeekDay), day) &&
               start < end;
    }

    // GET:
    // api/term-course-offerings/{offeringId}/groups/{groupId}/meetings
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        Guid offeringId,
        Guid groupId)
    {
        var group = await FindGroup(offeringId, groupId);

        if (group is null)
            return NotFound(new { Message = "گروه در این ارائه درس پیدا نشد." });

        var meetings = await _db.ClassMeetings
            .AsNoTracking()
            .Where(x => x.CourseGroupId == groupId)
            .OrderBy(x => x.DayOfWeek)
            .ThenBy(x => x.StartTime)
            .Select(x => new
            {
                x.Id,
                x.CourseGroupId,
                DayOfWeek = x.DayOfWeek.ToString(),
                x.StartTime,
                x.EndTime,
                x.CreatedAt
            })
            .ToListAsync();

        return Ok(meetings);
    }

    // GET:
    // api/term-course-offerings/{offeringId}/groups/{groupId}/meetings/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid offeringId,
        Guid groupId,
        Guid id)
    {
        var meeting = await _db.ClassMeetings
            .AsNoTracking()
            .Where(x =>
                x.Id == id &&
                x.CourseGroupId == groupId &&
                x.CourseGroup.TermCourseOfferingId == offeringId)
            .Select(x => new
            {
                x.Id,
                x.CourseGroupId,
                DayOfWeek = x.DayOfWeek.ToString(),
                x.StartTime,
                x.EndTime,
                x.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (meeting is null)
            return NotFound(new { Message = "جلسه پیدا نشد." });

        return Ok(meeting);
    }

    // POST:
    // api/term-course-offerings/{offeringId}/groups/{groupId}/meetings
    [HttpPost]
    public async Task<IActionResult> Create(
        Guid offeringId,
        Guid groupId,
        [FromBody] CreateOfferingMeetingRequest request)
    {
        var group = await FindGroup(offeringId, groupId);

        if (group is null)
            return NotFound(new { Message = "گروه در این ارائه درس پیدا نشد." });

        var validation = ValidateOffering(group);

        if (validation is not null)
            return validation;

        if (!IsValidMeeting(
                request.DayOfWeek,
                request.StartTime,
                request.EndTime))
        {
            return BadRequest(new
            {
                Message = "روز هفته یا بازه زمانی واردشده معتبر نیست. زمان پایان باید بعد از زمان شروع باشد."
            });
        }

        var hasConflict = await _db.ClassMeetings.AnyAsync(x =>
            x.CourseGroupId == groupId &&
            x.DayOfWeek == request.DayOfWeek &&
            x.StartTime < request.EndTime &&
            request.StartTime < x.EndTime);

        if (hasConflict)
        {
            return Conflict(new
            {
                Message = "این جلسه با جلسه دیگری از همین گروه تداخل زمانی دارد."
            });
        }

        var meeting = new ClassMeeting
        {
            CourseGroupId = groupId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime
        };

        _db.ClassMeetings.Add(meeting);

        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new
            {
                offeringId,
                groupId,
                id = meeting.Id
            },
            new
            {
                meeting.Id,
                meeting.CourseGroupId,
                DayOfWeek = meeting.DayOfWeek.ToString(),
                meeting.StartTime,
                meeting.EndTime,
                meeting.CreatedAt
            });
    }

    // PUT:
    // api/term-course-offerings/{offeringId}/groups/{groupId}/meetings/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid offeringId,
        Guid groupId,
        Guid id,
        [FromBody] UpdateOfferingMeetingRequest request)
    {
        var group = await FindGroup(offeringId, groupId);

        if (group is null)
            return NotFound(new { Message = "گروه در این ارائه درس پیدا نشد." });

        var validation = ValidateOffering(group);

        if (validation is not null)
            return validation;

        var meeting = await _db.ClassMeetings
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.CourseGroupId == groupId);

        if (meeting is null)
            return NotFound(new { Message = "جلسه پیدا نشد." });

        if (!IsValidMeeting(
                request.DayOfWeek,
                request.StartTime,
                request.EndTime))
        {
            return BadRequest(new
            {
                Message = "روز هفته یا بازه زمانی واردشده معتبر نیست. زمان پایان باید بعد از زمان شروع باشد."
            });
        }

        var hasConflict = await _db.ClassMeetings.AnyAsync(x =>
            x.CourseGroupId == groupId &&
            x.Id != id &&
            x.DayOfWeek == request.DayOfWeek &&
            x.StartTime < request.EndTime &&
            request.StartTime < x.EndTime);

        if (hasConflict)
        {
            return Conflict(new
            {
                Message = "این جلسه با جلسه دیگری از همین گروه تداخل زمانی دارد."
            });
        }

        meeting.DayOfWeek = request.DayOfWeek;
        meeting.StartTime = request.StartTime;
        meeting.EndTime = request.EndTime;

        await _db.SaveChangesAsync();

        return Ok(new
        {
            meeting.Id,
            meeting.CourseGroupId,
            DayOfWeek = meeting.DayOfWeek.ToString(),
            meeting.StartTime,
            meeting.EndTime,
            meeting.CreatedAt
        });
    }

    // DELETE:
    // api/term-course-offerings/{offeringId}/groups/{groupId}/meetings/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid offeringId,
        Guid groupId,
        Guid id)
    {
        var group = await FindGroup(offeringId, groupId);

        if (group is null)
            return NotFound(new { Message = "گروه در این ارائه درس پیدا نشد." });

        var validation = ValidateOffering(group);

        if (validation is not null)
            return validation;

        var meeting = await _db.ClassMeetings
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.CourseGroupId == groupId);

        if (meeting is null)
            return NotFound(new { Message = "جلسه پیدا نشد." });

        _db.ClassMeetings.Remove(meeting);

        await _db.SaveChangesAsync();

        return NoContent();
    }
}

public class CreateOfferingMeetingRequest
{
    public WeekDay DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }
}

public class UpdateOfferingMeetingRequest
{
    public WeekDay DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }
}
