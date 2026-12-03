using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DichVuTheoDoi.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BuuGuis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaVanDon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NguoiGui = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NguoiNhan = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DiaDiemHienTai = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    TrangThai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ThoiGianTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ThoiGianCapNhat = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BuuGuis", x => x.Id);
                    table.UniqueConstraint("AK_BuuGuis_MaVanDon", x => x.MaVanDon);
                });

            migrationBuilder.CreateTable(
                name: "LichSuBuuGuis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaVanDon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DiaDiem = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    TrangThai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ThoiGian = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    GhiChu = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuBuuGuis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LichSuBuuGuis_BuuGuis_MaVanDon",
                        column: x => x.MaVanDon,
                        principalTable: "BuuGuis",
                        principalColumn: "MaVanDon",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BuuGuis_MaVanDon",
                table: "BuuGuis",
                column: "MaVanDon",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LichSuBuuGuis_MaVanDon",
                table: "LichSuBuuGuis",
                column: "MaVanDon");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LichSuBuuGuis");

            migrationBuilder.DropTable(
                name: "BuuGuis");
        }
    }
}
