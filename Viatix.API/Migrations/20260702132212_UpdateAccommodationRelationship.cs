using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Viatix.API.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAccommodationRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSelected",
                table: "Accommodations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TripId",
                table: "Accommodations",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Accommodations",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DeepLinkUrl", "ImageUrl", "IsSelected", "Location", "Name", "TripId" },
                values: new object[] { "https://www.airbnb.com", "https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?w=500", true, "Miami", "Loft Moderno Downtown", 1 });

            migrationBuilder.UpdateData(
                table: "Accommodations",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "ImageUrl", "IsSelected", "Location", "TripId" },
                values: new object[] { "https://images.unsplash.com/photo-1520250497591-112f2f40a3f4?w=500", false, "Miami Beach", 1 });

            migrationBuilder.UpdateData(
                table: "Accommodations",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "ImageUrl", "IsSelected", "Location", "Name", "TripId" },
                values: new object[] { "https://images.unsplash.com/photo-1540555700478-4be289fbecef?w=500", false, "Key Biscayne", "Villa Resort Playa", 1 });

            migrationBuilder.InsertData(
                table: "Trips",
                columns: new[] { "Id", "Destination", "EndDate", "StartDate", "Status" },
                values: new object[] { 1, "Miami, USA", new DateTime(2026, 5, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 5, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), "Planificado" });

            migrationBuilder.InsertData(
                table: "Expenses",
                columns: new[] { "Id", "Amount", "Date", "Description", "PaidBy", "TripId" },
                values: new object[,]
                {
                    { 1, 450.00m, new DateTime(2026, 5, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), "Vuelo BOG -> MIA (Sarah)", "Sarah M.", 1 },
                    { 2, 480.00m, new DateTime(2026, 5, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), "Depósito Airbnb", "John D.", 1 },
                    { 3, 180.00m, new DateTime(2026, 5, 17, 0, 0, 0, 0, DateTimeKind.Unspecified), "Cena Grupal - La Piccola", "Sarah M.", 1 },
                    { 4, 280.00m, new DateTime(2026, 5, 18, 0, 0, 0, 0, DateTimeKind.Unspecified), "Renta de Auto (Hertz)", "Emma L.", 1 }
                });

            migrationBuilder.InsertData(
                table: "Transports",
                columns: new[] { "Id", "DepartureTime", "Price", "Provider", "TripId", "Type" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 5, 15, 8, 30, 0, 0, DateTimeKind.Unspecified), 450.00m, "Avianca", 1, "Avión (BOG -> MIA)" },
                    { 2, new DateTime(2026, 5, 18, 14, 0, 0, 0, DateTimeKind.Unspecified), 35.00m, "Greyhound", 1, "Bus (Miami -> Orlando)" },
                    { 3, new DateTime(2026, 5, 20, 17, 0, 0, 0, DateTimeKind.Unspecified), 280.00m, "Hertz", 1, "Auto (Aeropuerto Orlando)" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accommodations_TripId",
                table: "Accommodations",
                column: "TripId");

            migrationBuilder.AddForeignKey(
                name: "FK_Accommodations_Trips_TripId",
                table: "Accommodations",
                column: "TripId",
                principalTable: "Trips",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accommodations_Trips_TripId",
                table: "Accommodations");

            migrationBuilder.DropIndex(
                name: "IX_Accommodations_TripId",
                table: "Accommodations");

            migrationBuilder.DeleteData(
                table: "Expenses",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Expenses",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Expenses",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Expenses",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Transports",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Transports",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Transports",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Trips",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DropColumn(
                name: "IsSelected",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "TripId",
                table: "Accommodations");

            migrationBuilder.UpdateData(
                table: "Accommodations",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DeepLinkUrl", "ImageUrl", "Location", "Name" },
                values: new object[] { "https://www.booking.com", "https://via.placeholder.com/150", "Quito", "Hotel Quito Elegante" });

            migrationBuilder.UpdateData(
                table: "Accommodations",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "ImageUrl", "Location" },
                values: new object[] { "https://via.placeholder.com/150", "Cuenca" });

            migrationBuilder.UpdateData(
                table: "Accommodations",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "ImageUrl", "Location", "Name" },
                values: new object[] { "https://via.placeholder.com/150", "Galápagos", "Viatix Resort" });
        }
    }
}
