using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Models;

// Prerequisite/corequisite rules are program-specific.
public class ProgramCourseRelation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProgramCourseId { get; set; }
    public ProgramCourse ProgramCourse { get; set; } = null!;

    public Guid RelatedProgramCourseId { get; set; }
    public ProgramCourse RelatedProgramCourse { get; set; } = null!;

    public CourseRelationType Type { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
