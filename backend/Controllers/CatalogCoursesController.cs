using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/catalog/courses")]
public class CatalogCoursesController : ControllerBase
{
    private readonly AppDbContext _db;

    public CatalogCoursesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search)
    {
        var query = _db.CatalogCourses
            .AsNoTracking()
            .Include(x => x.Codes)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.Title.Contains(term) ||
                (x.EnglishTitle != null && x.EnglishTitle.Contains(term)) ||
                x.Codes.Any(c => c.Code == term));
        }

        var courses = await query
            .OrderBy(x => x.Title)
            .ToListAsync();

        return Ok(courses);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var course = await _db.CatalogCourses
            .AsNoTracking()
            .Include(x => x.Codes)
            .FirstOrDefaultAsync(x => x.Id == id);

        return course is null
            ? NotFound(new { Message = "درس در بانک جهانی پیدا نشد." })
            : Ok(course);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCatalogCourseRequest request)
    {
        var course = new CatalogCourse
        {
            Title = request.Title.Trim(),
            EnglishTitle = Normalize(request.EnglishTitle),
            Description = Normalize(request.Description)
        };

        if (!string.IsNullOrWhiteSpace(request.GlobalCode))
        {
            var code = request.GlobalCode.Trim();
            var exists = await _db.CourseCodes.AnyAsync(x =>
                x.Source == "Global" && x.Code == code);

            if (exists)
                return Conflict(new { Message = "این کد جهانی قبلاً ثبت شده است." });

            course.Codes.Add(new CourseCode
            {
                Code = code,
                Source = "Global"
            });
        }

        _db.CatalogCourses.Add(course);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = course.Id }, course);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCatalogCourseRequest request)
    {
        var course = await _db.CatalogCourses.FindAsync(id);

        if (course is null)
            return NotFound(new { Message = "درس در بانک جهانی پیدا نشد." });

        course.Title = request.Title.Trim();
        course.EnglishTitle = Normalize(request.EnglishTitle);
        course.Description = Normalize(request.Description);

        await _db.SaveChangesAsync();
        return Ok(course);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var course = await _db.CatalogCourses
            .Include(x => x.Codes)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (course is null)
            return NotFound(new { Message = "درس در بانک جهانی پیدا نشد." });

        var used = await _db.ProgramCourses
            .AnyAsync(x => x.CatalogCourseId == id);

        if (used)
        {
            return Conflict(new
            {
                Message = "این درس در برنامه آموزشی حداقل یک رشته استفاده شده است. ابتدا وابستگی‌های برنامه آموزشی را حذف کنید."
            });
        }

        _db.CatalogCourses.Remove(course);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
