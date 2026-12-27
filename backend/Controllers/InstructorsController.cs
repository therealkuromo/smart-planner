using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/instructors")]
public class InstructorsController : ControllerBase
{
    private readonly AppDbContext _db;

    public InstructorsController(AppDbContext db)
    {
        _db = db;
    }

    // GET: api/instructors?universityId={id}&search={text}
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? universityId,
        [FromQuery] string? search)
    {
        var query = _db.Instructors
            .AsNoTracking()
            .AsQueryable();

        if (universityId.HasValue)
        {
            query = query.Where(x =>
                x.UniversityId == universityId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(x =>
                x.FirstName.Contains(search) ||
                x.LastName.Contains(search) ||
                (x.FirstName + " " + x.LastName).Contains(search) ||
                (x.PersonnelCode != null &&
                 x.PersonnelCode.Contains(search)));
        }

        var instructors = await query
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .Select(x => new
            {
                x.Id,
                x.UniversityId,
                UniversityName = x.University != null
                    ? x.University.Name
                    : null,
                x.FirstName,
                x.LastName,
                FullName = x.FirstName + " " + x.LastName,
                x.PersonnelCode,
                x.PhoneNumber,
                x.CreatedAt,
                x.UpdatedAt
            })
            .ToListAsync();

        return Ok(instructors);
    }

    // GET: api/instructors/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var instructor = await _db.Instructors
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.UniversityId,
                UniversityName = x.University != null
                    ? x.University.Name
                    : null,
                x.FirstName,
                x.LastName,
                FullName = x.FirstName + " " + x.LastName,
                x.PersonnelCode,
                x.PhoneNumber,
                x.CreatedAt,
                x.UpdatedAt
            })
            .FirstOrDefaultAsync();

        if (instructor is null)
            return NotFound(new { Message = "استاد موردنظر پیدا نشد." });

        return Ok(instructor);
    }

    // POST: api/instructors
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateInstructorRequest request)
    {
        if (request.UniversityId == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "انتخاب دانشگاه الزامی است."
            });
        }

        var universityExists = await _db.Universities
            .AnyAsync(x => x.Id == request.UniversityId);

        if (!universityExists)
        {
            return BadRequest(new
            {
                Message = "دانشگاه انتخاب‌شده پیدا نشد."
            });
        }

        var personnelCode = Normalize(request.PersonnelCode);

        if (personnelCode != null)
        {
            var duplicate = await _db.Instructors.AnyAsync(x =>
                x.UniversityId == request.UniversityId &&
                x.PersonnelCode == personnelCode);

            if (duplicate)
            {
                return Conflict(new
                {
                    Message = "این کد پرسنلی قبلاً در همین دانشگاه ثبت شده است."
                });
            }
        }

        var instructor = new Instructor
        {
            UniversityId = request.UniversityId,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PersonnelCode = personnelCode,
            PhoneNumber = Normalize(request.PhoneNumber)
        };

        _db.Instructors.Add(instructor);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                Message = "ثبت استاد انجام نشد. احتمالاً کد پرسنلی تکراری است."
            });
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = instructor.Id },
            new
            {
                instructor.Id,
                instructor.UniversityId,
                instructor.FirstName,
                instructor.LastName,
                instructor.PersonnelCode,
                instructor.PhoneNumber,
                instructor.CreatedAt
            });
    }

    // PUT: api/instructors/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateInstructorRequest request)
    {
        var instructor = await _db.Instructors
            .FirstOrDefaultAsync(x => x.Id == id);

        if (instructor is null)
            return NotFound(new { Message = "استاد موردنظر پیدا نشد." });

        var personnelCode = Normalize(request.PersonnelCode);

        if (personnelCode != null)
        {
            var duplicate = await _db.Instructors.AnyAsync(x =>
                x.UniversityId == instructor.UniversityId &&
                x.PersonnelCode == personnelCode &&
                x.Id != id);

            if (duplicate)
            {
                return Conflict(new
                {
                    Message = "این کد پرسنلی متعلق به استاد دیگری در همین دانشگاه است."
                });
            }
        }

        instructor.FirstName = request.FirstName.Trim();
        instructor.LastName = request.LastName.Trim();
        instructor.PersonnelCode = personnelCode;
        instructor.PhoneNumber = Normalize(request.PhoneNumber);
        instructor.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                Message = "ویرایش استاد انجام نشد. احتمالاً کد پرسنلی تکراری است."
            });
        }

        return Ok(new
        {
            instructor.Id,
            instructor.UniversityId,
            instructor.FirstName,
            instructor.LastName,
            instructor.PersonnelCode,
            instructor.PhoneNumber,
            instructor.UpdatedAt
        });
    }

    // DELETE: api/instructors/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var instructor = await _db.Instructors
            .FirstOrDefaultAsync(x => x.Id == id);

        if (instructor is null)
            return NotFound(new { Message = "استاد موردنظر پیدا نشد." });

        _db.Instructors.Remove(instructor);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                Message = "حذف استاد به دلیل وجود وابستگی‌های ثبت‌شده امکان‌پذیر نیست."
            });
        }

        return NoContent();
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}
