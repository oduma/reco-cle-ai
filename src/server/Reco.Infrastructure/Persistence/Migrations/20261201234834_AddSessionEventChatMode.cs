using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reco.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionEventChatMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "chat_mode",
                table: "session_events",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "chat_mode",
                table: "session_events");
        }
    }
}
