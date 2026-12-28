using Microsoft.AspNetCore.Authorization;

using SmartPlanner.API.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/academic-terms")]
public class AcademicTermsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AcademicTermsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var terms = await _db.AcademicTerms
            .OrderByDescending(x => x.StartDate)
            .ToListAsync();

        return Ok(terms);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var term = await _db.AcademicTerms.FindAsync(id);

        if (term is null)
            return NotFound(new { Message = "نیمسال موردنظر پیدا نشد." });

        return Ok(term);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateAcademicTermRequest request)
    {
        if (request.StartDate >= request.EndDate)
            return BadRequest(new { Message = "تاریخ پایان باید بعد از تاریخ شروع باشد." });

        var code = request.Code.Trim();

        var exists = await _db.AcademicTerms
            .AnyAsync(x => x.Code == code);

        if (exists)
            return Conflict(new { Message = "این کد نیمسال قبلاً ثبت شده است." });

        var term = new AcademicTerm
        {
            Code = code,
            Title = request.Title.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = AcademicTermStatus.Draft
        };

        _db.AcademicTerms.Add(term);
        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = term.Id },
            term
        );
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateAcademicTermRequest request)
    {
        var term = await _db.AcademicTerms.FindAsync(id);

        if (term is null)
            return NotFound(new { Message = "نیمسال موردنظر پیدا نشد." });

        if (request.StartDate >= request.EndDate)
            return BadRequest(new { Message = "تاریخ پایان باید بعد از تاریخ شروع باشد." });

        var code = request.Code.Trim();

        var duplicateCode = await _db.AcademicTerms
            .AnyAsync(x => x.Code == code && x.Id != id);

        if (duplicateCode)
            return Conflict(new { Message = "این کد نیمسال قبلاً ثبت شده است." });

        term.Code = code;
        term.Title = request.Title.Trim();
        term.StartDate = request.StartDate;
        term.EndDate = request.EndDate;
        term.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(term);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var term = await _db.AcademicTerms.FindAsync(id);

        if (term is null)
            return NotFound(new { Message = "نیمسال موردنظر پیدا نشد." });

        if (term.Status == AcademicTermStatus.Active)
            return BadRequest(new { Message = "نیمسال فعال قابل حذف نیست." });

        var hasOfferings = await _db.TermCourseOfferings
            .AnyAsync(x => x.AcademicTermId == id);

        if (hasOfferings)
            return Conflict(new
            {
                Message = "این نیمسال دارای ارائه‌های درسی است؛ ابتدا ارائه‌ها و گروه‌های وابسته را تعیین تکلیف کنید."
            });

        _db.AcademicTerms.Remove(term);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpPut("{id:guid}/university/{universityId:guid}")]
public async Task<IActionResult> AssignUniversity(
    Guid id,
    Guid universityId)
{
    var term = await _db.AcademicTerms.FindAsync(id);

    if (term is null)
        return NotFound(new
        {
            Message = "نیمسال موردنظر پیدا نشد."
        });

    var universityExists = await _db.Universities
        .AnyAsync(x => x.Id == universityId);

    if (!universityExists)
        return NotFound(new
        {
            Message = "دانشگاه موردنظر پیدا نشد."
        });

    if (term.UniversityId.HasValue &&
        term.UniversityId != universityId)
    {
        return Conflict(new
        {
            Message = "این نیمسال قبلاً به دانشگاه دیگری متصل شده است."
        });
    }

    term.UniversityId = universityId;
    term.UpdatedAt = DateTime.UtcNow;

    await _db.SaveChangesAsync();

    return Ok(term);
}
[HttpPost("{id:guid}/activate")]

public async Task<IActionResult> Activate(Guid id)
{
    var term = await _db.AcademicTerms.FindAsync(id);

    if (term is null)
        return NotFound(new { Message = "نیمسال موردنظر پیدا نشد." });
        if (term.StartDate >= term.EndDate)
    return BadRequest(new
    {
        Message = "تاریخ شروع نیمسال باید قبل از تاریخ پایان باشد."
    });

    if (term.Status == AcademicTermStatus.Active)
        return Ok(term);

    var activeTerms = await _db.AcademicTerms
    .Where(x =>
        x.Status == AcademicTermStatus.Active &&
        x.UniversityId == term.UniversityId)
    .ToListAsync();

    foreach (var activeTerm in activeTerms)
    {
        activeTerm.Status = AcademicTermStatus.Archived;
        activeTerm.UpdatedAt = DateTime.UtcNow;
    }

    term.Status = AcademicTermStatus.Active;
    term.UpdatedAt = DateTime.UtcNow;

    await _db.SaveChangesAsync();

    return Ok(term);
}
    [AllowAnonymous]
[HttpGet("active")]
public async Task<IActionResult> GetActive()
{
    var term = await _db.AcademicTerms
        .FirstOrDefaultAsync(x => x.Status == AcademicTermStatus.Active);

    if (term is null)
        return NotFound(new { Message = "در حال حاضر هیچ نیمسال فعالی وجود ندارد." });

    return Ok(term);
}
}
