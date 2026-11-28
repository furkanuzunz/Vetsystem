using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vetsystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HayvanSahipleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Soyad = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Eposta = table.Column<string>(type: "TEXT", maxLength: 254, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HayvanSahipleri", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EvcilHayvanlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Tur = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Irk = table.Column<string>(type: "TEXT", maxLength: 80, nullable: true),
                    DogumTarihi = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Kilo = table.Column<double>(type: "REAL", nullable: false),
                    HayvanSahibiId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvcilHayvanlar", x => x.Id);
                    table.CheckConstraint("CK_EvcilHayvanlar_Kilo", "\"Kilo\" >= 0.01 AND \"Kilo\" <= 1000");
                    table.ForeignKey(
                        name: "FK_EvcilHayvanlar_HayvanSahipleri_HayvanSahibiId",
                        column: x => x.HayvanSahibiId,
                        principalTable: "HayvanSahipleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EvcilHayvanlar_HayvanSahibiId",
                table: "EvcilHayvanlar",
                column: "HayvanSahibiId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EvcilHayvanlar");

            migrationBuilder.DropTable(
                name: "HayvanSahipleri");
        }
    }
}
