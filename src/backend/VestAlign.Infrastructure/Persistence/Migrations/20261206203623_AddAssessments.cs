using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VestAlign.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssessments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessments",
                schema: "vestalign",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    policy_version = table.Column<int>(type: "integer", nullable: false),
                    answers = table.Column<string>(type: "jsonb", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    binding_axis = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    capacity_score = table.Column<int>(type: "integer", nullable: false),
                    result_details = table.Column<string>(type: "jsonb", nullable: false),
                    horizon_band = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    profile = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    tolerance_score = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_assessments", x => x.id);
                    table.ForeignKey(
                        name: "fk_assessments_users_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "vestalign",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_assessments_owner_id_completed_at",
                schema: "vestalign",
                table: "assessments",
                columns: new[] { "owner_id", "completed_at" },
                descending: new[] { false, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessments",
                schema: "vestalign");
        }
    }
}
