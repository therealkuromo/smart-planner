using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.Models;

public class University
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Code { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<AcademicProgram> AcademicPrograms { get; set; } = new List<AcademicProgram>();
    public ICollection<AcademicTerm> AcademicTerms { get; set; } = new List<AcademicTerm>();
    public ICollection<Instructor> Instructors { get; set; } = new List<Instructor>();
}
