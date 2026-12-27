namespace SmartPlanner.API.Models;

public class StudentPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }

    public Guid AcademicTermId { get; set; }
    public AcademicTerm AcademicTerm { get; set; } = null!;

    public Guid? AcademicProgramId { get; set; }
    public AcademicProgram? AcademicProgram { get; set; }

    public string Status { get; set; } = "Draft";

    public int MinCredits { get; set; }
    public int MaxCredits { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ConfirmedAt { get; set; }

    public ICollection<StudentPlanCourse> Courses { get; set; }
        = new List<StudentPlanCourse>();

    public ICollection<StudentPlanPassedCourse> PassedCourses { get; set; }
        = new List<StudentPlanPassedCourse>();
}