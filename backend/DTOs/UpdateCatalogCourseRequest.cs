using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.DTOs;

public class UpdateCatalogCourseRequest
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [StringLength(200)]
    public string? EnglishTitle { get; set; }

    public string? Description { get; set; }
}
