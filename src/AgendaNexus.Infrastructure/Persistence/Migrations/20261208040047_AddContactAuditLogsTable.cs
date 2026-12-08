using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendaNexus.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContactAuditLogsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "contact_audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contact_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    contact_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    contact_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    contact_phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    processed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contact_audit_logs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_contact_audit_logs_contact_id",
                table: "contact_audit_logs",
                column: "contact_id");

            migrationBuilder.CreateIndex(
                name: "ix_contact_audit_logs_occurred_at",
                table: "contact_audit_logs",
                column: "occurred_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "contact_audit_logs");
        }
    }
}
