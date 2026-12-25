
namespace SmartPlanner.API.Models;

public class StudentPlanCourse
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentPlanId { get; set; }
    public StudentPlan StudentPlan { get; set; } = null!;

    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public Guid GroupId { get; set; }
    public CourseGroup Group { get; set; } = null!;
}
