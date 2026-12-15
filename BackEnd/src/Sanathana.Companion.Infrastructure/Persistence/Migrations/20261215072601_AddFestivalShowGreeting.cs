using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sanathana.Companion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFestivalShowGreeting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // True in the database, not only in the entity: every festival already in the master greets,
            // and so does one added by a SQL script that does not name the column.
            migrationBuilder.AddColumn<bool>(
                name: "ShowGreeting",
                table: "Festivals",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            // Days of offerings to ancestors: observed, not celebrated. By name, so every year's row is
            // covered; a database without them is left as it is. An administrator can switch any festival
            // either way afterwards.
            migrationBuilder.Sql("""
                UPDATE "Festivals" SET "ShowGreeting" = FALSE
                WHERE "Name" IN ('Pitru Paksha Begins', 'Mahalaya Amavasya', 'Bhishma Ashtami', 'Aadi Amavasai');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShowGreeting",
                table: "Festivals");
        }
    }
}
