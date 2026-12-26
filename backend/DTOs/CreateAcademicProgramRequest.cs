using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.DTOs;

public class CreateAcademicProgramRequest
{
    [Required]
    public Guid UniversityId { get; set; }

    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(30, MinimumLength = 1)]
    public string Code { get; set; } = string.Empty;

    [StringLength(50)]
    public string? DegreeLevel { get; set; }
}
