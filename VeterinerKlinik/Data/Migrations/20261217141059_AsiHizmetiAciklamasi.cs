using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinik.Data.Migrations
{
    /// <inheritdoc />
    public partial class AsiHizmetiAciklamasi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 2,
                column: "Aciklama",
                value: "Karma, kuduz ve diğer koruyucu aşılar; iç-dış parazit uygulaması.");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 2,
                column: "Aciklama",
                value: "Karma, kuduz, iç-dış parazit vb. aşı uygulamaları.");
        }
    }
}
