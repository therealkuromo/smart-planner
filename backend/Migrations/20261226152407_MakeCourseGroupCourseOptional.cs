using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPlanner.API.Migrations
{
    /// <inheritdoc />
    public partial class MakeCourseGroupCourseOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CourseGroups_TermCourseOfferingId",
                table: "CourseGroups");

            migrationBuilder.AlterColumn<Guid>(
                name: "CourseId",
                table: "CourseGroups",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateIndex(
                name: "IX_CourseGroups_TermCourseOfferingId_GroupNumber",
                table: "CourseGroups",
                columns: new[] { "TermCourseOfferingId", "GroupNumber" },
                unique: true,
                filter: "\"TermCourseOfferingId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CourseGroups_TermCourseOfferingId_GroupNumber",
                table: "CourseGroups");

            migrationBuilder.AlterColumn<Guid>(
                name: "CourseId",
                table: "CourseGroups",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseGroups_TermCourseOfferingId",
                table: "CourseGroups",
                column: "TermCourseOfferingId");
        }
    }
}
