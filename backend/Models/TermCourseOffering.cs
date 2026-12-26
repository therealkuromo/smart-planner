namespace SmartPlanner.API.Models;

// A program course selected by the university for a specific academic term.
public class TermCourseOffering
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AcademicTermId { get; set; }
    public AcademicTerm AcademicTerm { get; set; } = null!;

    public Guid ProgramCourseId { get; set; }
    public ProgramCourse ProgramCourse { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CourseGroup> Groups { get; set; } = new List<CourseGroup>();
}
