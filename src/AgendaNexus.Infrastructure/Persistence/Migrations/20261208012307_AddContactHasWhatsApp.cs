using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendaNexus.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContactHasWhatsApp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "has_whatsapp",
                table: "contacts",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "has_whatsapp",
                table: "contacts");
        }
    }
}
