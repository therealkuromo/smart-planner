
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Models;
using SmartPlanner.API.Models.Enums;

namespace SmartPlanner.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<University> Universities => Set<University>();
    public DbSet<AcademicProgram> AcademicPrograms => Set<AcademicProgram>();
    public DbSet<CatalogCourse> CatalogCourses => Set<CatalogCourse>();
    public DbSet<CourseCode> CourseCodes => Set<CourseCode>();
    public DbSet<ProgramCourse> ProgramCourses => Set<ProgramCourse>();
    public DbSet<ProgramCourseRelation> ProgramCourseRelations => Set<ProgramCourseRelation>();
    public DbSet<TermCourseOffering> TermCourseOfferings => Set<TermCourseOffering>();

    public DbSet<AcademicTerm> AcademicTerms => Set<AcademicTerm>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseRelation> CourseRelations => Set<CourseRelation>();
    public DbSet<CourseGroup> CourseGroups => Set<CourseGroup>();
    public DbSet<Instructor> Instructors => Set<Instructor>();
    public DbSet<ClassMeeting> ClassMeetings => Set<ClassMeeting>();

    public DbSet<StudentPlan> StudentPlans => Set<StudentPlan>();
    public DbSet<StudentPlanCourse> StudentPlanCourses => Set<StudentPlanCourse>();
    public DbSet<StudentPlanPassedCourse> StudentPlanPassedCourses => Set<StudentPlanPassedCourse>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<University>(entity =>
{
    entity.Property(x => x.Name)
        .HasMaxLength(150)
        .IsRequired();

    entity.Property(x => x.Code)
        .HasMaxLength(30)
        .IsRequired();

    entity.HasIndex(x => x.Code)
        .IsUnique();
});

        modelBuilder.Entity<AcademicProgram>(entity =>
        {
            entity.HasOne(x => x.University)
                .WithMany(x => x.AcademicPrograms)
                .HasForeignKey(x => x.UniversityId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.UniversityId, x.Code }).IsUnique();
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Code).HasMaxLength(30).IsRequired();
            entity.Property(x => x.DegreeLevel).HasMaxLength(50);
        });

        modelBuilder.Entity<CatalogCourse>(entity =>
        {
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.EnglishTitle).HasMaxLength(200);
        });

        modelBuilder.Entity<CourseCode>(entity =>
        {
            entity.HasOne(x => x.CatalogCourse)
                .WithMany(x => x.Codes)
                .HasForeignKey(x => x.CatalogCourseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.Source, x.Code }).IsUnique();
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Source).HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<ProgramCourse>(entity =>
        {
            entity.HasOne(x => x.AcademicProgram)
                .WithMany(x => x.ProgramCourses)
                .HasForeignKey(x => x.AcademicProgramId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.CatalogCourse)
                .WithMany(x => x.ProgramCourses)
                .HasForeignKey(x => x.CatalogCourseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.AcademicProgramId, x.LocalCode }).IsUnique();
            entity.HasIndex(x => new { x.AcademicProgramId, x.CatalogCourseId }).IsUnique();
            entity.Property(x => x.LocalCode).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<ProgramCourseRelation>(entity =>
        {
            entity.HasOne(x => x.ProgramCourse)
                .WithMany(x => x.Relations)
                .HasForeignKey(x => x.ProgramCourseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.RelatedProgramCourse)
                .WithMany()
                .HasForeignKey(x => x.RelatedProgramCourseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(x => new { x.ProgramCourseId, x.RelatedProgramCourseId }).IsUnique();
        });

        modelBuilder.Entity<TermCourseOffering>(entity =>
        {
            entity.HasOne(x => x.AcademicTerm)
                .WithMany()
                .HasForeignKey(x => x.AcademicTermId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ProgramCourse)
                .WithMany(x => x.Offerings)
                .HasForeignKey(x => x.ProgramCourseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.AcademicTermId, x.ProgramCourseId }).IsUnique();
        });

       modelBuilder.Entity<AcademicTerm>(entity =>
{
    entity.HasOne(x => x.University)
        .WithMany(x => x.AcademicTerms)
        .HasForeignKey(x => x.UniversityId)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasIndex(x => new { x.UniversityId, x.Code })
        .IsUnique();

    entity.Property(x => x.Status)
        .HasConversion<string>()
        .HasMaxLength(20);
});

        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasOne(x => x.AcademicTerm)
                .WithMany()
                .HasForeignKey(x => x.AcademicTermId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.AcademicTermId, x.Code })
                .IsUnique();

            entity.Property(x => x.Code).HasMaxLength(20);
            entity.Property(x => x.Name).HasMaxLength(150);

            entity.Property(x => x.Type)
                .HasConversion<string>()
                .HasMaxLength(20);
        });

        modelBuilder.Entity<CourseRelation>(entity =>
        {
            entity.HasOne(x => x.Course)
                .WithMany()
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.RelatedCourse)
                .WithMany()
                .HasForeignKey(x => x.RelatedCourseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Type)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.HasIndex(x => new { x.CourseId, x.RelatedCourseId })
                .IsUnique();
        });

        modelBuilder.Entity<CourseGroup>(entity =>
{
    // رابطه قدیمی با Course
    entity.HasOne(x => x.Course)
        .WithMany()
        .HasForeignKey(x => x.CourseId)
        .IsRequired(false)
        .OnDelete(DeleteBehavior.Restrict);

    // شماره گروه در ساختار قدیمی
    entity.HasIndex(x => new { x.CourseId, x.GroupNumber })
        .IsUnique();

    // رابطه جدید با TermCourseOffering
    entity.HasOne(x => x.TermCourseOffering)
        .WithMany(x => x.Groups)
        .HasForeignKey(x => x.TermCourseOfferingId)
        .IsRequired(false)
        .OnDelete(DeleteBehavior.Restrict);

    // شماره گروه در هر ارائه درس یکتا باشد
    entity.HasIndex(x => new
    {
        x.TermCourseOfferingId,
        x.GroupNumber
    })
    .IsUnique()
    .HasFilter("\"TermCourseOfferingId\" IS NOT NULL");

    entity.HasOne(x => x.Instructor)
        .WithMany()
        .HasForeignKey(x => x.InstructorId)
        .OnDelete(DeleteBehavior.SetNull);
});

        modelBuilder.Entity<Instructor>(entity =>
        {
            entity.Property(x => x.FirstName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.LastName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.PersonnelCode).HasMaxLength(50);
            entity.Property(x => x.PhoneNumber).HasMaxLength(20);

            entity.HasOne(x => x.University)
                .WithMany(x => x.Instructors)
                .HasForeignKey(x => x.UniversityId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.UniversityId, x.PersonnelCode })
                .IsUnique()
                .HasFilter("\"PersonnelCode\" IS NOT NULL");
        });

        modelBuilder.Entity<CourseGroup>()
            .HasOne(x => x.TermCourseOffering)
            .WithMany(x => x.Groups)
            .HasForeignKey(x => x.TermCourseOfferingId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CourseGroup>()
            .HasOne(x => x.Instructor)
            .WithMany()
            .HasForeignKey(x => x.InstructorId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ClassMeeting>(entity =>
        {
            entity.HasOne(x => x.CourseGroup)
                .WithMany(x => x.Meetings)
                .HasForeignKey(x => x.CourseGroupId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(x => x.DayOfWeek)
                .HasConversion<string>();

            entity.HasIndex(x => new
            {
                x.CourseGroupId,
                x.DayOfWeek,
                x.StartTime
            });
        });

        modelBuilder.Entity<StudentPlan>(entity =>
{
    entity.Property(x => x.Status)
        .HasMaxLength(20)
        .IsRequired();

    entity.HasOne(x => x.AcademicTerm)
        .WithMany()
        .HasForeignKey(x => x.AcademicTermId)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasOne(x => x.AcademicProgram)
        .WithMany()
        .HasForeignKey(x => x.AcademicProgramId)
        .IsRequired(false)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasIndex(x => new
    {
        x.StudentId,
        x.AcademicTermId
    });

    entity.HasIndex(x => new
    {
        x.StudentId,
        x.AcademicTermId
    })
    .IsUnique()
    .HasFilter("\"Status\" = 'Selected'");
});

modelBuilder.Entity<StudentPlanCourse>(entity =>
{
    entity.HasOne(x => x.StudentPlan)
        .WithMany(x => x.Courses)
        .HasForeignKey(x => x.StudentPlanId)
        .OnDelete(DeleteBehavior.Cascade);

    entity.HasOne(x => x.Course)
        .WithMany()
        .HasForeignKey(x => x.CourseId)
        .IsRequired(false)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasOne(x => x.ProgramCourse)
        .WithMany()
        .HasForeignKey(x => x.ProgramCourseId)
        .IsRequired(false)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasOne(x => x.Group)
        .WithMany()
        .HasForeignKey(x => x.GroupId)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasIndex(x => new { x.StudentPlanId, x.CourseId })
        .IsUnique()
        .HasFilter("\"CourseId\" IS NOT NULL");

    entity.HasIndex(x => new { x.StudentPlanId, x.ProgramCourseId })
        .IsUnique()
        .HasFilter("\"ProgramCourseId\" IS NOT NULL");
});

modelBuilder.Entity<StudentPlanPassedCourse>(entity =>
{
    entity.HasOne(x => x.StudentPlan)
        .WithMany(x => x.PassedCourses)
        .HasForeignKey(x => x.StudentPlanId)
        .OnDelete(DeleteBehavior.Cascade);

    entity.HasOne(x => x.Course)
        .WithMany()
        .HasForeignKey(x => x.CourseId)
        .IsRequired(false)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasOne(x => x.ProgramCourse)
        .WithMany()
        .HasForeignKey(x => x.ProgramCourseId)
        .IsRequired(false)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasIndex(x => new { x.StudentPlanId, x.CourseId })
        .IsUnique()
        .HasFilter("\"CourseId\" IS NOT NULL");

    entity.HasIndex(x => new { x.StudentPlanId, x.ProgramCourseId })
        .IsUnique()
        .HasFilter("\"ProgramCourseId\" IS NOT NULL");
});
    }
}
