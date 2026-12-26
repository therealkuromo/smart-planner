using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.DTOs;

public class CreateProgramCourseRelationRequest
{
    [Required]
    public Guid RelatedProgramCourseId { get; set; }

    public CourseRelationType Type { get; set; }
}
