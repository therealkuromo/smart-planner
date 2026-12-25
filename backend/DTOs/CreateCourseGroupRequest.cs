using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.DTOs;

public class CreateCourseGroupRequest
{
    [Required]
    public Guid CourseId { get; set; }

    [Range(1, 999)]
    public int GroupNumber { get; set; }

    [Range(0, 500)]
    public int Capacity { get; set; }
}