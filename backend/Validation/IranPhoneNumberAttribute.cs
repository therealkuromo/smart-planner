using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace SmartPlanner.API.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class IranPhoneNumberAttribute : ValidationAttribute
{
    private static readonly Regex PhonePattern = new(
        @"^(?:(?:\+98|0098|0)?9\d{9}|0[1-8]\d{8,9}|(?:\+98|0098)[1-8]\d{8,9})$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public IranPhoneNumberAttribute()
        : base("شماره تماس معتبر نیست. شماره موبایل یا تلفن ثابت ایران را وارد کنید.")
    {
    }

    public override bool IsValid(object? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value.ToString()))
            return true;

        var phone = value.ToString()!.Trim()
            .Replace(" ", "")
            .Replace("-", "")
            .Replace("(", "")
            .Replace(")", "");

        phone = phone
            .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2')
            .Replace('۳', '3').Replace('۴', '4').Replace('۵', '5')
            .Replace('۶', '6').Replace('۷', '7').Replace('۸', '8')
            .Replace('۹', '9')
            .Replace('٠', '0').Replace('١', '1').Replace('٢', '2')
            .Replace('٣', '3').Replace('٤', '4').Replace('٥', '5')
            .Replace('٦', '6').Replace('٧', '7').Replace('٨', '8')
            .Replace('٩', '9');

        return PhonePattern.IsMatch(phone);
    }
}