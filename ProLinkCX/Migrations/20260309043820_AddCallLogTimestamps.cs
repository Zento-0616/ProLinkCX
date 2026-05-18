using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProLinkCX.Migrations
{
    /// <inheritdoc />
    public partial class AddCallLogTimestamps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EndTime",
                table: "CallLogs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartTime",
                table: "CallLogs",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndTime",
                table: "CallLogs");

            migrationBuilder.DropColumn(
                name: "StartTime",
                table: "CallLogs");
        }
    }
}
