using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.DTOs;

public class CreateCatalogCourseRequest
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [StringLength(200)]
    public string? EnglishTitle { get; set; }

    public string? Description { get; set; }

    [StringLength(40)]
    public string? GlobalCode { get; set; }
}
