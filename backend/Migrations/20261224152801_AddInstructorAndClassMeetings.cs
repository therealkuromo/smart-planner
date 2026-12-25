using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPlanner.API.Migrations
{
    /// <inheritdoc />
    public partial class AddInstructorAndClassMeetings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "InstructorId",
                table: "CourseGroups",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ClassMeetings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CourseGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    DayOfWeek = table.Column<string>(type: "text", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassMeetings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassMeetings_CourseGroups_CourseGroupId",
                        column: x => x.CourseGroupId,
                        principalTable: "CourseGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseGroups_InstructorId",
                table: "CourseGroups",
                column: "InstructorId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassMeetings_CourseGroupId_DayOfWeek_StartTime",
                table: "ClassMeetings",
                columns: new[] { "CourseGroupId", "DayOfWeek", "StartTime" });

            migrationBuilder.AddForeignKey(
                name: "FK_CourseGroups_Instructors_InstructorId",
                table: "CourseGroups",
                column: "InstructorId",
                principalTable: "Instructors",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CourseGroups_Instructors_InstructorId",
                table: "CourseGroups");

            migrationBuilder.DropTable(
                name: "ClassMeetings");

            migrationBuilder.DropIndex(
                name: "IX_CourseGroups_InstructorId",
                table: "CourseGroups");

            migrationBuilder.DropColumn(
                name: "InstructorId",
                table: "CourseGroups");
        }
    }
}
