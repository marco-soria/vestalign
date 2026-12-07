using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VestAlign.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCitationPolicyVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "citation_policy_version",
                schema: "vestalign",
                table: "recommendations",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "citation_policy_version",
                schema: "vestalign",
                table: "recommendations");
        }
    }
}
