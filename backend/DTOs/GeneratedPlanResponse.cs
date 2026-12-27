using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.DTOs;

public class GeneratedPlanResponse
{
    public int Rank { get; set; }

    public int TotalCredits { get; set; }

    public double Score { get; set; }

    public List<GeneratedCourseResponse> Courses { get; set; } = new();

    public List<GeneratedMeetingResponse> Meetings { get; set; } = new();
}

public class GeneratedCourseResponse
{
    public Guid ProgramCourseId { get; set; }

    public Guid CourseId
    {
        get => ProgramCourseId;
        set => ProgramCourseId = value;
    }

    public Guid GroupId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int Credits { get; set; }

    public int GroupNumber { get; set; }

    public string? InstructorName { get; set; }
}

public class GeneratedMeetingResponse
{
    public Guid MeetingId { get; set; }

    public Guid GroupId { get; set; }

    public string CourseName { get; set; } = string.Empty;

    public WeekDay DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }
}