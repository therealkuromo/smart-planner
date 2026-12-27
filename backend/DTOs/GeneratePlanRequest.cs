using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.DTOs;

public class GeneratePlanRequest
{
    [Required]
    public Guid AcademicTermId { get; set; }

    [Required]
    public Guid AcademicProgramId { get; set; }

    [Required]
    public List<Guid> SelectedCourseIds { get; set; } = new();

    public List<Guid> PassedCourseIds { get; set; } = new();

    [Range(1, 30)]
    public int MinCredits { get; set; } = 12;

    [Range(1, 30)]
    public int MaxCredits { get; set; } = 20;

    public List<GroupPreferenceRequest> PreferredGroups { get; set; } = new();

    public List<WeekDay> PreferredDays { get; set; } = new();

    public List<TimePreferenceRequest> PreferredTimeSlots { get; set; } = new();
}

public class GroupPreferenceRequest
{
    public Guid GroupId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }
}

public class TimePreferenceRequest
{
    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }
}