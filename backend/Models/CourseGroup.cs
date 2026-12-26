
using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.Models;

public class CourseGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // New groups reference a term offering; CourseId remains temporarily for legacy API compatibility.
    public Guid? TermCourseOfferingId { get; set; }
    public TermCourseOffering? TermCourseOffering { get; set; }

    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;

    [Required]
    [Range(1, 999)]
    public int GroupNumber { get; set; }

    [Range(0, 500)]
    public int Capacity { get; set; }

    public Guid? InstructorId { get; set; }
    public Instructor? Instructor { get; set; }

    public ICollection<ClassMeeting> Meetings { get; set; }
        = new List<ClassMeeting>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
