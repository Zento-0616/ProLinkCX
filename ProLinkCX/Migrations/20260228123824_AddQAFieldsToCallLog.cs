using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProLinkCX.Migrations
{
    /// <inheritdoc />
    public partial class AddQAFieldsToCallLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Id",
                table: "HelpDeskTickets",
                newName: "TicketID");

            migrationBuilder.AddColumn<string>(
                name: "CustomerName",
                table: "HelpDeskTickets",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "HelpDeskTickets",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CoachingFeedback",
                table: "CallLogs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "QualityScore",
                table: "CallLogs",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomerName",
                table: "HelpDeskTickets");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "HelpDeskTickets");

            migrationBuilder.DropColumn(
                name: "CoachingFeedback",
                table: "CallLogs");

            migrationBuilder.DropColumn(
                name: "QualityScore",
                table: "CallLogs");

            migrationBuilder.RenameColumn(
                name: "TicketID",
                table: "HelpDeskTickets",
                newName: "Id");
        }
    }
}
