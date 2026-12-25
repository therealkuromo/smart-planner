using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPlanner.API.Migrations
{
    /// <inheritdoc />
    public partial class LinkCourseToAcademicTerm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Courses_Code",
                table: "Courses");

            migrationBuilder.AddColumn<Guid>(
                name: "AcademicTermId",
                table: "Courses",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

migrationBuilder.Sql("""
    UPDATE "Courses"
    SET "AcademicTermId" = (
        SELECT "Id"
        FROM "AcademicTerms"
        WHERE "Code" = '4052'
          AND "Status" = 'Active'
        LIMIT 1
    )
    WHERE "AcademicTermId" = '00000000-0000-0000-0000-000000000000';
    """);

            migrationBuilder.CreateIndex(
                name: "IX_Courses_AcademicTermId_Code",
                table: "Courses",
                columns: new[] { "AcademicTermId", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_AcademicTerms_AcademicTermId",
                table: "Courses",
                column: "AcademicTermId",
                principalTable: "AcademicTerms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Courses_AcademicTerms_AcademicTermId",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_AcademicTermId_Code",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "AcademicTermId",
                table: "Courses");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_Code",
                table: "Courses",
                column: "Code",
                unique: true);
        }
    }
}
