
using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.Models;

public class Instructor
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Nullable only for legacy rows; new instructors belong to a university.
    public Guid? UniversityId { get; set; }
    public University? University { get; set; }

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? PersonnelCode { get; set; }

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}
