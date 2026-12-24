using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EkipGorevApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkloadIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_AssigneeId",
                table: "Tasks");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_AssigneeId_Status_DueDate_CompletedAt_StartedAt",
                table: "Tasks",
                columns: new[] { "AssigneeId", "Status", "DueDate", "CompletedAt", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_AssigneeId_Status_DueDate_CompletedAt_StartedAt",
                table: "Tasks");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_AssigneeId",
                table: "Tasks",
                column: "AssigneeId");
        }
    }
}
