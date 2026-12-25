
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController : ControllerBase
{
    private readonly AppDbContext _db;

    public CoursesController(AppDbContext db)
    {
        _db = db;
    }

    // GET: api/courses?academicTermId={id}&isActive=true
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid academicTermId,
        [FromQuery] bool? isActive)
    {
        if (academicTermId == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "شناسه نیمسال الزامی است."
            });
        }

        var termExists = await _db.AcademicTerms
            .AnyAsync(x => x.Id == academicTermId);

        if (!termExists)
        {
            return NotFound(new
            {
                Message = "نیمسال موردنظر پیدا نشد."
            });
        }

        var query = _db.Courses
            .Where(x => x.AcademicTermId == academicTermId);

        if (isActive.HasValue)
        {
            query = query.Where(x => x.IsActive == isActive.Value);
        }

        var courses = await query
            .OrderBy(x => x.Code)
            .ToListAsync();

        return Ok(courses);
    }

    // POST: api/courses
    [HttpPost]
    public async Task<IActionResult> Create(CreateCourseRequest request)
    {
        var term = await _db.AcademicTerms
            .FindAsync(request.AcademicTermId);

        if (term is null)
        {
            return NotFound(new
            {
                Message = "نیمسال موردنظر پیدا نشد."
            });
        }

        if (term.Status == AcademicTermStatus.Archived)
        {
            return BadRequest(new
            {
                Message = "امکان ثبت درس در نیمسال بایگانی‌شده وجود ندارد."
            });
        }

        var code = request.Code.Trim();
        var name = request.Name.Trim();

        var exists = await _db.Courses
            .AnyAsync(x =>
                x.AcademicTermId == request.AcademicTermId &&
                x.Code == code);

        if (exists)
        {
            return Conflict(new
            {
                Message = "این کد درس قبلاً در این نیمسال ثبت شده است."
            });
        }

        var course = new Course
        {
            AcademicTermId = request.AcademicTermId,
            Code = code,
            Name = name,
            Credits = request.Credits,
            Type = request.Type,
            IsActive = true
        };

        _db.Courses.Add(course);

        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = course.Id },
            course
        );
    }

    // GET: api/courses/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var course = await _db.Courses
            .Include(x => x.AcademicTerm)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (course is null)
        {
            return NotFound(new
            {
                Message = "درس موردنظر پیدا نشد."
            });
        }

        return Ok(course);
    }

    // PUT: api/courses/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateCourseRequest request)
    {
        var course = await _db.Courses.FindAsync(id);

        if (course is null)
        {
            return NotFound(new
            {
                Message = "درس موردنظر پیدا نشد."
            });
        }

        course.Name = request.Name.Trim();
        course.Credits = request.Credits;
        course.Type = request.Type;
        course.IsActive = request.IsActive;
        course.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(course);
    }

    // DELETE: api/courses/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var course = await _db.Courses.FindAsync(id);

        if (course is null)
        {
            return NotFound(new
            {
                Message = "درس موردنظر پیدا نشد."
            });
        }

        _db.Courses.Remove(course);

        await _db.SaveChangesAsync();

        return NoContent();
    }
}
