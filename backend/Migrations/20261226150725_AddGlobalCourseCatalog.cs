using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPlanner.API.Migrations
{
    /// <inheritdoc />
    public partial class AddGlobalCourseCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Instructors_PersonnelCode",
                table: "Instructors");

            migrationBuilder.DropIndex(
                name: "IX_AcademicTerms_Code",
                table: "AcademicTerms");

            migrationBuilder.AddColumn<Guid>(
                name: "UniversityId",
                table: "Instructors",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TermCourseOfferingId",
                table: "CourseGroups",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UniversityId",
                table: "AcademicTerms",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CatalogCourses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    EnglishTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogCourses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Universities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Universities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CourseCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CatalogCourseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseCodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseCodes_CatalogCourses_CatalogCourseId",
                        column: x => x.CatalogCourseId,
                        principalTable: "CatalogCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AcademicPrograms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UniversityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    DegreeLevel = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicPrograms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AcademicPrograms_Universities_UniversityId",
                        column: x => x.UniversityId,
                        principalTable: "Universities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProgramCourses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AcademicProgramId = table.Column<Guid>(type: "uuid", nullable: false),
                    CatalogCourseId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocalCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Credits = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsMandatory = table.Column<bool>(type: "boolean", nullable: false),
                    RecommendedSemester = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramCourses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProgramCourses_AcademicPrograms_AcademicProgramId",
                        column: x => x.AcademicProgramId,
                        principalTable: "AcademicPrograms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProgramCourses_CatalogCourses_CatalogCourseId",
                        column: x => x.CatalogCourseId,
                        principalTable: "CatalogCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProgramCourseRelations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProgramCourseId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelatedProgramCourseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramCourseRelations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProgramCourseRelations_ProgramCourses_ProgramCourseId",
                        column: x => x.ProgramCourseId,
                        principalTable: "ProgramCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProgramCourseRelations_ProgramCourses_RelatedProgramCourseId",
                        column: x => x.RelatedProgramCourseId,
                        principalTable: "ProgramCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TermCourseOfferings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AcademicTermId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProgramCourseId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TermCourseOfferings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TermCourseOfferings_AcademicTerms_AcademicTermId",
                        column: x => x.AcademicTermId,
                        principalTable: "AcademicTerms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TermCourseOfferings_ProgramCourses_ProgramCourseId",
                        column: x => x.ProgramCourseId,
                        principalTable: "ProgramCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Instructors_UniversityId_PersonnelCode",
                table: "Instructors",
                columns: new[] { "UniversityId", "PersonnelCode" },
                unique: true,
                filter: "\"PersonnelCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CourseGroups_TermCourseOfferingId",
                table: "CourseGroups",
                column: "TermCourseOfferingId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicTerms_UniversityId_Code",
                table: "AcademicTerms",
                columns: new[] { "UniversityId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AcademicPrograms_UniversityId_Code",
                table: "AcademicPrograms",
                columns: new[] { "UniversityId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseCodes_CatalogCourseId",
                table: "CourseCodes",
                column: "CatalogCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseCodes_Source_Code",
                table: "CourseCodes",
                columns: new[] { "Source", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgramCourseRelations_ProgramCourseId_RelatedProgramCourse~",
                table: "ProgramCourseRelations",
                columns: new[] { "ProgramCourseId", "RelatedProgramCourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgramCourseRelations_RelatedProgramCourseId",
                table: "ProgramCourseRelations",
                column: "RelatedProgramCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramCourses_AcademicProgramId_CatalogCourseId",
                table: "ProgramCourses",
                columns: new[] { "AcademicProgramId", "CatalogCourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgramCourses_AcademicProgramId_LocalCode",
                table: "ProgramCourses",
                columns: new[] { "AcademicProgramId", "LocalCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgramCourses_CatalogCourseId",
                table: "ProgramCourses",
                column: "CatalogCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_TermCourseOfferings_AcademicTermId_ProgramCourseId",
                table: "TermCourseOfferings",
                columns: new[] { "AcademicTermId", "ProgramCourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TermCourseOfferings_ProgramCourseId",
                table: "TermCourseOfferings",
                column: "ProgramCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Universities_Code",
                table: "Universities",
                column: "Code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AcademicTerms_Universities_UniversityId",
                table: "AcademicTerms",
                column: "UniversityId",
                principalTable: "Universities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CourseGroups_TermCourseOfferings_TermCourseOfferingId",
                table: "CourseGroups",
                column: "TermCourseOfferingId",
                principalTable: "TermCourseOfferings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Instructors_Universities_UniversityId",
                table: "Instructors",
                column: "UniversityId",
                principalTable: "Universities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AcademicTerms_Universities_UniversityId",
                table: "AcademicTerms");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseGroups_TermCourseOfferings_TermCourseOfferingId",
                table: "CourseGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_Instructors_Universities_UniversityId",
                table: "Instructors");

            migrationBuilder.DropTable(
                name: "CourseCodes");

            migrationBuilder.DropTable(
                name: "ProgramCourseRelations");

            migrationBuilder.DropTable(
                name: "TermCourseOfferings");

            migrationBuilder.DropTable(
                name: "ProgramCourses");

            migrationBuilder.DropTable(
                name: "AcademicPrograms");

            migrationBuilder.DropTable(
                name: "CatalogCourses");

            migrationBuilder.DropTable(
                name: "Universities");

            migrationBuilder.DropIndex(
                name: "IX_Instructors_UniversityId_PersonnelCode",
                table: "Instructors");

            migrationBuilder.DropIndex(
                name: "IX_CourseGroups_TermCourseOfferingId",
                table: "CourseGroups");

            migrationBuilder.DropIndex(
                name: "IX_AcademicTerms_UniversityId_Code",
                table: "AcademicTerms");

            migrationBuilder.DropColumn(
                name: "UniversityId",
                table: "Instructors");

            migrationBuilder.DropColumn(
                name: "TermCourseOfferingId",
                table: "CourseGroups");

            migrationBuilder.DropColumn(
                name: "UniversityId",
                table: "AcademicTerms");

            migrationBuilder.CreateIndex(
                name: "IX_Instructors_PersonnelCode",
                table: "Instructors",
                column: "PersonnelCode",
                unique: true,
                filter: "\"PersonnelCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicTerms_Code",
                table: "AcademicTerms",
                column: "Code",
                unique: true);
        }
    }
}
