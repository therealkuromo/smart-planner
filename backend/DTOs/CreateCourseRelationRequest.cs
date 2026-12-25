
using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.DTOs;

public class CreateCourseRelationRequest
{
    [Required]
    public Guid CourseId { get; set; }

    [Required]
    public Guid RelatedCourseId { get; set; }

    [EnumDataType(typeof(CourseRelationType))]
    public CourseRelationType Type { get; set; }
}
