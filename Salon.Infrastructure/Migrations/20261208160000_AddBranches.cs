using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20261208160000_AddBranches")]
public class AddBranches : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Branches",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                Phone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Branches", x => x.Id);
            });

        migrationBuilder.Sql("""
            IF NOT EXISTS (SELECT 1 FROM Branches)
            BEGIN
                SET IDENTITY_INSERT Branches ON;
                INSERT INTO Branches (Id, Name, Address, Phone, IsActive)
                VALUES (1, N'Sucursal principal', NULL, NULL, 1);
                SET IDENTITY_INSERT Branches OFF;
            END
            """);

        AddBranchColumn(migrationBuilder, "Bookings");
        AddBranchColumn(migrationBuilder, "Staff");
        AddBranchColumn(migrationBuilder, "Services");
        AddBranchColumn(migrationBuilder, "Products");
        AddBranchColumn(migrationBuilder, "Sales");
        AddBranchColumn(migrationBuilder, "CashDrawerSessions");
        AddBranchColumn(migrationBuilder, "DailyReconciliations");

        migrationBuilder.DropIndex(
            name: "IX_DailyReconciliations_BusinessDate",
            table: "DailyReconciliations");

        migrationBuilder.CreateIndex(
            name: "IX_DailyReconciliations_BranchId_BusinessDate",
            table: "DailyReconciliations",
            columns: new[] { "BranchId", "BusinessDate" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_DailyReconciliations_BranchId_BusinessDate",
            table: "DailyReconciliations");

        migrationBuilder.CreateIndex(
            name: "IX_DailyReconciliations_BusinessDate",
            table: "DailyReconciliations",
            column: "BusinessDate",
            unique: true);

        foreach (var table in new[] { "Bookings", "Staff", "Services", "Products", "Sales", "CashDrawerSessions", "DailyReconciliations" })
        {
            migrationBuilder.DropForeignKey($"FK_{table}_Branches_BranchId", table);
            migrationBuilder.DropIndex($"IX_{table}_BranchId", table);
            migrationBuilder.DropColumn("BranchId", table);
        }

        migrationBuilder.DropTable("Branches");
    }

    private static void AddBranchColumn(MigrationBuilder migrationBuilder, string table)
    {
        migrationBuilder.AddColumn<int>(
            name: "BranchId",
            table: table,
            type: "int",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.CreateIndex(
            name: $"IX_{table}_BranchId",
            table: table,
            column: "BranchId");

        migrationBuilder.AddForeignKey(
            name: $"FK_{table}_Branches_BranchId",
            table: table,
            column: "BranchId",
            principalTable: "Branches",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}
