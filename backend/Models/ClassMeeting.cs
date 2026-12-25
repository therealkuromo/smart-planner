
using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Models;

public class ClassMeeting
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CourseGroupId { get; set; }
    public CourseGroup CourseGroup { get; set; } = null!;

    public WeekDay DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
