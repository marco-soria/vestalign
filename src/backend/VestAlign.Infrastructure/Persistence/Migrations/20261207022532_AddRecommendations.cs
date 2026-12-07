using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VestAlign.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRecommendations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "recommendations",
                schema: "vestalign",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assessment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    evaluation_year = table.Column<int>(type: "integer", nullable: false),
                    suitability_policy_version = table.Column<int>(type: "integer", nullable: false),
                    catalog_policy_version = table.Column<int>(type: "integer", nullable: false),
                    catalog_snapshot_date = table.Column<DateOnly>(type: "date", nullable: false),
                    primary_ticker = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    details = table.Column<string>(type: "jsonb", nullable: false),
                    horizon_band = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    profile = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    max_instrument_risk = table.Column<int>(type: "integer", nullable: false),
                    target_equity_share = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recommendations", x => x.id);
                    table.ForeignKey(
                        name: "fk_recommendations_assessments_assessment_id",
                        column: x => x.assessment_id,
                        principalSchema: "vestalign",
                        principalTable: "assessments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_recommendations_users_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "vestalign",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_recommendations_assessment_id",
                schema: "vestalign",
                table: "recommendations",
                column: "assessment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_recommendations_owner_id",
                schema: "vestalign",
                table: "recommendations",
                column: "owner_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "recommendations",
                schema: "vestalign");
        }
    }
}
