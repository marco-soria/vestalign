using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VestAlign.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProspectuses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "prospectus_documents",
                schema: "vestalign",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    instrument_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    page_count = table.Column<int>(type: "integer", nullable: false),
                    ingested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_current = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    source_kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    source_url = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_prospectus_documents", x => x.id);
                    table.ForeignKey(
                        name: "fk_prospectus_documents_instruments_instrument_id",
                        column: x => x.instrument_id,
                        principalSchema: "vestalign",
                        principalTable: "instruments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "prospectus_sections",
                schema: "vestalign",
                columns: table => new
                {
                    kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    prospectus_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordinal = table.Column<int>(type: "integer", nullable: false),
                    text = table.Column<string>(type: "character varying(20000)", maxLength: 20000, nullable: false),
                    is_truncated = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_prospectus_sections", x => new { x.prospectus_document_id, x.kind });
                    table.ForeignKey(
                        name: "fk_prospectus_sections_prospectus_documents_prospectus_documen",
                        column: x => x.prospectus_document_id,
                        principalSchema: "vestalign",
                        principalTable: "prospectus_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_prospectus_documents_instrument_sha256",
                schema: "vestalign",
                table: "prospectus_documents",
                columns: new[] { "instrument_id", "sha256" },
                unique: true);

            // One current document per instrument, checked at commit: a partial unique index is checked per row, and
            // swapping the current document updates two rows in an order EF Core does not guarantee.
            migrationBuilder.Sql(
                "ALTER TABLE vestalign.prospectus_documents ADD CONSTRAINT ex_prospectus_documents_one_current " +
                "EXCLUDE USING btree (instrument_id WITH =) WHERE (is_current) DEFERRABLE INITIALLY DEFERRED;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "prospectus_sections",
                schema: "vestalign");

            migrationBuilder.DropTable(
                name: "prospectus_documents",
                schema: "vestalign");
        }
    }
}
