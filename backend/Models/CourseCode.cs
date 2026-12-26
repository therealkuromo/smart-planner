using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.Models;

public class CourseCode
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CatalogCourseId { get; set; }
    public CatalogCourse CatalogCourse { get; set; } = null!;

    [Required, MaxLength(40)]
    public string Code { get; set; } = string.Empty;

    // Examples: Global, University, LegacyImport, ExternalSystem.
    [Required, MaxLength(50)]
    public string Source { get; set; } = "Global";
}
