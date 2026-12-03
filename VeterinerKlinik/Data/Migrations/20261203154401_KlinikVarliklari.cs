using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VeterinerKlinik.Data.Migrations
{
    /// <inheritdoc />
    public partial class KlinikVarliklari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EvcilHayvanlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SahipId = table.Column<string>(type: "TEXT", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Tur = table.Column<int>(type: "INTEGER", nullable: false),
                    Irk = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Cinsiyet = table.Column<int>(type: "INTEGER", nullable: true),
                    DogumTarihi = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Kilo = table.Column<double>(type: "REAL", nullable: false),
                    FotografYolu = table.Column<string>(type: "TEXT", maxLength: 260, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvcilHayvanlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvcilHayvanlar_AspNetUsers_SahipId",
                        column: x => x.SahipId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Hizmetler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    SureDakika = table.Column<int>(type: "INTEGER", nullable: false),
                    Ucret = table.Column<double>(type: "REAL", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hizmetler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Klinikler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Adres = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                    Telefon = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    AcilisSaati = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    KapanisSaati = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    CumartesiAcik = table.Column<bool>(type: "INTEGER", nullable: false),
                    PazarAcik = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Klinikler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UzmanlikAlanlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UzmanlikAlanlari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Veterinerler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KullaniciId = table.Column<string>(type: "TEXT", nullable: false),
                    Unvan = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Biyografi = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Veterinerler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Veterinerler_AspNetUsers_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AsiKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EvcilHayvanId = table.Column<int>(type: "INTEGER", nullable: false),
                    AsiAdi = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    YapilmaTarihi = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    SonrakiDozTarihi = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Notlar = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsiKayitlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AsiKayitlari_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Randevular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EvcilHayvanId = table.Column<int>(type: "INTEGER", nullable: false),
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    HizmetId = table.Column<int>(type: "INTEGER", nullable: false),
                    BaslangicZamani = table.Column<DateTime>(type: "TEXT", nullable: false),
                    BitisZamani = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SureDakika = table.Column<int>(type: "INTEGER", nullable: false),
                    Ucret = table.Column<double>(type: "REAL", nullable: false),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    SahipNotu = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    RedNedeni = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    OlusturmaZamani = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Randevular", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Randevular_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Hizmetler_HizmetId",
                        column: x => x.HizmetId,
                        principalTable: "Hizmetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerHizmetleri",
                columns: table => new
                {
                    HizmetlerId = table.Column<int>(type: "INTEGER", nullable: false),
                    VeterinerlerId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerHizmetleri", x => new { x.HizmetlerId, x.VeterinerlerId });
                    table.ForeignKey(
                        name: "FK_VeterinerHizmetleri_Hizmetler_HizmetlerId",
                        column: x => x.HizmetlerId,
                        principalTable: "Hizmetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VeterinerHizmetleri_Veterinerler_VeterinerlerId",
                        column: x => x.VeterinerlerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerMusaitlikleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Gun = table.Column<int>(type: "INTEGER", nullable: false),
                    BaslangicSaati = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    BitisSaati = table.Column<TimeOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerMusaitlikleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VeterinerMusaitlikleri_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerUzmanliklari",
                columns: table => new
                {
                    UzmanlikAlanlariId = table.Column<int>(type: "INTEGER", nullable: false),
                    VeterinerlerId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerUzmanliklari", x => new { x.UzmanlikAlanlariId, x.VeterinerlerId });
                    table.ForeignKey(
                        name: "FK_VeterinerUzmanliklari_UzmanlikAlanlari_UzmanlikAlanlariId",
                        column: x => x.UzmanlikAlanlariId,
                        principalTable: "UzmanlikAlanlari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VeterinerUzmanliklari_Veterinerler_VeterinerlerId",
                        column: x => x.VeterinerlerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MuayeneNotlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RandevuId = table.Column<int>(type: "INTEGER", nullable: false),
                    Bulgular = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    Tedavi = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Kilo = table.Column<double>(type: "REAL", nullable: true),
                    OlusturmaZamani = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MuayeneNotlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MuayeneNotlari_Randevular_RandevuId",
                        column: x => x.RandevuId,
                        principalTable: "Randevular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Hizmetler",
                columns: new[] { "Id", "Aciklama", "Ad", "Aktif", "SureDakika", "Ucret" },
                values: new object[,]
                {
                    { 1, "Genel sağlık kontrolü ve fiziki muayene.", "Genel Muayene", true, 30, 750.0 },
                    { 2, "Karma, kuduz, iç-dış parazit vb. aşı uygulamaları.", "Aşı Uygulaması", true, 15, 500.0 },
                    { 3, "Genel anestezi altında kısırlaştırma operasyonu.", "Kısırlaştırma", true, 120, 6000.0 },
                    { 4, "Ultrasonik diş taşı temizliği ve ağız bakımı.", "Diş Taşı Temizliği", true, 60, 2500.0 },
                    { 5, "Tüy kesimi, banyo, tırnak ve kulak bakımı.", "Tıraş ve Bakım", true, 45, 900.0 },
                    { 6, "Deri ve tüy hastalıklarının teşhis ve tedavisi.", "Dermatoloji Muayenesi", true, 30, 1000.0 },
                    { 7, "Kuş, sürüngen ve kemirgenler için muayene.", "Egzotik Hayvan Muayenesi", true, 40, 1100.0 }
                });

            migrationBuilder.InsertData(
                table: "Klinikler",
                columns: new[] { "Id", "AcilisSaati", "Ad", "Adres", "CumartesiAcik", "KapanisSaati", "PazarAcik", "Telefon" },
                values: new object[] { 1, new TimeOnly(9, 0, 0), "PatiKlinik Veteriner Kliniği", "Serdivan, Sakarya", true, new TimeOnly(18, 0, 0), false, "0264 000 00 00" });

            migrationBuilder.InsertData(
                table: "UzmanlikAlanlari",
                columns: new[] { "Id", "Ad" },
                values: new object[,]
                {
                    { 1, "Küçük Hayvan Hekimliği" },
                    { 2, "Egzotik Hayvanlar" },
                    { 3, "Cerrahi" },
                    { 4, "Dermatoloji" },
                    { 5, "Diş Hekimliği" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_EvcilHayvanId",
                table: "AsiKayitlari",
                column: "EvcilHayvanId");

            migrationBuilder.CreateIndex(
                name: "IX_EvcilHayvanlar_SahipId",
                table: "EvcilHayvanlar",
                column: "SahipId");

            migrationBuilder.CreateIndex(
                name: "IX_Hizmetler_Ad",
                table: "Hizmetler",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MuayeneNotlari_RandevuId",
                table: "MuayeneNotlari",
                column: "RandevuId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_EvcilHayvanId",
                table: "Randevular",
                column: "EvcilHayvanId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_HizmetId",
                table: "Randevular",
                column: "HizmetId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_VeterinerId_BaslangicZamani",
                table: "Randevular",
                columns: new[] { "VeterinerId", "BaslangicZamani" });

            migrationBuilder.CreateIndex(
                name: "IX_UzmanlikAlanlari_Ad",
                table: "UzmanlikAlanlari",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerHizmetleri_VeterinerlerId",
                table: "VeterinerHizmetleri",
                column: "VeterinerlerId");

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_KullaniciId",
                table: "Veterinerler",
                column: "KullaniciId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerMusaitlikleri_VeterinerId_Gun",
                table: "VeterinerMusaitlikleri",
                columns: new[] { "VeterinerId", "Gun" });

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerUzmanliklari_VeterinerlerId",
                table: "VeterinerUzmanliklari",
                column: "VeterinerlerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AsiKayitlari");

            migrationBuilder.DropTable(
                name: "Klinikler");

            migrationBuilder.DropTable(
                name: "MuayeneNotlari");

            migrationBuilder.DropTable(
                name: "VeterinerHizmetleri");

            migrationBuilder.DropTable(
                name: "VeterinerMusaitlikleri");

            migrationBuilder.DropTable(
                name: "VeterinerUzmanliklari");

            migrationBuilder.DropTable(
                name: "Randevular");

            migrationBuilder.DropTable(
                name: "UzmanlikAlanlari");

            migrationBuilder.DropTable(
                name: "EvcilHayvanlar");

            migrationBuilder.DropTable(
                name: "Hizmetler");

            migrationBuilder.DropTable(
                name: "Veterinerler");
        }
    }
}
