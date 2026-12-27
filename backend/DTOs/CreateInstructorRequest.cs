using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Validation;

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

    [IranPhoneNumber]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }
}