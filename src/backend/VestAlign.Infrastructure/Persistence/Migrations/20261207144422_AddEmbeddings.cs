using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace VestAlign.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmbeddings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.CreateTable(
                name: "embedding_seed_imports",
                schema: "vestalign",
                columns: table => new
                {
                    seed_file_hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    file_name = table.Column<string>(type: "text", nullable: false),
                    model = table.Column<string>(type: "text", nullable: false),
                    imported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    chunk_count = table.Column<int>(type: "integer", nullable: false),
                    topic_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_embedding_seed_imports", x => x.seed_file_hash);
                });

            migrationBuilder.CreateTable(
                name: "prospectus_chunk_embeddings",
                schema: "vestalign",
                columns: table => new
                {
                    chunk_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ticker = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    document_hash_prefix = table.Column<string>(type: "character(12)", fixedLength: true, maxLength: 12, nullable: false),
                    section = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    chunk_index = table.Column<int>(type: "integer", nullable: false),
                    text_fingerprint = table.Column<string>(type: "character(16)", fixedLength: true, maxLength: 16, nullable: false),
                    model = table.Column<string>(type: "text", nullable: false),
                    embedding = table.Column<Vector>(type: "vector(768)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_prospectus_chunk_embeddings", x => x.chunk_id);
                });

            migrationBuilder.CreateTable(
                name: "risk_topic_embeddings",
                schema: "vestalign",
                columns: table => new
                {
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    model = table.Column<string>(type: "text", nullable: false),
                    embedding = table.Column<Vector>(type: "vector(768)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_risk_topic_embeddings", x => x.code);
                });

            migrationBuilder.CreateIndex(
                name: "ix_prospectus_chunk_embeddings_embedding_cosine",
                schema: "vestalign",
                table: "prospectus_chunk_embeddings",
                column: "embedding")
                .Annotation("Npgsql:IndexMethod", "hnsw")
                .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_prospectus_chunk_embeddings_ticker_hash",
                schema: "vestalign",
                table: "prospectus_chunk_embeddings",
                columns: new[] { "ticker", "document_hash_prefix" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "embedding_seed_imports",
                schema: "vestalign");

            migrationBuilder.DropTable(
                name: "prospectus_chunk_embeddings",
                schema: "vestalign");

            migrationBuilder.DropTable(
                name: "risk_topic_embeddings",
                schema: "vestalign");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");
        }
    }
}
