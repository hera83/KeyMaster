using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace keymaster.data.Migrations
{
    /// <inheritdoc />
    public partial class AddKeysAndConsumers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Consumers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false, collation: "NOCASE"),
                    Type = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    OwnerName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    PrimaryEmail = table.Column<string>(type: "TEXT", maxLength: 254, nullable: true),
                    SecondaryEmail = table.Column<string>(type: "TEXT", maxLength: 254, nullable: true),
                    Purpose = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Consumers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KeyMetadataEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ServiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RemoteKeyId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ConsumerId = table.Column<Guid>(type: "TEXT", nullable: true),
                    OwnerEmail = table.Column<string>(type: "TEXT", maxLength: 254, nullable: true),
                    SecondaryEmail = table.Column<string>(type: "TEXT", maxLength: 254, nullable: true),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    IsSystemKey = table.Column<bool>(type: "INTEGER", nullable: false),
                    PendingOperation = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    PendingName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    PendingSince = table.Column<DateTime>(type: "TEXT", nullable: true),
                    OutcomeNote = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KeyMetadataEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KeyMetadataEntries_Consumers_ConsumerId",
                        column: x => x.ConsumerId,
                        principalTable: "Consumers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_KeyMetadataEntries_RemoteKeys_RemoteKeyId",
                        column: x => x.RemoteKeyId,
                        principalTable: "RemoteKeys",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KeyMetadataEntries_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Consumers_Name",
                table: "Consumers",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KeyMetadataEntries_ConsumerId",
                table: "KeyMetadataEntries",
                column: "ConsumerId");

            migrationBuilder.CreateIndex(
                name: "IX_KeyMetadataEntries_RemoteKeyId",
                table: "KeyMetadataEntries",
                column: "RemoteKeyId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KeyMetadataEntries_ServiceId_PendingOperation",
                table: "KeyMetadataEntries",
                columns: new[] { "ServiceId", "PendingOperation" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KeyMetadataEntries");

            migrationBuilder.DropTable(
                name: "Consumers");
        }
    }
}
