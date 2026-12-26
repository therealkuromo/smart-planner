using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.DTOs;

public class UpdateUniversityRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(30, MinimumLength = 2)]
    public string Code { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
