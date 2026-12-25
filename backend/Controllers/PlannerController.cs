
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;
using SmartPlanner.API.Services;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/planner")]
public class PlannerController : ControllerBase
{
    private readonly PlanGeneratorService _planner;
    private readonly PlanValidationService _validator;
    private readonly AppDbContext _db;

    public PlannerController(
        PlanGeneratorService planner,
        PlanValidationService validator,
        AppDbContext db)
    {
        _planner = planner;
        _validator = validator;
        _db = db;
    }

    // Generate suggested plans
    [HttpPost("generate")]
    public async Task<IActionResult> Generate(
        [FromBody] GeneratePlanRequest request)
    {
        var (plans, error) = await _planner.GenerateAsync(request);

        if (error != null)
        {
            return BadRequest(new
            {
                Success = false,
                Message = error,
                Plans = Array.Empty<GeneratedPlanResponse>()
            });
        }

        return Ok(new
        {
            Success = true,
            Message = "برنامه‌های پیشنهادی با موفقیت تولید شدند.",
            Count = plans.Count,
            Plans = plans
        });
    }

    // Validate a plan
    [HttpPost("validate")]
    public async Task<IActionResult> Validate(
        [FromBody] ValidatePlanRequest request)
    {
        var (isValid, error, totalCredits) =
            await _validator.ValidateAsync(request);

        if (!isValid)
        {
            return BadRequest(new
            {
                Success = false,
                IsValid = false,
                Message = error,
                TotalCredits = totalCredits
            });
        }

        return Ok(new
        {
            Success = true,
            IsValid = true,
            Message = "برنامه انتخاب واحد معتبر است.",
            TotalCredits = totalCredits
        });
    }

    // Save draft
    [HttpPost("draft")]
    public async Task<IActionResult> SaveDraft(
        [FromBody] SaveStudentPlanRequest request)
    {
        if (request.StudentId == Guid.Empty)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "شناسه دانشجو معتبر نیست."
            });
        }

        if (request.SelectedCourseIds.Count == 0)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "حداقل یک درس باید انتخاب شود."
            });
        }

        if (request.MaxCredits < request.MinCredits)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "حداکثر واحد نمی‌تواند کمتر از حداقل واحد باشد."
            });
        }

        var activeTerm = await _db.AcademicTerms
            .FirstOrDefaultAsync(x =>
                x.Status == AcademicTermStatus.Active);

        if (activeTerm == null)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "نیمسال فعالی وجود ندارد."
            });
        }

        var validationRequest = new ValidatePlanRequest
        {
            SelectedCourseIds = request.SelectedCourseIds,
            SelectedGroups = request.SelectedGroups,
            PassedCourseIds = request.PassedCourseIds,
            MinCredits = request.MinCredits,
            MaxCredits = request.MaxCredits
        };

        var (isValid, error, totalCredits) =
            await _validator.ValidateAsync(validationRequest);

        if (!isValid)
        {
            return BadRequest(new
            {
                Success = false,
                Message = error,
                TotalCredits = totalCredits
            });
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        try
        {
            var plan = await _db.StudentPlans
                .FirstOrDefaultAsync(x =>
                    x.StudentId == request.StudentId &&
                    x.AcademicTermId == activeTerm.Id);

            if (plan?.Status == "Selected")
            {
                return Conflict(new
                {
                    Success = false,
                    Message = "برنامه این نیمسال قبلاً تأیید نهایی شده است."
                });
            }

            if (plan == null)
            {
                plan = new StudentPlan
                {
                    StudentId = request.StudentId,
                    AcademicTermId = activeTerm.Id,
                    Status = "Draft"
                };

                _db.StudentPlans.Add(plan);

                await _db.SaveChangesAsync();
            }

            plan.Status = "Draft";
            plan.MinCredits = request.MinCredits;
            plan.MaxCredits = request.MaxCredits;
            plan.UpdatedAt = DateTime.UtcNow;

            var oldCourses = await _db.StudentPlanCourses
                .Where(x => x.StudentPlanId == plan.Id)
                .ToListAsync();

            var oldPassedCourses = await _db.StudentPlanPassedCourses
                .Where(x => x.StudentPlanId == plan.Id)
                .ToListAsync();

            _db.StudentPlanCourses.RemoveRange(oldCourses);
            _db.StudentPlanPassedCourses.RemoveRange(oldPassedCourses);

            await _db.SaveChangesAsync();

            foreach (var selection in request.SelectedGroups)
            {
                _db.StudentPlanCourses.Add(new StudentPlanCourse
                {
                    StudentPlanId = plan.Id,
                    CourseId = selection.CourseId,
                    GroupId = selection.GroupId
                });
            }

            foreach (var courseId in request.PassedCourseIds.Distinct())
            {
                _db.StudentPlanPassedCourses.Add(
                    new StudentPlanPassedCourse
                    {
                        StudentPlanId = plan.Id,
                        CourseId = courseId
                    });
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                Success = true,
                Message = "پیش‌نویس برنامه با موفقیت ذخیره شد.",
                PlanId = plan.Id,
                Status = plan.Status,
                TotalCredits = totalCredits
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();

            return Conflict(new
            {
                Success = false,
                Message = "اطلاعات برنامه هم‌زمان تغییر کرده‌اند. لطفاً دوباره تلاش کنید."
            });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // Get saved plan
    [HttpGet("saved/{studentId:guid}")]
    public async Task<IActionResult> GetSavedPlan(Guid studentId)
    {
        if (studentId == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "شناسه دانشجو معتبر نیست."
            });
        }

        var activeTerm = await _db.AcademicTerms
            .FirstOrDefaultAsync(x =>
                x.Status == AcademicTermStatus.Active);

        if (activeTerm == null)
        {
            return NotFound(new
            {
                Message = "نیمسال فعالی وجود ندارد."
            });
        }

        var plan = await _db.StudentPlans
            .AsNoTracking()
            .Include(x => x.Courses)
                .ThenInclude(x => x.Course)
            .Include(x => x.Courses)
                .ThenInclude(x => x.Group)
                    .ThenInclude(x => x.Instructor)
            .Include(x => x.PassedCourses)
                .ThenInclude(x => x.Course)
            .FirstOrDefaultAsync(x =>
                x.StudentId == studentId &&
                x.AcademicTermId == activeTerm.Id);

        if (plan == null)
        {
            return NotFound(new
            {
                Message = "برنامه ذخیره‌شده‌ای وجود ندارد."
            });
        }

        return Ok(new
        {
            Success = true,
            PlanId = plan.Id,
            StudentId = plan.StudentId,
            AcademicTermId = plan.AcademicTermId,
            Status = plan.Status,
            MinCredits = plan.MinCredits,
            MaxCredits = plan.MaxCredits,
            CreatedAt = plan.CreatedAt,
            UpdatedAt = plan.UpdatedAt,
            ConfirmedAt = plan.ConfirmedAt,

            Courses = plan.Courses.Select(x => new
            {
                CourseId = x.CourseId,
                CourseCode = x.Course.Code,
                CourseName = x.Course.Name,
                Credits = x.Course.Credits,
                GroupId = x.GroupId,
                GroupNumber = x.Group.GroupNumber,
                InstructorName = x.Group.Instructor == null
                    ? null
                    : $"{x.Group.Instructor.FirstName} {x.Group.Instructor.LastName}"
            }),

            PassedCourseIds = plan.PassedCourses
                .Select(x => x.CourseId)
        });
    }

    // Confirm plan
    [HttpPost("confirm/{studentId:guid}")]
    public async Task<IActionResult> ConfirmPlan(Guid studentId)
    {
        if (studentId == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "شناسه دانشجو معتبر نیست."
            });
        }

        var activeTerm = await _db.AcademicTerms
            .FirstOrDefaultAsync(x =>
                x.Status == AcademicTermStatus.Active);

        if (activeTerm == null)
        {
            return BadRequest(new
            {
                Message = "نیمسال فعالی وجود ندارد."
            });
        }

        var plan = await _db.StudentPlans
            .Include(x => x.Courses)
            .Include(x => x.PassedCourses)
            .FirstOrDefaultAsync(x =>
                x.StudentId == studentId &&
                x.AcademicTermId == activeTerm.Id);

        if (plan == null)
        {
            return NotFound(new
            {
                Message = "ابتدا باید برنامه خود را ذخیره کنید."
            });
        }

        if (plan.Status == "Selected")
        {
            return Conflict(new
            {
                Message = "این برنامه قبلاً تأیید نهایی شده است."
            });
        }

        var validationRequest = new ValidatePlanRequest
        {
            SelectedCourseIds = plan.Courses
                .Select(x => x.CourseId)
                .ToList(),

            SelectedGroups = plan.Courses
                .Select(x => new CourseGroupSelectionRequest
                {
                    CourseId = x.CourseId,
                    GroupId = x.GroupId
                })
                .ToList(),

            PassedCourseIds = plan.PassedCourses
                .Select(x => x.CourseId)
                .ToList(),

            MinCredits = plan.MinCredits,
            MaxCredits = plan.MaxCredits
        };

        var (isValid, error, totalCredits) =
            await _validator.ValidateAsync(validationRequest);

        if (!isValid)
        {
            return BadRequest(new
            {
                Success = false,
                Message = error,
                TotalCredits = totalCredits
            });
        }

        plan.Status = "Selected";
        plan.ConfirmedAt = DateTime.UtcNow;
        plan.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Message = "برنامه انتخاب واحد با موفقیت تأیید نهایی شد.",
            PlanId = plan.Id,
            Status = plan.Status,
            TotalCredits = totalCredits,
            ConfirmedAt = plan.ConfirmedAt
        });
    }
}
