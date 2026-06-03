using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sente.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "fin_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreditLimit = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fin_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "fin_settlements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ContractorEmail = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    WzDocumentId = table.Column<Guid>(type: "TEXT", nullable: false),
                    WzDocumentNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fin_settlements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wh_wz_documents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Number = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    IssueDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    ContractorEmail = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wh_wz_documents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wh_wz_line_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    WzDocumentId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wh_wz_line_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wh_wz_line_items_wh_wz_documents_WzDocumentId",
                        column: x => x.WzDocumentId,
                        principalTable: "wh_wz_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_wh_wz_documents_Number",
                table: "wh_wz_documents",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wh_wz_line_items_WzDocumentId",
                table: "wh_wz_line_items",
                column: "WzDocumentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fin_settings");

            migrationBuilder.DropTable(
                name: "fin_settlements");

            migrationBuilder.DropTable(
                name: "wh_wz_line_items");

            migrationBuilder.DropTable(
                name: "wh_wz_documents");
        }
    }
}
