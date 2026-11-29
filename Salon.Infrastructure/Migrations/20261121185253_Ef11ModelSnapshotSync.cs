using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salon.Infrastructure.Migrations;

/// <summary>
/// Empty migration that only refreshes the EF Core 11 model snapshot.
/// Schema changes were already applied by <c>20261121180000_ArchitectureHardening</c>.
/// </summary>
public partial class _20261121185253_Ef11ModelSnapshotSync : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Intentionally empty — database already matches the model after ArchitectureHardening.
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Intentionally empty.
    }
}
