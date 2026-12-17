using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pumpalica.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GroupMemberReminders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "last_evening_reminder_on",
                table: "group_member",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "last_reminder_on",
                table: "group_member",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "last_evening_reminder_on",
                table: "group_member");

            migrationBuilder.DropColumn(
                name: "last_reminder_on",
                table: "group_member");
        }
    }
}
