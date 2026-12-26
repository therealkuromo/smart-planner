using System.ComponentModel.DataAnnotations;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Models;

// A catalog course as adopted by one university academic program.
public class ProgramCourse
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AcademicProgramId { get; set; }
    public AcademicProgram AcademicProgram { get; set; } = null!;

    public Guid CatalogCourseId { get; set; }
    public CatalogCourse CatalogCourse { get; set; } = null!;

    [Required, MaxLength(40)]
    public string LocalCode { get; set; } = string.Empty;

    [Range(0, 10)]
    public int Credits { get; set; }

    public CourseType Type { get; set; }

    public bool IsMandatory { get; set; } = true;

    public int? RecommendedSemester { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ProgramCourseRelation> Relations { get; set; } = new List<ProgramCourseRelation>();
    public ICollection<TermCourseOffering> Offerings { get; set; } = new List<TermCourseOffering>();
}
