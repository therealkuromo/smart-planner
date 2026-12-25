using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPlanner.API.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CourseRelations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CourseId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelatedCourseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseRelations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseRelations_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseRelations_Courses_RelatedCourseId",
                        column: x => x.RelatedCourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseRelations_CourseId_RelatedCourseId",
                table: "CourseRelations",
                columns: new[] { "CourseId", "RelatedCourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseRelations_RelatedCourseId",
                table: "CourseRelations",
                column: "RelatedCourseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CourseRelations");
        }
    }
}
