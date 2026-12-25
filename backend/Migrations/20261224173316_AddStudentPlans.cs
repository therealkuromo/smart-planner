using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPlanner.API.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudentPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AcademicTermId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MinCredits = table.Column<int>(type: "integer", nullable: false),
                    MaxCredits = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConfirmedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentPlans_AcademicTerms_AcademicTermId",
                        column: x => x.AcademicTermId,
                        principalTable: "AcademicTerms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentPlanCourses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    CourseId = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentPlanCourses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentPlanCourses_CourseGroups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "CourseGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentPlanCourses_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentPlanCourses_StudentPlans_StudentPlanId",
                        column: x => x.StudentPlanId,
                        principalTable: "StudentPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudentPlanPassedCourses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    CourseId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentPlanPassedCourses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentPlanPassedCourses_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentPlanPassedCourses_StudentPlans_StudentPlanId",
                        column: x => x.StudentPlanId,
                        principalTable: "StudentPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentPlanCourses_CourseId",
                table: "StudentPlanCourses",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentPlanCourses_GroupId",
                table: "StudentPlanCourses",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentPlanCourses_StudentPlanId_CourseId",
                table: "StudentPlanCourses",
                columns: new[] { "StudentPlanId", "CourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentPlanPassedCourses_CourseId",
                table: "StudentPlanPassedCourses",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentPlanPassedCourses_StudentPlanId_CourseId",
                table: "StudentPlanPassedCourses",
                columns: new[] { "StudentPlanId", "CourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentPlans_AcademicTermId",
                table: "StudentPlans",
                column: "AcademicTermId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentPlans_StudentId_AcademicTermId",
                table: "StudentPlans",
                columns: new[] { "StudentId", "AcademicTermId" },
                unique: true,
                filter: "\"Status\" = 'Selected'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentPlanCourses");

            migrationBuilder.DropTable(
                name: "StudentPlanPassedCourses");

            migrationBuilder.DropTable(
                name: "StudentPlans");
        }
    }
}
