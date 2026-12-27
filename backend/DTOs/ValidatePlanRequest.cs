
using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.DTOs;

public class ValidatePlanRequest
{
    [Required]
    public Guid AcademicTermId { get; set; }

    [Required]
    public Guid AcademicProgramId { get; set; }

    [Required]
    public List<Guid> SelectedCourseIds { get; set; } = new();

    [Required]
    public List<CourseGroupSelectionRequest> SelectedGroups { get; set; } = new();

    public List<Guid> PassedCourseIds { get; set; } = new();

    [Range(1, 30)]
    public int MinCredits { get; set; } = 12;

    [Range(1, 30)]
    public int MaxCredits { get; set; } = 20;
}

public class CourseGroupSelectionRequest
{
    public Guid CourseId { get; set; }

    public Guid GroupId { get; set; }
}
