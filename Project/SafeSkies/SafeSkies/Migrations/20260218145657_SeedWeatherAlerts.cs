using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SafeSkies.Migrations
{
    /// <inheritdoc />
    public partial class SeedWeatherAlerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "WeatherAlerts",
                columns: new[] { "Id", "Location", "Message", "Severity", "Timestamp" },
                values: new object[,]
                {
                    { 1, "Manila", "Heavy rainfall expected. Stay indoors.", "High", new DateTime(2026, 2, 18, 22, 56, 56, 433, DateTimeKind.Local).AddTicks(1606) },
                    { 2, "Zambales", "Strong winds near coastal areas.", "Moderate", new DateTime(2026, 2, 18, 22, 56, 56, 433, DateTimeKind.Local).AddTicks(1946) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "WeatherAlerts",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "WeatherAlerts",
                keyColumn: "Id",
                keyValue: 2);
        }
    }
}
