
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

    // GET: api/instructors
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var instructors = await _db.Instructors
            .AsNoTracking()
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .ToListAsync();

        return Ok(instructors);
    }

    // GET: api/instructors/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var instructor = await _db.Instructors
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (instructor == null)
        {
            return NotFound(new { Message = "استاد موردنظر پیدا نشد." });
        }

        return Ok(instructor);
    }

    // POST: api/instructors
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateInstructorRequest request)
    {
        var personnelCode = Normalize(request.PersonnelCode);

        if (personnelCode != null)
        {
            var duplicate = await _db.Instructors
                .AnyAsync(x => x.PersonnelCode == personnelCode);

            if (duplicate)
            {
                return Conflict(new
                {
                    Message = "این کد پرسنلی قبلاً ثبت شده است."
                });
            }
        }

        var instructor = new Instructor
        {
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
            instructor
        );
    }

    // PUT: api/instructors/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateInstructorRequest request)
    {
        var instructor = await _db.Instructors
            .FirstOrDefaultAsync(x => x.Id == id);

        if (instructor == null)
        {
            return NotFound(new { Message = "استاد موردنظر پیدا نشد." });
        }

        var personnelCode = Normalize(request.PersonnelCode);

        if (personnelCode != null)
        {
            var duplicate = await _db.Instructors.AnyAsync(
                x => x.PersonnelCode == personnelCode && x.Id != id
            );

            if (duplicate)
            {
                return Conflict(new
                {
                    Message = "این کد پرسنلی متعلق به استاد دیگری است."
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

        return Ok(instructor);
    }

    // DELETE: api/instructors/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var instructor = await _db.Instructors
            .FirstOrDefaultAsync(x => x.Id == id);

        if (instructor == null)
        {
            return NotFound(new { Message = "استاد موردنظر پیدا نشد." });
        }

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

        return Ok(new { Message = "استاد با موفقیت حذف شد." });
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}
