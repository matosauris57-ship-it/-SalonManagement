using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20261209210000_AddBirthdaysAndPromotions")]
public class AddBirthdaysAndPromotions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "BirthdayMailYear",
            table: "Customers",
            type: "int",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Promotions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Title = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Detail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                StartsOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                EndsOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                MailedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                MailedCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Promotions", x => x.Id);
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Promotions");
        migrationBuilder.DropColumn(name: "BirthdayMailYear", table: "Customers");
    }
}
