using System.ComponentModel.DataAnnotations;

namespace SmartPlanner.API.DTOs;

public class UpdateAcademicTermRequest
{
    [Required]
[RegularExpression(@"^[0-9]{4}$", ErrorMessage = "کد نیمسال باید دقیقاً چهار رقم انگلیسی باشد.")]    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }
}