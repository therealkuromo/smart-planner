using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.Models;

public class AcademicProgram
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UniversityId { get; set; }
    public University University { get; set; } = null!;

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? DegreeLevel { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ProgramCourse> ProgramCourses { get; set; } = new List<ProgramCourse>();
}
