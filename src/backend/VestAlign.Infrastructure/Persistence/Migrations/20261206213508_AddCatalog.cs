using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VestAlign.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "catalog_snapshots",
                schema: "vestalign",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    snapshot_date = table.Column<DateOnly>(type: "date", nullable: false),
                    source = table.Column<string>(type: "text", nullable: false),
                    imported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    added = table.Column<int>(type: "integer", nullable: false),
                    updated = table.Column<int>(type: "integer", nullable: false),
                    deactivated = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_catalog_snapshots", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "instruments",
                schema: "vestalign",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticker = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    last_snapshot_date = table.Column<DateOnly>(type: "date", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    asset_class = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    equity_share_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    expense_ratio_as_of = table.Column<DateOnly>(type: "date", nullable: false),
                    expense_ratio_percent = table.Column<decimal>(type: "numeric(6,4)", precision: 6, scale: 4, nullable: false),
                    horizon_class = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    inception_date = table.Column<DateOnly>(type: "date", nullable: false),
                    literature_url = table.Column<string>(type: "text", nullable: false),
                    management_style = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    minimum_initial_investment_usd = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    profile_url = table.Column<string>(type: "text", nullable: false),
                    risk_level = table.Column<int>(type: "integer", nullable: false),
                    summary_prospectus_url = table.Column<string>(type: "text", nullable: false),
                    target_year = table.Column<int>(type: "integer", nullable: true),
                    vanguard_category = table.Column<string>(type: "text", nullable: false),
                    vanguard_fund_id = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    vanguard_style = table.Column<string>(type: "text", nullable: false),
                    vanguard_type = table.Column<string>(type: "text", nullable: false),
                    vehicle = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_instruments", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_catalog_snapshots_snapshot_date",
                schema: "vestalign",
                table: "catalog_snapshots",
                column: "snapshot_date",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_instruments_ticker",
                schema: "vestalign",
                table: "instruments",
                column: "ticker",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "catalog_snapshots",
                schema: "vestalign");

            migrationBuilder.DropTable(
                name: "instruments",
                schema: "vestalign");
        }
    }
}
