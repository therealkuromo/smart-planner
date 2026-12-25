
using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.DTOs;

public class UpdateCourseRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 10)]
    public int Credits { get; set; }

    [EnumDataType(typeof(CourseType))]
    public CourseType Type { get; set; }

    public bool IsActive { get; set; }
}
