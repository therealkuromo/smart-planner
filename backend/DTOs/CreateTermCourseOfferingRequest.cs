using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.DTOs;

public class CreateTermCourseOfferingRequest
{
    [Required]
    public Guid AcademicTermId { get; set; }

    [Required]
    public Guid ProgramCourseId { get; set; }
}
