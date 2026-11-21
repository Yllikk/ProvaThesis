using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProvaThesis.API.Data;

#nullable disable

namespace ProvaThesis.API.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260914190000_AddAuthUserEmailUniqueAndLastLogin")]
public partial class AddAuthUserEmailUniqueAndLastLogin : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "LastLoginAt",
            table: "Users",
            type: "datetime2",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Users_Email",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "LastLoginAt",
            table: "Users");
    }
}
