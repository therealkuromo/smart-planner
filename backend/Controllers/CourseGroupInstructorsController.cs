
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/course-groups/{groupId:guid}/instructor")]
public class CourseGroupInstructorsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CourseGroupInstructorsController(AppDbContext db)
    {
        _db = db;
    }

    // PUT: api/course-groups/{groupId}/instructor/{instructorId}
    [HttpPut("{instructorId:guid}")]
    public async Task<IActionResult> Assign(
        Guid groupId,
        Guid instructorId)
    {
        var group = await _db.CourseGroups
            .FirstOrDefaultAsync(x => x.Id == groupId);

        if (group == null)
            return NotFound(new { Message = "گروه درسی پیدا نشد." });

        var instructorExists = await _db.Instructors
            .AnyAsync(x => x.Id == instructorId);

        if (!instructorExists)
            return NotFound(new { Message = "استاد پیدا نشد." });

        group.InstructorId = instructorId;
        group.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new
        {
            Message = "استاد با موفقیت به گروه درسی اختصاص یافت.",
            group.Id,
            group.GroupNumber,
            group.InstructorId
        });
    }

    // DELETE: api/course-groups/{groupId}/instructor
    [HttpDelete]
    public async Task<IActionResult> Remove(Guid groupId)
    {
        var group = await _db.CourseGroups
            .FirstOrDefaultAsync(x => x.Id == groupId);

        if (group == null)
            return NotFound(new { Message = "گروه درسی پیدا نشد." });

        group.InstructorId = null;
        group.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new
        {
            Message = "استاد از گروه درسی حذف شد."
        });
    }
}
