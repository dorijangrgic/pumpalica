using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pumpalica.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UsernameUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "nickname",
                table: "user",
                newName: "username");

            migrationBuilder.CreateIndex(
                name: "ix_user_username",
                table: "user",
                column: "username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_user_username",
                table: "user");

            migrationBuilder.RenameColumn(
                name: "username",
                table: "user",
                newName: "nickname");
        }
    }
}
