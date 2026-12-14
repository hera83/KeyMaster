using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace keymaster.data.Migrations
{
    /// <inheritdoc />
    public partial class AddMcpMonitoring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "McpCatalogSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ServiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DiscoveredAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Hash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    ToolCount = table.Column<int>(type: "INTEGER", nullable: false),
                    PromptCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ResourceCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ProtocolVersion = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    ServerName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    ServerVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    CatalogJson = table.Column<string>(type: "TEXT", maxLength: 1048576, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_McpCatalogSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_McpCatalogSnapshots_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "McpToolTests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ServiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ToolName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ArgumentsJson = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: false),
                    ExpectedText = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    ApprovedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ApprovedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastRunAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastStatus = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    LastReason = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    LastMessage = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    LastDurationMs = table.Column<long>(type: "INTEGER", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_McpToolTests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_McpToolTests_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "McpCatalogChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ServiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SnapshotId = table.Column<Guid>(type: "TEXT", nullable: true),
                    PreviousSnapshotId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DetectedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ItemKind = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ItemName = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    ChangeKind = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Severity = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_McpCatalogChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_McpCatalogChanges_McpCatalogSnapshots_SnapshotId",
                        column: x => x.SnapshotId,
                        principalTable: "McpCatalogSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_McpCatalogChanges_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_McpCatalogChanges_ServiceId_DetectedAt",
                table: "McpCatalogChanges",
                columns: new[] { "ServiceId", "DetectedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_McpCatalogChanges_SnapshotId",
                table: "McpCatalogChanges",
                column: "SnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_McpCatalogSnapshots_ServiceId_DiscoveredAt",
                table: "McpCatalogSnapshots",
                columns: new[] { "ServiceId", "DiscoveredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_McpToolTests_ServiceId_ToolName",
                table: "McpToolTests",
                columns: new[] { "ServiceId", "ToolName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "McpCatalogChanges");

            migrationBuilder.DropTable(
                name: "McpToolTests");

            migrationBuilder.DropTable(
                name: "McpCatalogSnapshots");
        }
    }
}
