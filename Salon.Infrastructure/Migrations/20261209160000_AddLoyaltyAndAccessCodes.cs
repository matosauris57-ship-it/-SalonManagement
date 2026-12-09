using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20261209160000_AddLoyaltyAndAccessCodes")]
public class AddLoyaltyAndAccessCodes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "LoyaltyGiftsRedeemed",
            table: "Customers",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "LoyaltyStarPercent",
            table: "Bookings",
            type: "int",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AccessCodes",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Purpose = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PhoneDigits = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                CodeHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                Attempts = table.Column<int>(type: "int", nullable: false),
                ConsumedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AccessCodes", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AccessCodes_Purpose_PhoneDigits",
            table: "AccessCodes",
            columns: new[] { "Purpose", "PhoneDigits" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "AccessCodes");
        migrationBuilder.DropColumn(name: "LoyaltyGiftsRedeemed", table: "Customers");
        migrationBuilder.DropColumn(name: "LoyaltyStarPercent", table: "Bookings");
    }
}
