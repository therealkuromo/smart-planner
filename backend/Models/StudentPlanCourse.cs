namespace SmartPlanner.API.Models;

public class StudentPlanCourse
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentPlanId { get; set; }
    public StudentPlan StudentPlan { get; set; } = null!;

    // ارتباط قدیمی
    public Guid? CourseId { get; set; }
    public Course? Course { get; set; }

    // ارتباط جدید
    public Guid? ProgramCourseId { get; set; }
    public ProgramCourse? ProgramCourse { get; set; }

    public Guid GroupId { get; set; }
    public CourseGroup Group { get; set; } = null!;
}