using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProLinkCX.Migrations
{
    /// <inheritdoc />
    public partial class SyncCallLogDatabaseSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DurationSeconds",
                table: "CallLogs",
                newName: "DurationInSeconds");

            migrationBuilder.RenameColumn(
                name: "CustomerNumber",
                table: "CallLogs",
                newName: "PhoneNumber");

            migrationBuilder.RenameColumn(
                name: "CallID",
                table: "CallLogs",
                newName: "CallLogID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PhoneNumber",
                table: "CallLogs",
                newName: "CustomerNumber");

            migrationBuilder.RenameColumn(
                name: "DurationInSeconds",
                table: "CallLogs",
                newName: "DurationSeconds");

            migrationBuilder.RenameColumn(
                name: "CallLogID",
                table: "CallLogs",
                newName: "CallID");
        }
    }
}
