
using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.DTOs;

public class CreateClassMeetingRequest
{
    [Required]
    public Guid CourseGroupId { get; set; }

    [EnumDataType(typeof(WeekDay))]
    public WeekDay DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }
}
