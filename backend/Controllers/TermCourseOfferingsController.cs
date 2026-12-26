using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/term-course-offerings")]
public class TermCourseOfferingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public TermCourseOfferingsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? academicTermId,
        [FromQuery] Guid? academicProgramId,
        [FromQuery] bool? isActive)
    {
        var query = _db.TermCourseOfferings
            .AsNoTracking()
            .Include(x => x.AcademicTerm)
            .Include(x => x.ProgramCourse)
                .ThenInclude(x => x.CatalogCourse)
            .Include(x => x.ProgramCourse)
                .ThenInclude(x => x.AcademicProgram)
            .AsQueryable();

        if (academicTermId.HasValue)
            query = query.Where(x => x.AcademicTermId == academicTermId.Value);

        if (academicProgramId.HasValue)
            query = query.Where(x => x.ProgramCourse.AcademicProgramId == academicProgramId.Value);

        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        var result = await query
            .OrderBy(x => x.ProgramCourse.LocalCode)
            .Select(x => new
            {
                x.Id,
                x.AcademicTermId,
                TermCode = x.AcademicTerm.Code,
                TermTitle = x.AcademicTerm.Title,
                x.ProgramCourseId,
                x.ProgramCourse.AcademicProgramId,
                ProgramName = x.ProgramCourse.AcademicProgram.Name,
                x.ProgramCourse.LocalCode,
                CourseTitle = x.ProgramCourse.CatalogCourse.Title,
                x.ProgramCourse.Credits,
                x.ProgramCourse.Type,
                x.ProgramCourse.IsMandatory,
                x.IsActive,
                GroupsCount = x.Groups.Count,
                x.CreatedAt
            })
            .ToListAsync();

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var offering = await _db.TermCourseOfferings
            .AsNoTracking()
            .Include(x => x.AcademicTerm)
            .Include(x => x.ProgramCourse)
                .ThenInclude(x => x.CatalogCourse)
            .Include(x => x.ProgramCourse)
                .ThenInclude(x => x.AcademicProgram)
            .Include(x => x.Groups)
                .ThenInclude(x => x.Instructor)
            .Include(x => x.Groups)
                .ThenInclude(x => x.Meetings)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (offering is null)
            return NotFound(new { Message = "ارائه درس پیدا نشد." });

        return Ok(offering);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTermCourseOfferingRequest request)
    {
        var term = await _db.AcademicTerms
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.AcademicTermId);

        if (term is null)
            return BadRequest(new { Message = "نیمسال انتخاب‌شده وجود ندارد." });

        var programCourse = await _db.ProgramCourses
            .AsNoTracking()
            .Include(x => x.AcademicProgram)
            .FirstOrDefaultAsync(x => x.Id == request.ProgramCourseId);

        if (programCourse is null || !programCourse.IsActive)
            return BadRequest(new { Message = "درس برنامه آموزشی وجود ندارد یا غیرفعال است." });

        if (!term.UniversityId.HasValue)
            return BadRequest(new { Message = "ابتدا این نیمسال را به یک دانشگاه متصل کنید." });

        if (term.UniversityId.Value != programCourse.AcademicProgram.UniversityId)
            return BadRequest(new { Message = "نیمسال و برنامه آموزشی متعلق به یک دانشگاه نیستند." });

        if (await _db.TermCourseOfferings.AnyAsync(x =>
            x.AcademicTermId == request.AcademicTermId &&
            x.ProgramCourseId == request.ProgramCourseId))
        {
            return Conflict(new { Message = "این درس قبلاً برای این نیمسال ارائه شده است." });
        }

        var offering = new TermCourseOffering
        {
            AcademicTermId = request.AcademicTermId,
            ProgramCourseId = request.ProgramCourseId
        };

        _db.TermCourseOfferings.Add(offering);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = offering.Id }, offering);
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromQuery] bool isActive)
    {
        var offering = await _db.TermCourseOfferings.FindAsync(id);

        if (offering is null)
            return NotFound(new { Message = "ارائه درس پیدا نشد." });

        offering.IsActive = isActive;
        await _db.SaveChangesAsync();

        return Ok(new { offering.Id, offering.IsActive });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var offering = await _db.TermCourseOfferings
            .Include(x => x.Groups)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (offering is null)
            return NotFound(new { Message = "ارائه درس پیدا نشد." });

        if (offering.Groups.Count > 0)
            return Conflict(new { Message = "این ارائه دارای گروه درسی است؛ ابتدا گروه‌ها را تعیین تکلیف کنید." });

        _db.TermCourseOfferings.Remove(offering);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
