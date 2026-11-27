using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TutorCrm.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Students",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FullName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Grade = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ParentContact = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Students", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Subjects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    HourlyRate = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subjects", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Payments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Method = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Payments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Lessons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lessons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Lessons_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Lessons_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Students",
                columns: new[] { "Id", "CreatedAt", "DiscountPercent", "Email", "FullName", "Grade", "Notes", "ParentContact", "Phone" },
                values: new object[,]
                {
                    { new Guid("5c2d9e71-6a4b-4c3d-8e2f-7a9b0c1d2e01"), new DateTime(2026, 9, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 0m, "olena.kovalenko@example.com", "Олена Коваленко", "9 клас", "Підготовка до ДПА", "Ірина Коваленко, +380501112200", "+380501112233" },
                    { new Guid("5c2d9e71-6a4b-4c3d-8e2f-7a9b0c1d2e02"), new DateTime(2026, 9, 2, 12, 0, 0, 0, DateTimeKind.Unspecified), 10m, "maksym.shevchenko@example.com", "Максим Шевченко", "11 клас", "Підготовка до НМТ", "Андрій Шевченко, +380672223300", "+380672223344" }
                });

            migrationBuilder.InsertData(
                table: "Subjects",
                columns: new[] { "Id", "Description", "HourlyRate", "Name" },
                values: new object[,]
                {
                    { new Guid("8a1f0c52-3b8e-4f7a-9a51-1f6b2c3d4e01"), "Алгебра та геометрія", 400m, "Математика" },
                    { new Guid("8a1f0c52-3b8e-4f7a-9a51-1f6b2c3d4e02"), "Граматика, розмовна практика", 350m, "Англійська мова" },
                    { new Guid("8a1f0c52-3b8e-4f7a-9a51-1f6b2c3d4e03"), "Механіка, електрика, оптика", 450m, "Фізика" }
                });

            migrationBuilder.InsertData(
                table: "Lessons",
                columns: new[] { "Id", "DurationMinutes", "Notes", "Price", "StartTime", "Status", "StudentId", "SubjectId" },
                values: new object[,]
                {
                    { new Guid("d1e2f3a4-0000-4000-8000-000000000001"), 60, "Квадратні рівняння", 400m, new DateTime(2026, 10, 5, 15, 0, 0, 0, DateTimeKind.Unspecified), "Completed", new Guid("5c2d9e71-6a4b-4c3d-8e2f-7a9b0c1d2e01"), new Guid("8a1f0c52-3b8e-4f7a-9a51-1f6b2c3d4e01") },
                    { new Guid("d1e2f3a4-0000-4000-8000-000000000002"), 90, "Теорема Віета", 600m, new DateTime(2026, 10, 12, 15, 0, 0, 0, DateTimeKind.Unspecified), "Completed", new Guid("5c2d9e71-6a4b-4c3d-8e2f-7a9b0c1d2e01"), new Guid("8a1f0c52-3b8e-4f7a-9a51-1f6b2c3d4e01") },
                    { new Guid("d1e2f3a4-0000-4000-8000-000000000003"), 60, "Закони Ньютона", 405m, new DateTime(2026, 10, 6, 17, 0, 0, 0, DateTimeKind.Unspecified), "Completed", new Guid("5c2d9e71-6a4b-4c3d-8e2f-7a9b0c1d2e02"), new Guid("8a1f0c52-3b8e-4f7a-9a51-1f6b2c3d4e03") },
                    { new Guid("d1e2f3a4-0000-4000-8000-000000000004"), 60, "", 315m, new DateTime(2026, 10, 13, 17, 0, 0, 0, DateTimeKind.Unspecified), "Missed", new Guid("5c2d9e71-6a4b-4c3d-8e2f-7a9b0c1d2e02"), new Guid("8a1f0c52-3b8e-4f7a-9a51-1f6b2c3d4e02") }
                });

            migrationBuilder.InsertData(
                table: "Payments",
                columns: new[] { "Id", "Amount", "Comment", "Method", "PaymentDate", "StudentId" },
                values: new object[,]
                {
                    { new Guid("e1f2a3b4-0000-4000-8000-000000000001"), 1000m, "Оплата за жовтень", "Card", new DateTime(2026, 10, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("5c2d9e71-6a4b-4c3d-8e2f-7a9b0c1d2e01") },
                    { new Guid("e1f2a3b4-0000-4000-8000-000000000002"), 300m, "", "Cash", new DateTime(2026, 10, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("5c2d9e71-6a4b-4c3d-8e2f-7a9b0c1d2e02") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_StartTime",
                table: "Lessons",
                column: "StartTime");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_StudentId",
                table: "Lessons",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_SubjectId",
                table: "Lessons",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_PaymentDate",
                table: "Payments",
                column: "PaymentDate");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_StudentId",
                table: "Payments",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_Students_Email",
                table: "Students",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_Name",
                table: "Subjects",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Lessons");

            migrationBuilder.DropTable(
                name: "Payments");

            migrationBuilder.DropTable(
                name: "Subjects");

            migrationBuilder.DropTable(
                name: "Students");
        }
    }
}
