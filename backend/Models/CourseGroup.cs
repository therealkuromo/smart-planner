using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.Models;

public class CourseGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // ارتباط جدید با ارائه درس در یک نیمسال
    public Guid? TermCourseOfferingId { get; set; }
    public TermCourseOffering? TermCourseOffering { get; set; }

    // ارتباط قدیمی؛ برای حفظ سازگاری با گروه‌های قبلی
    public Guid? CourseId { get; set; }
    public Course? Course { get; set; }

    [Required]
    [Range(1, 999)]
    public int GroupNumber { get; set; }

    [Range(0, 500)]
    public int Capacity { get; set; }

    public Guid? InstructorId { get; set; }
    public Instructor? Instructor { get; set; }

    public ICollection<ClassMeeting> Meetings { get; set; }
        = new List<ClassMeeting>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}