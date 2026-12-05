using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hiram.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBorrowers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "borrowers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Department = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Contact = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Archived = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_borrowers", x => x.Id);
                    table.CheckConstraint("ck_borrowers_department_not_blank", "LEN(LTRIM(RTRIM([Department]))) > 0");
                    table.CheckConstraint("ck_borrowers_name_not_blank", "LEN(LTRIM(RTRIM([Name]))) > 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_borrowers_Name",
                table: "borrowers",
                column: "Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "borrowers");
        }
    }
}
