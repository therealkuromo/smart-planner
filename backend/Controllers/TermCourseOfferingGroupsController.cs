using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/term-course-offerings/{offeringId:guid}/groups")]
public class TermCourseOfferingGroupsController : ControllerBase
{
    private readonly AppDbContext _db;

    public TermCourseOfferingGroupsController(AppDbContext db)
    {
        _db = db;
    }

    // GET: api/term-course-offerings/{offeringId}/groups
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll(Guid offeringId)
    {
        var exists = await _db.TermCourseOfferings
            .AnyAsync(x => x.Id == offeringId);

        if (!exists)
            return NotFound(new { Message = "ارائه درس پیدا نشد." });

        var groups = await _db.CourseGroups
            .AsNoTracking()
            .Where(x => x.TermCourseOfferingId == offeringId)
            .OrderBy(x => x.GroupNumber)
            .Select(x => new
            {
                x.Id,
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
                    .ToList(),
                x.CreatedAt,
                x.UpdatedAt
            })
            .ToListAsync();

        return Ok(groups);
    }

    // GET: api/term-course-offering-groups/{id}
    [HttpGet("~/api/term-course-offering-groups/{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var group = await _db.CourseGroups
            .AsNoTracking()
            .Where(x => x.Id == id && x.TermCourseOfferingId != null)
            .Select(x => new
            {
                x.Id,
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
            .FirstOrDefaultAsync();

        if (group is null)
            return NotFound(new { Message = "گروه جدید پیدا نشد." });

        return Ok(group);
    }

    // POST: api/term-course-offerings/{offeringId}/groups
    [HttpPost]
    public async Task<IActionResult> Create(
        Guid offeringId,
        [FromBody] CreateOfferingGroupRequest request)
    {
        var offering = await _db.TermCourseOfferings
            .Include(x => x.AcademicTerm)
            .FirstOrDefaultAsync(x => x.Id == offeringId);

        if (offering is null)
            return NotFound(new { Message = "ارائه درس پیدا نشد." });

        if (!offering.IsActive)
            return BadRequest(new { Message = "این ارائه درس غیرفعال است." });

        if (offering.AcademicTerm.Status == AcademicTermStatus.Archived)
            return BadRequest(new { Message = "امکان ایجاد گروه در نیمسال بایگانی‌شده وجود ندارد." });

        if (request.InstructorId.HasValue)
        {
            var instructor = await _db.Instructors
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.InstructorId.Value);

            if (instructor is null)
                return BadRequest(new { Message = "استاد انتخاب‌شده پیدا نشد." });

            if (!offering.AcademicTerm.UniversityId.HasValue ||
                instructor.UniversityId != offering.AcademicTerm.UniversityId)
            {
                return BadRequest(new
                {
                    Message = "استاد باید متعلق به دانشگاه همین نیمسال باشد."
                });
            }
        }

        var duplicate = await _db.CourseGroups.AnyAsync(x =>
            x.TermCourseOfferingId == offeringId &&
            x.GroupNumber == request.GroupNumber);

        if (duplicate)
            return Conflict(new { Message = "این شماره گروه قبلاً برای این ارائه درس ثبت شده است." });

        var group = new CourseGroup
        {
            TermCourseOfferingId = offeringId,
            CourseId = null,
            GroupNumber = request.GroupNumber,
            Capacity = request.Capacity,
            InstructorId = request.InstructorId
        };

        _db.CourseGroups.Add(group);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                Message = "ثبت گروه انجام نشد؛ احتمالاً شماره گروه تکراری است."
            });
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = group.Id },
            new
            {
                group.Id,
                group.TermCourseOfferingId,
                group.GroupNumber,
                group.Capacity,
                group.InstructorId
            });
    }

    // PUT: api/term-course-offering-groups/{id}
    [HttpPut("~/api/term-course-offering-groups/{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateOfferingGroupRequest request)
    {
        var group = await _db.CourseGroups
            .Include(x => x.TermCourseOffering)
                .ThenInclude(x => x!.AcademicTerm)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.TermCourseOfferingId != null);

        if (group is null)
            return NotFound(new { Message = "گروه جدید پیدا نشد." });

        var offering = group.TermCourseOffering!;

        if (!offering.IsActive)
            return BadRequest(new { Message = "ارائه درس غیرفعال است." });

        if (offering.AcademicTerm.Status == AcademicTermStatus.Archived)
            return BadRequest(new { Message = "امکان ویرایش گروه در نیمسال بایگانی‌شده وجود ندارد." });

        if (request.InstructorId.HasValue)
        {
            var instructor = await _db.Instructors
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.InstructorId.Value);

            if (instructor is null)
                return BadRequest(new { Message = "استاد انتخاب‌شده پیدا نشد." });

            if (!offering.AcademicTerm.UniversityId.HasValue ||
                instructor.UniversityId != offering.AcademicTerm.UniversityId)
            {
                return BadRequest(new
                {
                    Message = "استاد باید متعلق به دانشگاه همین نیمسال باشد."
                });
            }
        }

        var duplicate = await _db.CourseGroups.AnyAsync(x =>
            x.TermCourseOfferingId == group.TermCourseOfferingId &&
            x.GroupNumber == request.GroupNumber &&
            x.Id != id);

        if (duplicate)
            return Conflict(new { Message = "این شماره گروه قبلاً برای این ارائه درس ثبت شده است." });

        group.GroupNumber = request.GroupNumber;
        group.Capacity = request.Capacity;
        group.InstructorId = request.InstructorId;
        group.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                Message = "ویرایش گروه انجام نشد؛ احتمالاً شماره گروه تکراری است."
            });
        }

        return Ok(new
        {
            group.Id,
            group.TermCourseOfferingId,
            group.GroupNumber,
            group.Capacity,
            group.InstructorId,
            group.UpdatedAt
        });
    }

    // DELETE: api/term-course-offering-groups/{id}
    [HttpDelete("~/api/term-course-offering-groups/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!await _db.CourseGroups.AnyAsync(x => x.Id == id && x.TermCourseOfferingId != null))
            return NotFound(new { Message = "گروه پیدا نشد." });

        await using var transaction = await _db.Database.BeginTransactionAsync();
        await SmartPlanner.API.Services.AdminCascadeDelete.DeleteGroupAsync(_db, id);
        await transaction.CommitAsync();
        return NoContent();
    }
    [HttpDelete("~/api/term-course-offering-groups/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var group = await _db.CourseGroups
            .Include(x => x.TermCourseOffering)
                .ThenInclude(x => x!.AcademicTerm)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.TermCourseOfferingId != null);

        if (group is null)
            return NotFound(new { Message = "گروه جدید پیدا نشد." });

        if (!group.TermCourseOffering!.IsActive)
            return BadRequest(new { Message = "ارائه درس غیرفعال است." });

        if (group.TermCourseOffering.AcademicTerm.Status ==
            AcademicTermStatus.Archived)
        {
            return BadRequest(new
            {
                Message = "امکان حذف گروه از نیمسال بایگانی‌شده وجود ندارد."
            });
        }

        _db.CourseGroups.Remove(group);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                Message = "این گروه به اطلاعات دیگری وابسته است و قابل حذف نیست."
            });
        }

        return NoContent();
    }
}

public class CreateOfferingGroupRequest
{
    [Range(1, 999)]
    public int GroupNumber { get; set; }

    [Range(0, 500)]
    public int Capacity { get; set; }

    public Guid? InstructorId { get; set; }
}

public class UpdateOfferingGroupRequest
{
    [Range(1, 999)]
    public int GroupNumber { get; set; }

    [Range(0, 500)]
    public int Capacity { get; set; }

    public Guid? InstructorId { get; set; }
}
