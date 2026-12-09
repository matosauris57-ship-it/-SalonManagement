using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20261209180000_AddBlogAuthorPhoto")]
public class AddBlogAuthorPhoto : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AuthorPhotoFileName",
            table: "BlogPosts",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "AuthorPhotoContentType",
            table: "BlogPosts",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "ShowAuthorPhoto",
            table: "BlogPosts",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ShowAuthorPhoto", table: "BlogPosts");
        migrationBuilder.DropColumn(name: "AuthorPhotoContentType", table: "BlogPosts");
        migrationBuilder.DropColumn(name: "AuthorPhotoFileName", table: "BlogPosts");
    }
}
