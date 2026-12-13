using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LostAndFound.API.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAiVectors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "NeedsAiIndexing",
                table: "Posts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<byte[]>(
                name: "TextEmbedding",
                table: "Posts",
                type: "varbinary(4096)",
                maxLength: 4096,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Embedding",
                table: "PostImages",
                type: "varbinary(3072)",
                maxLength: 3072,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Posts_NeedsAiIndexing",
                table: "Posts",
                column: "NeedsAiIndexing");

            // Reports that existed before the AI features are indexed too, once the AI service is configured.
            migrationBuilder.Sql("UPDATE [Posts] SET [NeedsAiIndexing] = 1 WHERE [Visibility] <> N'Deleted';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Posts_NeedsAiIndexing",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "NeedsAiIndexing",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "TextEmbedding",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "Embedding",
                table: "PostImages");
        }
    }
}
