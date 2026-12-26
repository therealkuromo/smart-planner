
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Seeding;

public static class DemoDataSeeder
{
    private static readonly Guid UniversityId =
        Guid.Parse("bd158b9c-7ad1-4ee8-972b-8881a7dc42c1");

    private static readonly Guid ProgramId =
        Guid.Parse("0987b44e-1fd8-4c02-8552-bd1897fc5e95");

    private static readonly Guid TermId =
        Guid.Parse("4a83a0e4-84e8-42fb-9363-e2573f74d852");

    private sealed record InstructorSeed(
        string Code,
        string FirstName,
        string LastName);

    private sealed record MeetingSeed(
        WeekDay Day,
        TimeOnly Start,
        TimeOnly End);

    private sealed record CourseSeed(
        string Code,
        string InstructorCode,
        MeetingSeed[] Meetings);

    private sealed record RelationSeed(
        string CourseCode,
        string RelatedCode,
        CourseRelationType Type);

    // Only these 15 courses are offered in the demonstration term.
    private static readonly string[] ActiveCourseCodes =
    {
        "127003", "127005", "127009", "127012", "127015",
        "442012", "462004",
        "CE101", "CE102", "CE103", "CE104",
        "CE105", "CE106", "CE107", "CE108"
    };

    // Duplicate program-course records are deactivated, never deleted.
    private static readonly string[] DuplicateCourseCodes =
    {
        "SCI-102", "SCI-106", "127013", "CSE-106", "GEN-102",
        "GEN-109", "CSE-111", "CSE-125", "CSE-107"
    };

    private static readonly InstructorSeed[] InstructorSeeds =
    {
        new("DEMO-001", "محمد", "رضایی"),
        new("DEMO-002", "علی", "محمدی"),
        new("DEMO-003", "حسین", "موسوی"),
        new("DEMO-004", "مهدی", "کریمی"),
        new("DEMO-005", "رضا", "احمدی"),
        new("DEMO-006", "امیر", "حیدری"),
        new("DEMO-007", "سعید", "جعفری"),
        new("DEMO-008", "نگار", "صادقی")
    };

    private static readonly CourseSeed[] CourseSeeds =
    {
        new("127003", "DEMO-001", new[]
        {
            new MeetingSeed(WeekDay.Saturday, new(8, 0), new(10, 0)),
            new MeetingSeed(WeekDay.Monday, new(8, 0), new(9, 0))
        }),

        new("127005", "DEMO-002", new[]
        {
            new MeetingSeed(WeekDay.Sunday, new(8, 0), new(10, 0)),
            new MeetingSeed(WeekDay.Tuesday, new(8, 0), new(9, 0))
        }),

        new("127009", "DEMO-003", new[]
        {
            new MeetingSeed(WeekDay.Thursday, new(8, 0), new(10, 0))
        }),

        new("127012", "DEMO-004", new[]
        {
            new MeetingSeed(WeekDay.Monday, new(10, 0), new(12, 0)),
            new MeetingSeed(WeekDay.Wednesday, new(8, 0), new(9, 0))
        }),

        new("127015", "DEMO-005", new[]
        {
            new MeetingSeed(WeekDay.Tuesday, new(10, 0), new(12, 0)),
            new MeetingSeed(WeekDay.Thursday, new(10, 0), new(11, 0))
        }),

        new("442012", "DEMO-006", new[]
        {
            new MeetingSeed(WeekDay.Wednesday, new(10, 0), new(12, 0))
        }),

        new("462004", "DEMO-007", new[]
        {
            new MeetingSeed(WeekDay.Saturday, new(10, 0), new(12, 0))
        }),

        new("CE101", "DEMO-001", new[]
        {
            new MeetingSeed(WeekDay.Saturday, new(13, 0), new(15, 0)),
            new MeetingSeed(WeekDay.Monday, new(13, 0), new(14, 0))
        }),

        new("CE102", "DEMO-002", new[]
        {
            new MeetingSeed(WeekDay.Sunday, new(13, 0), new(15, 0))
        }),

        new("CE103", "DEMO-003", new[]
        {
            new MeetingSeed(WeekDay.Tuesday, new(13, 0), new(15, 0)),
            new MeetingSeed(WeekDay.Thursday, new(13, 0), new(14, 0))
        }),

        new("CE104", "DEMO-004", new[]
        {
            new MeetingSeed(WeekDay.Wednesday, new(13, 0), new(15, 0)),
            new MeetingSeed(WeekDay.Saturday, new(15, 0), new(16, 0))
        }),

        new("CE105", "DEMO-005", new[]
        {
            new MeetingSeed(WeekDay.Monday, new(15, 0), new(17, 0)),
            new MeetingSeed(WeekDay.Wednesday, new(15, 0), new(16, 0))
        }),

        new("CE106", "DEMO-006", new[]
        {
            new MeetingSeed(WeekDay.Tuesday, new(15, 0), new(17, 0))
        }),

        new("CE107", "DEMO-007", new[]
        {
            new MeetingSeed(WeekDay.Thursday, new(15, 0), new(17, 0)),
            new MeetingSeed(WeekDay.Sunday, new(15, 0), new(16, 0))
        }),

        new("CE108", "DEMO-008", new[]
        {
            new MeetingSeed(WeekDay.Friday, new(10, 0), new(12, 0))
        })
    };

    // Additional groups provide alternatives for selected courses.
    private static readonly Dictionary<string, CourseSeed> SecondGroups =
        new()
        {
            ["CE101"] = new("CE101", "DEMO-008", new[]
            {
                new MeetingSeed(WeekDay.Sunday, new(10, 0), new(12, 0)),
                new MeetingSeed(WeekDay.Tuesday, new(10, 0), new(11, 0))
            }),

            ["CE103"] = new("CE103", "DEMO-006", new[]
            {
                new MeetingSeed(WeekDay.Monday, new(8, 0), new(10, 0)),
                new MeetingSeed(WeekDay.Wednesday, new(8, 0), new(9, 0))
            }),

            ["CE104"] = new("CE104", "DEMO-007", new[]
            {
                new MeetingSeed(WeekDay.Tuesday, new(8, 0), new(10, 0)),
                new MeetingSeed(WeekDay.Thursday, new(8, 0), new(9, 0))
            }),

            ["CE105"] = new("CE105", "DEMO-003", new[]
            {
                new MeetingSeed(WeekDay.Sunday, new(10, 0), new(12, 0)),
                new MeetingSeed(WeekDay.Tuesday, new(10, 0), new(11, 0))
            }),

            ["CE107"] = new("CE107", "DEMO-005", new[]
            {
                new MeetingSeed(WeekDay.Monday, new(10, 0), new(12, 0)),
                new MeetingSeed(WeekDay.Wednesday, new(10, 0), new(11, 0))
            })
        };

    private static readonly RelationSeed[] Relations =
    {
        new("CE103", "CE101", CourseRelationType.Prerequisite),
        new("CE105", "CE104", CourseRelationType.Prerequisite),
        new("CE107", "CE103", CourseRelationType.Prerequisite),
        new("CE106", "CE101", CourseRelationType.Corequisite)
    };

    public static async Task SeedAsync(AppDbContext db)
    {
        var universityExists = await db.Universities
            .AnyAsync(x => x.Id == UniversityId);

        var program = await db.AcademicPrograms
            .FirstOrDefaultAsync(x => x.Id == ProgramId);

        var term = await db.AcademicTerms
            .FirstOrDefaultAsync(x => x.Id == TermId);

        if (!universityExists || program is null || term is null)
        {
            throw new InvalidOperationException(
                "دانشگاه، رشته یا نیمسال آزمایشی موردنظر پیدا نشد.");
        }

        if (program.UniversityId != UniversityId ||
            term.UniversityId != UniversityId)
        {
            throw new InvalidOperationException(
                "دانشگاه رشته و نیمسال با دانشگاه آزمایشی یکسان نیست.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var instructorMap = new Dictionary<string, Instructor>();

        foreach (var seed in InstructorSeeds)
        {
            var instructor = await db.Instructors.FirstOrDefaultAsync(x =>
                x.UniversityId == UniversityId &&
                x.PersonnelCode == seed.Code);

            if (instructor is null)
            {
                instructor = new Instructor
                {
                    UniversityId = UniversityId,
                    PersonnelCode = seed.Code,
                    FirstName = seed.FirstName,
                    LastName = $"{seed.LastName} (آزمایشی)"
                };

                db.Instructors.Add(instructor);
            }
            else
            {
                instructor.FirstName = seed.FirstName;
                instructor.LastName = $"{seed.LastName} (آزمایشی)";
            }

            instructorMap[seed.Code] = instructor;
        }

        await db.SaveChangesAsync();

        var programCourses = await db.ProgramCourses
            .Include(x => x.CatalogCourse)
            .Where(x => x.AcademicProgramId == ProgramId)
            .ToListAsync();

        var courseByCode = programCourses.ToDictionary(
            x => x.LocalCode);

        foreach (var code in ActiveCourseCodes)
        {
            if (!courseByCode.ContainsKey(code))
            {
                throw new InvalidOperationException(
                    $"درس فعال {code} در برنامه درسی پیدا نشد.");
            }
        }

        foreach (var code in DuplicateCourseCodes)
        {
            if (courseByCode.TryGetValue(code, out var duplicate))
            {
                duplicate.IsActive = false;
            }
        }

        foreach (var code in ActiveCourseCodes)
        {
            courseByCode[code].IsActive = true;
        }

        var offerings = await db.TermCourseOfferings
            .Include(x => x.ProgramCourse)
            .Where(x =>
                x.AcademicTermId == TermId &&
                x.ProgramCourse.AcademicProgramId == ProgramId)
            .ToListAsync();

        var offeringByCode = offerings.ToDictionary(
            x => x.ProgramCourse.LocalCode);

        foreach (var offering in offerings)
        {
            offering.IsActive = ActiveCourseCodes.Contains(
                offering.ProgramCourse.LocalCode);
        }

        foreach (var code in ActiveCourseCodes)
        {
            if (!offeringByCode.ContainsKey(code))
            {
                throw new InvalidOperationException(
                    $"ارائه درس {code} برای نیمسال ۴۰۵۲ پیدا نشد.");
            }
        }

        foreach (var relation in Relations)
        {
            var courseId = courseByCode[relation.CourseCode].Id;
            var relatedId = courseByCode[relation.RelatedCode].Id;

            var existingRelation =
                await db.ProgramCourseRelations.FirstOrDefaultAsync(x =>
                    x.ProgramCourseId == courseId &&
                    x.RelatedProgramCourseId == relatedId);

            if (existingRelation is null)
            {
                db.ProgramCourseRelations.Add(
                    new ProgramCourseRelation
                    {
                        ProgramCourseId = courseId,
                        RelatedProgramCourseId = relatedId,
                        Type = relation.Type
                    });
            }
            else
            {
                existingRelation.Type = relation.Type;
            }
        }

        await db.SaveChangesAsync();

        var allTermOfferingIds = offerings
            .Select(x => x.Id)
            .ToArray();

        var allTermGroups = await db.CourseGroups
            .Include(x => x.Meetings)
            .Where(x =>
                x.TermCourseOfferingId.HasValue &&
                allTermOfferingIds.Contains(
                    x.TermCourseOfferingId.Value))
            .ToListAsync();

        var codeByOfferingId = offerings.ToDictionary(
            x => x.Id,
            x => x.ProgramCourse.LocalCode);

        var seedByCode = CourseSeeds.ToDictionary(
            x => x.Code);

        foreach (var group in allTermGroups)
        {
            var code = codeByOfferingId[
                group.TermCourseOfferingId!.Value];

            var seed = seedByCode.TryGetValue(code, out var activeSeed)
                ? activeSeed
                : CourseSeeds[0];

            group.InstructorId =
                instructorMap[seed.InstructorCode].Id;
        }

        foreach (var seed in CourseSeeds)
        {
            var offering = offeringByCode[seed.Code];

            var group = allTermGroups.FirstOrDefault(x =>
                x.TermCourseOfferingId == offering.Id &&
                x.GroupNumber == 1);

            if (group is null)
            {
                group = new CourseGroup
                {
                    TermCourseOfferingId = offering.Id,
                    GroupNumber = 1,
                    Capacity = 35,
                    InstructorId =
                        instructorMap[seed.InstructorCode].Id
                };

                db.CourseGroups.Add(group);
                allTermGroups.Add(group);
            }
            else
            {
                group.Capacity = 35;
                group.InstructorId =
                    instructorMap[seed.InstructorCode].Id;
                group.UpdatedAt = DateTime.UtcNow;
            }

            ReplaceMeetings(db, group, seed.Meetings);
        }

        foreach (var (code, seed) in SecondGroups)
        {
            var offering = offeringByCode[code];

            var group = allTermGroups.FirstOrDefault(x =>
                x.TermCourseOfferingId == offering.Id &&
                x.GroupNumber == 2);

            if (group is null)
            {
                group = new CourseGroup
                {
                    TermCourseOfferingId = offering.Id,
                    GroupNumber = 2,
                    Capacity = 30,
                    InstructorId =
                        instructorMap[seed.InstructorCode].Id
                };

                db.CourseGroups.Add(group);
                allTermGroups.Add(group);
            }
            else
            {
                group.Capacity = 30;
                group.InstructorId =
                    instructorMap[seed.InstructorCode].Id;
                group.UpdatedAt = DateTime.UtcNow;
            }

            ReplaceMeetings(db, group, seed.Meetings);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        Console.WriteLine("======================================");
        Console.WriteLine("SMART PLANNER DEMO DATA UPDATED");
        Console.WriteLine($"Active term courses: {ActiveCourseCodes.Length}");
        Console.WriteLine($"Demo instructors: {InstructorSeeds.Length}");
        Console.WriteLine($"Additional groups: {SecondGroups.Count}");
        Console.WriteLine($"Program relations: {Relations.Length}");
        Console.WriteLine("Term: 4052");
        Console.WriteLine("Synthetic records are marked as آزمایشی.");
        Console.WriteLine("======================================");
    }

    private static void ReplaceMeetings(
        AppDbContext db,
        CourseGroup group,
        IEnumerable<MeetingSeed> meetings)
    {
        var desiredMeetings = meetings.ToArray();

        var existingMeetings = group.Meetings
            .OrderBy(x => x.Id)
            .ToList();

        // Update meetings that already exist.
        var sharedCount = Math.Min(
            existingMeetings.Count,
            desiredMeetings.Length);

        for (var i = 0; i < sharedCount; i++)
        {
            existingMeetings[i].DayOfWeek =
                desiredMeetings[i].Day;

            existingMeetings[i].StartTime =
                desiredMeetings[i].Start;

            existingMeetings[i].EndTime =
                desiredMeetings[i].End;
        }

        // Remove only meetings that are no longer needed.
        if (existingMeetings.Count > desiredMeetings.Length)
        {
            var excessMeetings = existingMeetings
                .Skip(desiredMeetings.Length)
                .ToList();

            db.ClassMeetings.RemoveRange(excessMeetings);
        }

        // Add only the missing meetings.
        for (var i = existingMeetings.Count;
             i < desiredMeetings.Length;
             i++)
        {
            var meeting = desiredMeetings[i];

            group.Meetings.Add(new ClassMeeting
            {
                DayOfWeek = meeting.Day,
                StartTime = meeting.Start,
                EndTime = meeting.End
            });
        }
    }
}
