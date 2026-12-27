using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.DTOs;

public class CreateInstructorRequest
{
    [Required]
    public Guid UniversityId { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string LastName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? PersonnelCode { get; set; }

    [Phone]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }
}