using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.DTOs;

public class CreateProgramCourseRequest
{
    [Required]
    public Guid AcademicProgramId { get; set; }

    [Required]
    public Guid CatalogCourseId { get; set; }

    [Required, StringLength(40, MinimumLength = 1)]
    public string LocalCode { get; set; } = string.Empty;

    [Range(0, 10)]
    public int Credits { get; set; }

    public CourseType Type { get; set; }

    public bool IsMandatory { get; set; } = true;

    [Range(1, 20)]
    public int? RecommendedSemester { get; set; }
}
