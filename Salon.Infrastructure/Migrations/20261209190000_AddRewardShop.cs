using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20261209190000_AddRewardShop")]
public class AddRewardShop : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "LoyaltyPointsSpent",
            table: "Customers",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "RewardOffers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                PointCost = table.Column<int>(type: "int", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                ImageFileName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                ImageContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RewardOffers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RewardRedemptions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CustomerId = table.Column<int>(type: "int", nullable: false),
                OfferId = table.Column<int>(type: "int", nullable: false),
                OfferName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                PointCost = table.Column<int>(type: "int", nullable: false),
                PercentCost = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RewardRedemptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_RewardRedemptions_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RewardRedemptions_RewardOffers_OfferId",
                    column: x => x.OfferId,
                    principalTable: "RewardOffers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RewardSessions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CustomerId = table.Column<int>(type: "int", nullable: false),
                TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RewardSessions", x => x.Id);
                table.ForeignKey(
                    name: "FK_RewardSessions_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(name: "IX_RewardRedemptions_CustomerId", table: "RewardRedemptions", column: "CustomerId");
        migrationBuilder.CreateIndex(name: "IX_RewardRedemptions_OfferId", table: "RewardRedemptions", column: "OfferId");
        migrationBuilder.CreateIndex(name: "IX_RewardSessions_CustomerId", table: "RewardSessions", column: "CustomerId");
        migrationBuilder.CreateIndex(name: "IX_RewardSessions_TokenHash", table: "RewardSessions", column: "TokenHash", unique: true);

        migrationBuilder.InsertData(
            table: "RewardOffers",
            columns: new[] { "Name", "Description", "PointCost", "IsActive", "SortOrder", "CreatedAt" },
            values: new object[,]
            {
                { "Mascarilla de hidratación", "Una mascarilla para dejar el cabello suave. Se aplica en el salón.", 3, true, 1, new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc) },
                { "Esmalte de color", "Color en las uñas, el tono que haya ese día.", 4, true, 2, new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc) },
                { "Tratamiento de brillo", "Un brillo extra al final del peinado.", 6, true, 3, new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc) },
                { "Peinado recogido", "Un recogido sencillo para una salida.", 8, true, 4, new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc) }
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "RewardSessions");
        migrationBuilder.DropTable(name: "RewardRedemptions");
        migrationBuilder.DropTable(name: "RewardOffers");
        migrationBuilder.DropColumn(name: "LoyaltyPointsSpent", table: "Customers");
    }
}
