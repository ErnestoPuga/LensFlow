using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LensFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SalesCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SalesCatalogItems",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceCatalogId = table.Column<int>(type: "int", nullable: false),
                    OriginalCategory = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SelectionComplete = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LensType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Material = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BrandLine = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SubBrand = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Product = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Treatment = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SalePriceBeforeTax = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    TaxRatePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    SalePriceWithTax = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitNote = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SourcePage = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesCatalogItems", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SalesCatalogItems_BrandLine",
                schema: "sales",
                table: "SalesCatalogItems",
                column: "BrandLine");

            migrationBuilder.CreateIndex(
                name: "IX_SalesCatalogItems_LensType",
                schema: "sales",
                table: "SalesCatalogItems",
                column: "LensType");

            migrationBuilder.CreateIndex(
                name: "IX_SalesCatalogItems_Material",
                schema: "sales",
                table: "SalesCatalogItems",
                column: "Material");

            migrationBuilder.CreateIndex(
                name: "IX_SalesCatalogItems_Product",
                schema: "sales",
                table: "SalesCatalogItems",
                column: "Product");

            migrationBuilder.CreateIndex(
                name: "IX_SalesCatalogItems_SourceCatalogId",
                schema: "sales",
                table: "SalesCatalogItems",
                column: "SourceCatalogId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesCatalogItems_SubBrand",
                schema: "sales",
                table: "SalesCatalogItems",
                column: "SubBrand");

            migrationBuilder.CreateIndex(
                name: "IX_SalesCatalogItems_Treatment",
                schema: "sales",
                table: "SalesCatalogItems",
                column: "Treatment");

            migrationBuilder.CreateIndex(
                name: "IX_SalesCatalogItems_Type",
                schema: "sales",
                table: "SalesCatalogItems",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "IX_SalesCatalogItems_Type_LensType_Material",
                schema: "sales",
                table: "SalesCatalogItems",
                columns: new[] { "Type", "LensType", "Material" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesCatalogItems",
                schema: "sales");
        }
    }
}
