using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Samaipata.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBusquedasRegistradas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BusquedasRegistradas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Termino = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TotalResultados = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusquedasRegistradas", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BusquedasRegistradas_CreatedAt",
                table: "BusquedasRegistradas",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_BusquedasRegistradas_Termino",
                table: "BusquedasRegistradas",
                column: "Termino");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BusquedasRegistradas");
        }
    }
}
