using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Sanathana.Companion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdPlacementsBySlot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Ads move from "one row per form" to "one row per place in the app". The old rows
            // carry nothing worth keeping (no real ad unit was ever set and ads were switched
            // off), so they go before the column they hang on is dropped, and the five places
            // below take their place with their ad units blank.
            migrationBuilder.Sql("DELETE FROM \"AdPlacements\";");

            // IF EXISTS: an earlier dev database lost constraints and indexes it should have had,
            // and a missing one must not stop the app from starting.
            migrationBuilder.Sql("ALTER TABLE \"AdPlacements\" DROP CONSTRAINT IF EXISTS \"FK_AdPlacements_MenuModules_MenuModuleId\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"UX_AdPlacements_MenuModuleId\";");

            migrationBuilder.DropColumn(
                name: "MenuModuleId",
                table: "AdPlacements");

            migrationBuilder.AddColumn<string>(
                name: "SlotCode",
                table: "AdPlacements",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.InsertData(
                table: "AdPlacements",
                columns: new[] { "Id", "AdFormatId", "AndroidAdUnitId", "CreatedBy", "CreatedDate", "IosAdUnitId", "IsEnabled", "ModifiedBy", "ModifiedDate", "SlotCode" },
                values: new object[,]
                {
                    { new Guid("a1a1a1a1-0003-0003-0003-000000000001"), new Guid("a1a1a1a1-0001-0001-0001-000000000006"), null, "system", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "appLaunch" },
                    { new Guid("a1a1a1a1-0003-0003-0003-000000000002"), new Guid("a1a1a1a1-0001-0001-0001-000000000001"), null, "system", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "homeFeed" },
                    { new Guid("a1a1a1a1-0003-0003-0003-000000000003"), new Guid("a1a1a1a1-0001-0001-0001-000000000001"), null, "system", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "sadhanaComplete" },
                    { new Guid("a1a1a1a1-0003-0003-0003-000000000004"), new Guid("a1a1a1a1-0001-0001-0001-000000000001"), null, "system", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "sadhanaList" },
                    { new Guid("a1a1a1a1-0003-0003-0003-000000000005"), new Guid("a1a1a1a1-0001-0001-0001-000000000001"), null, "system", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "calendar" }
                });

            migrationBuilder.CreateIndex(
                name: "UX_AdPlacements_SlotCode",
                table: "AdPlacements",
                column: "SlotCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_AdPlacements_SlotCode",
                table: "AdPlacements");

            migrationBuilder.DeleteData(
                table: "AdPlacements",
                keyColumn: "Id",
                keyValue: new Guid("a1a1a1a1-0003-0003-0003-000000000001"));

            migrationBuilder.DeleteData(
                table: "AdPlacements",
                keyColumn: "Id",
                keyValue: new Guid("a1a1a1a1-0003-0003-0003-000000000002"));

            migrationBuilder.DeleteData(
                table: "AdPlacements",
                keyColumn: "Id",
                keyValue: new Guid("a1a1a1a1-0003-0003-0003-000000000003"));

            migrationBuilder.DeleteData(
                table: "AdPlacements",
                keyColumn: "Id",
                keyValue: new Guid("a1a1a1a1-0003-0003-0003-000000000004"));

            migrationBuilder.DeleteData(
                table: "AdPlacements",
                keyColumn: "Id",
                keyValue: new Guid("a1a1a1a1-0003-0003-0003-000000000005"));

            // A per-form row needs a real form; the per-place rows cannot become one.
            migrationBuilder.Sql("DELETE FROM \"AdPlacements\";");

            migrationBuilder.DropColumn(
                name: "SlotCode",
                table: "AdPlacements");

            migrationBuilder.AddColumn<Guid>(
                name: "MenuModuleId",
                table: "AdPlacements",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "UX_AdPlacements_MenuModuleId",
                table: "AdPlacements",
                column: "MenuModuleId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AdPlacements_MenuModules_MenuModuleId",
                table: "AdPlacements",
                column: "MenuModuleId",
                principalTable: "MenuModules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
