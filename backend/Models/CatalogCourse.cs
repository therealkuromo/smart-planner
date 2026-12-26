using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.Models;

// Global identity for a course. University/program-specific academic
// properties belong to ProgramCourse, not this entity.
public class CatalogCourse
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? EnglishTitle { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CourseCode> Codes { get; set; } = new List<CourseCode>();
    public ICollection<ProgramCourse> ProgramCourses { get; set; } = new List<ProgramCourse>();
}
