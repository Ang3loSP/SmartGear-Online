using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartGear_Online.Migrations
{
    /// <inheritdoc />
    public partial class MatchMockupProductCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Update existing products to match mockup pricing and image paths
            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 1,
                columns: new[] { "ImageUrl", "Price" },
                values: new object[] { "/images/products/jersey1.svg", 899.99m });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 2,
                columns: new[] { "ImageUrl", "ProductName", "Price" },
                values: new object[] { "/images/products/shoe1.svg", "Adidas Soccer Shoe Pro", 1299.99m });

            // Insert new products from the mockup catalog
            migrationBuilder.InsertData(
                table: "Products",
                columns: new[]
                {
                    "ProductId", "Category", "CreatedDate", "Description", "ImageUrl",
                    "IsActive", "Price", "ProductName", "QuantityInStock", "ReorderLevel", "UpdatedDate"
                },
                values: new object[,]
                {
                    {
                        3, "Jerseys",
                        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                        "Pro match-grade jersey with sublimation-ready vector artwork and athletic sash trim.",
                        "/images/products/jersey2.svg",
                        true, 899.99m, "AeroStrike Pro Jersey '26", 40, 8,
                        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                    },
                    {
                        4, "Gear",
                        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                        "Club training gear set with optional crest embroidery and squad numbering.",
                        "/images/products/gear1.svg",
                        true, 599.99m, "Sports Training Gear Set", 25, 5,
                        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                    },
                    {
                        5, "Hats",
                        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                        "Structured team cap with embroidered club crest, pro fit.",
                        "/images/products/hat1.svg",
                        true, 249.99m, "Team Performance Cap", 60, 12,
                        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                    },
                    {
                        6, "Shoes",
                        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                        "Lightweight pro training shoes with breathable upper and grip sole.",
                        "/images/products/shoe2.svg",
                        true, 799.99m, "Pro Training Shoes", 30, 6,
                        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                    }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revert updated products to original values
            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 1,
                columns: new[] { "ImageUrl", "Price" },
                values: new object[] { "/images/products/jersey1.jpg", 89.99m });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 2,
                columns: new[] { "ImageUrl", "ProductName", "Price" },
                values: new object[] { "/images/products/shoe1.jpg", "Adidas Soccer Shoe", 129.99m });

            // Remove inserted products
            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 6);
        }
    }
}
