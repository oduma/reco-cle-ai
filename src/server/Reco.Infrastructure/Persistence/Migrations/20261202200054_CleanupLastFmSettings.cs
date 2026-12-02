using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reco.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CleanupLastFmSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Album art moved from Last.fm to the Deezer gateway (Epic #83): remove the legacy
            // Last.fm settings and their canonical defaults. COLLATE NOCASE also catches any
            // mixed-case spellings that may have been written by hand.
            migrationBuilder.Sql("""
                DELETE FROM app_settings
                WHERE key COLLATE NOCASE IN ('LASTFM_API_KEY', 'LASTFM_BASE_URL');
                """);

            migrationBuilder.Sql("""
                DELETE FROM app_setting_defaults
                WHERE key COLLATE NOCASE IN ('LASTFM_API_KEY', 'LASTFM_BASE_URL');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The deleted rows cannot be reliably restored — no rollback defined
            // (same approach as 20260506182637_CleanupRenamedPromptKeys).
        }
    }
}
