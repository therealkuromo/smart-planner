using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/universities")]
public class UniversitiesController : ControllerBase
{
    private readonly AppDbContext _db;

    public UniversitiesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool? isActive)
    {
        var query = _db.Universities.AsNoTracking().AsQueryable();

        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        var result = await query
            .OrderBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Code,
                x.IsActive,
                x.CreatedAt,
                ProgramsCount = x.AcademicPrograms.Count,
                TermsCount = x.AcademicTerms.Count,
                InstructorsCount = x.Instructors.Count
            })
            .ToListAsync();

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var university = await _db.Universities
            .AsNoTracking()
            .Include(x => x.AcademicPrograms)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (university is null)
            return NotFound(new { Message = "دانشگاه پیدا نشد." });

        return Ok(university);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUniversityRequest request)
    {
        var code = request.Code.Trim();

        if (await _db.Universities.AnyAsync(x => x.Code == code))
            return Conflict(new { Message = "کد این دانشگاه قبلاً ثبت شده است." });

        var university = new University
        {
            Name = request.Name.Trim(),
            Code = code
        };

        _db.Universities.Add(university);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = university.Id }, university);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUniversityRequest request)
    {
        var university = await _db.Universities.FindAsync(id);

        if (university is null)
            return NotFound(new { Message = "دانشگاه پیدا نشد." });

        var code = request.Code.Trim();

        if (await _db.Universities.AnyAsync(x => x.Id != id && x.Code == code))
            return Conflict(new { Message = "کد این دانشگاه قبلاً برای دانشگاه دیگری ثبت شده است." });

        university.Name = request.Name.Trim();
        university.Code = code;
        university.IsActive = request.IsActive;

        await _db.SaveChangesAsync();
        return Ok(university);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var university = await _db.Universities.FindAsync(id);

        if (university is null)
            return NotFound(new { Message = "دانشگاه پیدا نشد." });

        var hasDependencies =
            await _db.AcademicPrograms.AnyAsync(x => x.UniversityId == id) ||
            await _db.AcademicTerms.AnyAsync(x => x.UniversityId == id) ||
            await _db.Instructors.AnyAsync(x => x.UniversityId == id);

        if (hasDependencies)
            return Conflict(new { Message = "این دانشگاه دارای رشته، نیمسال یا استاد است و قابل حذف نیست." });

        _db.Universities.Remove(university);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
