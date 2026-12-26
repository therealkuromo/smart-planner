
using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Models;

public class AcademicTerm
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Nullable during transition; new terms must be created under a university.
    public Guid? UniversityId { get; set; }
    public University? University { get; set; }

    [Required]
    [MaxLength(4)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public AcademicTermStatus Status { get; set; } = AcademicTermStatus.Draft;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}
