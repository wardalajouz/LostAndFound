using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LostAndFound.API.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHandoverDetailsAndBio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Bio",
                table: "Users",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "HandoverDate",
                table: "Posts",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "HandoverTime",
                table: "Posts",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PickupInstructions",
                table: "Posts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecurityOffice",
                table: "Posts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Bio",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "HandoverDate",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "HandoverTime",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "PickupInstructions",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "SecurityOffice",
                table: "Posts");
        }
    }
}
