
using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Models;

public class CourseRelation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CourseId { get; set; }

    public Course Course { get; set; } = null!;

    public Guid RelatedCourseId { get; set; }

    public Course RelatedCourse { get; set; } = null!;

    public CourseRelationType Type { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
