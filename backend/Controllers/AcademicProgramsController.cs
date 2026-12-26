using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/academic-programs")]
public class AcademicProgramsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AcademicProgramsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? universityId,
        [FromQuery] bool? isActive)
    {
        var query = _db.AcademicPrograms
            .AsNoTracking()
            .Include(x => x.University)
            .AsQueryable();

        if (universityId.HasValue)
            query = query.Where(x => x.UniversityId == universityId.Value);

        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        var result = await query
            .OrderBy(x => x.University!.Name)
            .ThenBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.UniversityId,
                UniversityName = x.University!.Name,
                x.Name,
                x.Code,
                x.DegreeLevel,
                x.IsActive,
                x.CreatedAt,
                CoursesCount = x.ProgramCourses.Count
            })
            .ToListAsync();

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var program = await _db.AcademicPrograms
            .AsNoTracking()
            .Include(x => x.University)
            .Include(x => x.ProgramCourses)
                .ThenInclude(x => x.CatalogCourse)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (program is null)
            return NotFound(new { Message = "برنامه آموزشی پیدا نشد." });

        return Ok(program);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAcademicProgramRequest request)
    {
        var universityExists = await _db.Universities
            .AnyAsync(x => x.Id == request.UniversityId);

        if (!universityExists)
            return BadRequest(new { Message = "دانشگاه انتخاب‌شده وجود ندارد." });

        var code = request.Code.Trim();

        if (await _db.AcademicPrograms.AnyAsync(x =>
            x.UniversityId == request.UniversityId && x.Code == code))
        {
            return Conflict(new { Message = "این کد برای یکی از رشته‌های این دانشگاه ثبت شده است." });
        }

        var program = new AcademicProgram
        {
            UniversityId = request.UniversityId,
            Name = request.Name.Trim(),
            Code = code,
            DegreeLevel = Normalize(request.DegreeLevel)
        };

        _db.AcademicPrograms.Add(program);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = program.Id }, program);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAcademicProgramRequest request)
    {
        var program = await _db.AcademicPrograms.FindAsync(id);

        if (program is null)
            return NotFound(new { Message = "برنامه آموزشی پیدا نشد." });

        var code = request.Code.Trim();

        if (await _db.AcademicPrograms.AnyAsync(x =>
            x.Id != id &&
            x.UniversityId == program.UniversityId &&
            x.Code == code))
        {
            return Conflict(new { Message = "این کد برای رشته دیگری در همین دانشگاه ثبت شده است." });
        }

        program.Name = request.Name.Trim();
        program.Code = code;
        program.DegreeLevel = Normalize(request.DegreeLevel);
        program.IsActive = request.IsActive;

        await _db.SaveChangesAsync();
        return Ok(program);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var program = await _db.AcademicPrograms.FindAsync(id);

        if (program is null)
            return NotFound(new { Message = "برنامه آموزشی پیدا نشد." });

        var hasCourses = await _db.ProgramCourses
            .AnyAsync(x => x.AcademicProgramId == id);

        if (hasCourses)
            return Conflict(new { Message = "این برنامه آموزشی دارای درس است؛ ابتدا وابستگی‌های آن را حذف کنید." });

        _db.AcademicPrograms.Remove(program);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
