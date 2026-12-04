using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConCal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "album_curator_cache",
                columns: table => new
                {
                    album_key = table.Column<string>(type: "TEXT", nullable: false),
                    raw_album = table.Column<string>(type: "TEXT", nullable: false),
                    curators_json = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_album_curator_cache", x => x.album_key);
                });

            migrationBuilder.CreateTable(
                name: "credit_decomposition_cache",
                columns: table => new
                {
                    credit_key = table.Column<string>(type: "TEXT", nullable: false),
                    raw_credit = table.Column<string>(type: "TEXT", nullable: false),
                    primary_artists_json = table.Column<string>(type: "TEXT", nullable: false),
                    featured_artists_json = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credit_decomposition_cache", x => x.credit_key);
                });

            migrationBuilder.CreateTable(
                name: "processing_status",
                columns: table => new
                {
                    filename = table.Column<string>(type: "TEXT", nullable: false),
                    processed = table.Column<int>(type: "INTEGER", nullable: false, defaultValueSql: "0")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_processing_status", x => x.filename);
                });

            migrationBuilder.CreateTable(
                name: "song_artist_connections",
                columns: table => new
                {
                    file_path = table.Column<string>(type: "TEXT", nullable: false),
                    artist_rank_order = table.Column<int>(type: "INTEGER", nullable: false),
                    title = table.Column<string>(type: "TEXT", nullable: false),
                    directory_path = table.Column<string>(type: "TEXT", nullable: false),
                    album = table.Column<string>(type: "TEXT", nullable: false),
                    is_collection = table.Column<bool>(type: "INTEGER", nullable: false),
                    artist_name = table.Column<string>(type: "TEXT", nullable: false),
                    artist_type = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_song_artist_connections", x => new { x.file_path, x.artist_rank_order });
                });

            migrationBuilder.CreateIndex(
                name: "idx_connections_artist_type",
                table: "song_artist_connections",
                columns: new[] { "artist_name", "artist_type" });

            migrationBuilder.CreateIndex(
                name: "idx_connections_collection",
                table: "song_artist_connections",
                columns: new[] { "is_collection", "directory_path", "album" });

            migrationBuilder.CreateIndex(
                name: "idx_connections_file_path",
                table: "song_artist_connections",
                column: "file_path");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "album_curator_cache");

            migrationBuilder.DropTable(
                name: "credit_decomposition_cache");

            migrationBuilder.DropTable(
                name: "processing_status");

            migrationBuilder.DropTable(
                name: "song_artist_connections");
        }
    }
}
