using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendaNexus.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserIdToContactsAndAuditLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_contacts_is_active",
                table: "contacts");

            migrationBuilder.DropIndex(
                name: "ux_contacts_email",
                table: "contacts");

            migrationBuilder.DropIndex(
                name: "ux_contacts_phone",
                table: "contacts");

            migrationBuilder.DropIndex(
                name: "ix_contact_audit_logs_occurred_at",
                table: "contact_audit_logs");

            migrationBuilder.AddColumn<Guid>(
                name: "user_id",
                table: "contacts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "user_id",
                table: "contact_audit_logs",
                type: "uuid",
                nullable: true);

            // Atribui registros legados ao usuário administrador padrão (ou ao primeiro usuário cadastrado)
            migrationBuilder.Sql("""
                UPDATE contacts
                SET user_id = (
                    SELECT id FROM users
                    ORDER BY CASE WHEN email = 'admin@agendanexus.com' THEN 0 ELSE 1 END, created_at ASC
                    LIMIT 1
                )
                WHERE user_id IS NULL;

                UPDATE contact_audit_logs
                SET user_id = (
                    SELECT id FROM users
                    ORDER BY CASE WHEN email = 'admin@agendanexus.com' THEN 0 ELSE 1 END, created_at ASC
                    LIMIT 1
                )
                WHERE user_id IS NULL;

                DELETE FROM contacts WHERE user_id IS NULL;
                DELETE FROM contact_audit_logs WHERE user_id IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "user_id",
                table: "contacts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "user_id",
                table: "contact_audit_logs",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_contacts_user_active",
                table: "contacts",
                columns: new[] { "user_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ux_contacts_user_email",
                table: "contacts",
                columns: new[] { "user_id", "email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_contacts_user_phone",
                table: "contacts",
                columns: new[] { "user_id", "phone" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_contact_audit_logs_user_occurred_at",
                table: "contact_audit_logs",
                columns: new[] { "user_id", "occurred_at" });

            migrationBuilder.AddForeignKey(
                name: "fk_contact_audit_logs_users_user_id",
                table: "contact_audit_logs",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_contacts_users_user_id",
                table: "contacts",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_contact_audit_logs_users_user_id",
                table: "contact_audit_logs");

            migrationBuilder.DropForeignKey(
                name: "fk_contacts_users_user_id",
                table: "contacts");

            migrationBuilder.DropIndex(
                name: "ix_contacts_user_active",
                table: "contacts");

            migrationBuilder.DropIndex(
                name: "ux_contacts_user_email",
                table: "contacts");

            migrationBuilder.DropIndex(
                name: "ux_contacts_user_phone",
                table: "contacts");

            migrationBuilder.DropIndex(
                name: "ix_contact_audit_logs_user_occurred_at",
                table: "contact_audit_logs");

            migrationBuilder.DropColumn(
                name: "user_id",
                table: "contacts");

            migrationBuilder.DropColumn(
                name: "user_id",
                table: "contact_audit_logs");

            migrationBuilder.CreateIndex(
                name: "ix_contacts_is_active",
                table: "contacts",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ux_contacts_email",
                table: "contacts",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_contacts_phone",
                table: "contacts",
                column: "phone",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_contact_audit_logs_occurred_at",
                table: "contact_audit_logs",
                column: "occurred_at");
        }
    }
}
