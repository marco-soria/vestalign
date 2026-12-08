using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VestAlign.Infrastructure.Persistence.Migrations
{
    /// <summary>Brief #19: the narrative template version of every recommendation; existing rows get 1.</summary>
    public partial class AddNarrativeTemplateVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "narrative_template_version",
                schema: "vestalign",
                table: "recommendations",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            // Existing rows read with template version 1; new rows always write the version, so no default remains.
            migrationBuilder.AlterColumn<int>(
                name: "narrative_template_version",
                schema: "vestalign",
                table: "recommendations",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "narrative_template_version",
                schema: "vestalign",
                table: "recommendations");
        }
    }
}
