using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace keymaster.data.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProcessedNote",
                table: "OutboxEvents",
                type: "TEXT",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RelatedId",
                table: "OutboxEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NotificationProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Scope = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ServiceId = table.Column<Guid>(type: "TEXT", nullable: true),
                    RemoteKeyId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ScopeKey = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    ReminderDays = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    NotifyOnExpiry = table.Column<bool>(type: "INTEGER", nullable: false),
                    NotifyOnRenewal = table.Column<bool>(type: "INTEGER", nullable: false),
                    NotifyOnRevocation = table.Column<bool>(type: "INTEGER", nullable: false),
                    NotifyOwner = table.Column<bool>(type: "INTEGER", nullable: false),
                    NotifySecondary = table.Column<bool>(type: "INTEGER", nullable: false),
                    NotifyServiceOwner = table.Column<bool>(type: "INTEGER", nullable: false),
                    NotifyOperations = table.Column<bool>(type: "INTEGER", nullable: false),
                    EscalationDays = table.Column<int>(type: "INTEGER", nullable: true),
                    ExtraRecipients = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    OperationsRecipients = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    ConcurrencyStamp = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotificationProfiles_RemoteKeys_RemoteKeyId",
                        column: x => x.RemoteKeyId,
                        principalTable: "RemoteKeys",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NotificationProfiles_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationProfiles_RemoteKeyId",
                table: "NotificationProfiles",
                column: "RemoteKeyId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationProfiles_ScopeKey",
                table: "NotificationProfiles",
                column: "ScopeKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationProfiles_ServiceId",
                table: "NotificationProfiles",
                column: "ServiceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotificationProfiles");

            migrationBuilder.DropColumn(
                name: "ProcessedNote",
                table: "OutboxEvents");

            migrationBuilder.DropColumn(
                name: "RelatedId",
                table: "OutboxEvents");
        }
    }
}
