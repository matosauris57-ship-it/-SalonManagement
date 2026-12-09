using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20261209141500_AddLookPosts")]
public class AddLookPosts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LookPosts",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                AuthorName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Caption = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                StoredFileName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LookPosts", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_LookPosts_Status",
            table: "LookPosts",
            column: "Status");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "LookPosts");
    }
}
