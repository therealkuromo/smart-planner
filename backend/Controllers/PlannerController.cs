using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.DTOs;
using SmartPlanner.API.Models;
using SmartPlanner.API.Services;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/planner")]
[AllowAnonymous]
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

        if (request.AcademicTermId == Guid.Empty ||
            request.AcademicProgramId == Guid.Empty)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "نیمسال و رشته تحصیلی باید مشخص شوند."
            });
        }

        if (request.SelectedCourseIds == null ||
            request.SelectedCourseIds.Count == 0)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "حداقل یک درس باید انتخاب شود."
            });
        }

        if (request.SelectedGroups == null ||
            request.SelectedGroups.Count != request.SelectedCourseIds.Count)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "برای تمام دروس انتخاب‌شده باید گروه مشخص شود."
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

        var term = await _db.AcademicTerms
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == request.AcademicTermId);

        if (term == null)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "نیمسال تحصیلی موردنظر پیدا نشد."
            });
        }

        var program = await _db.AcademicPrograms
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == request.AcademicProgramId);

        if (program == null)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "رشته تحصیلی موردنظر پیدا نشد."
            });
        }

        if (term.UniversityId == null ||
            term.UniversityId != program.UniversityId)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "رشته و نیمسال انتخاب‌شده متعلق به یک دانشگاه نیستند."
            });
        }

        var validationRequest = new ValidatePlanRequest
        {
            AcademicTermId = request.AcademicTermId,
            AcademicProgramId = request.AcademicProgramId,
            SelectedCourseIds = request.SelectedCourseIds,
            SelectedGroups = request.SelectedGroups,
            PassedCourseIds = request.PassedCourseIds ?? new List<Guid>(),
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
                    x.AcademicTermId == request.AcademicTermId);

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
                    AcademicTermId = request.AcademicTermId,
                    AcademicProgramId = request.AcademicProgramId,
                    Status = "Draft"
                };

                _db.StudentPlans.Add(plan);
            }
            else
            {
                plan.AcademicProgramId = request.AcademicProgramId;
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
                    ProgramCourseId = selection.CourseId,
                    CourseId = null,
                    GroupId = selection.GroupId
                });
            }

            foreach (var courseId in
                (request.PassedCourseIds ?? new List<Guid>()).Distinct())
            {
                _db.StudentPlanPassedCourses.Add(
                    new StudentPlanPassedCourse
                    {
                        StudentPlanId = plan.Id,
                        ProgramCourseId = courseId,
                        CourseId = null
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

        var plan = await _db.StudentPlans
            .AsNoTracking()
            .Include(x => x.Courses)
                .ThenInclude(x => x.ProgramCourse)
                    .ThenInclude(x => x!.CatalogCourse)
            .Include(x => x.Courses)
                .ThenInclude(x => x.Course)
            .Include(x => x.Courses)
                .ThenInclude(x => x.Group)
                    .ThenInclude(x => x!.Instructor)
            .Include(x => x.PassedCourses)
                .ThenInclude(x => x.ProgramCourse)
            .Include(x => x.PassedCourses)
                .ThenInclude(x => x.Course)
            .Where(x => x.StudentId == studentId)
.OrderByDescending(x => x.UpdatedAt)            .FirstOrDefaultAsync();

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
            AcademicProgramId = plan.AcademicProgramId,
            Status = plan.Status,
            MinCredits = plan.MinCredits,
            MaxCredits = plan.MaxCredits,
            CreatedAt = plan.CreatedAt,
            UpdatedAt = plan.UpdatedAt,
            ConfirmedAt = plan.ConfirmedAt,

            Courses = plan.Courses.Select(x => new
            {
                CourseId = x.ProgramCourseId ?? x.CourseId,
                ProgramCourseId = x.ProgramCourseId,
                CourseCode = x.ProgramCourse?.LocalCode ?? x.Course?.Code,
                CourseName = x.ProgramCourse?.CatalogCourse?.Title ?? x.Course?.Name,
                Credits = x.ProgramCourse?.Credits ?? x.Course?.Credits ?? 0,
                GroupId = x.GroupId,
                GroupNumber = x.Group?.GroupNumber,
                InstructorName = x.Group?.Instructor == null
                    ? null
                    : $"{x.Group.Instructor.FirstName} {x.Group.Instructor.LastName}"
            }).ToList(),

            PassedCourseIds = plan.PassedCourses
                .Select(x => x.ProgramCourseId ?? x.CourseId)
                .ToList()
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

        var plan = await _db.StudentPlans
            .Include(x => x.Courses)
            .Include(x => x.PassedCourses)
            .Where(x =>
                x.StudentId == studentId &&
                x.Status == "Draft")
.OrderByDescending(x => x.UpdatedAt)            .FirstOrDefaultAsync();

        if (plan == null)
        {
            return NotFound(new
            {
                Message = "ابتدا باید برنامه خود را ذخیره کنید."
            });
        }

        if (!plan.AcademicProgramId.HasValue)
        {
            return BadRequest(new
            {
                Message = "رشته تحصیلی این برنامه مشخص نشده است."
            });
        }

        var validationRequest = new ValidatePlanRequest
        {
            AcademicTermId = plan.AcademicTermId,
            AcademicProgramId = plan.AcademicProgramId.Value,

            SelectedCourseIds = plan.Courses
                .Where(x => x.ProgramCourseId.HasValue)
                .Select(x => x.ProgramCourseId!.Value)
                .ToList(),

            SelectedGroups = plan.Courses
                .Where(x => x.ProgramCourseId.HasValue)
                .Select(x => new CourseGroupSelectionRequest
                {
                    CourseId = x.ProgramCourseId!.Value,
                    GroupId = x.GroupId
                })
                .ToList(),

            PassedCourseIds = plan.PassedCourses
                .Where(x => x.ProgramCourseId.HasValue)
                .Select(x => x.ProgramCourseId!.Value)
                .ToList(),

            MinCredits = plan.MinCredits,
            MaxCredits = plan.MaxCredits
        };

        if (validationRequest.SelectedCourseIds.Count != plan.Courses.Count)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "این برنامه شامل دروس قدیمی است و باید دوباره ذخیره شود."
            });
        }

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
