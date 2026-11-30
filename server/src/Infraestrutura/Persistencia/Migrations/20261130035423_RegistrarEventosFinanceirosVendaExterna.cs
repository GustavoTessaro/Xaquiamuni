using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xaquiamuni.Infraestrutura.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class RegistrarEventosFinanceirosVendaExterna : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RecebimentosVendaExterna_VendaId",
                table: "RecebimentosVendaExterna");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ObrigacaoDesdeUtc",
                table: "VendasExternas",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_RecebimentosVendaExterna_VendaId_Id",
                table: "RecebimentosVendaExterna",
                columns: new[] { "VendaId", "Id" });

            migrationBuilder.CreateTable(
                name: "CorrecoesRecebimentoVendaExterna",
                columns: table => new
                {
                    RecebimentoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VendaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubstitutoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RevisaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CorrecoesRecebimentoVendaExterna", x => x.RecebimentoId);
                    table.CheckConstraint("CK_CorrecoesRecebimentoVendaExterna_Substituto", "[SubstitutoId] IS NULL OR [SubstitutoId] <> [RecebimentoId]");
                    table.ForeignKey(
                        name: "FK_CorrecoesRecebimentoVendaExterna_RecebimentosVendaExterna_VendaId_RecebimentoId",
                        columns: x => new { x.VendaId, x.RecebimentoId },
                        principalTable: "RecebimentosVendaExterna",
                        principalColumns: new[] { "VendaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorrecoesRecebimentoVendaExterna_RecebimentosVendaExterna_VendaId_SubstitutoId",
                        columns: x => new { x.VendaId, x.SubstitutoId },
                        principalTable: "RecebimentosVendaExterna",
                        principalColumns: new[] { "VendaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorrecoesRecebimentoVendaExterna_RevisoesVendaExterna_RevisaoId",
                        column: x => x.RevisaoId,
                        principalTable: "RevisoesVendaExterna",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorrecoesRecebimentoVendaExterna_VendasExternas_VendaId",
                        column: x => x.VendaId,
                        principalTable: "VendasExternas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DevolucoesVendaExterna",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VendaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ValorCentavos = table.Column<long>(type: "bigint", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Meio = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    RecebimentoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Referencia = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    RevisaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DevolucoesVendaExterna", x => x.Id);
                    table.CheckConstraint("CK_DevolucoesVendaExterna_Valor", "[ValorCentavos] > 0");
                    table.ForeignKey(
                        name: "FK_DevolucoesVendaExterna_RecebimentosVendaExterna_VendaId_RecebimentoId",
                        columns: x => new { x.VendaId, x.RecebimentoId },
                        principalTable: "RecebimentosVendaExterna",
                        principalColumns: new[] { "VendaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DevolucoesVendaExterna_RevisoesVendaExterna_RevisaoId",
                        column: x => x.RevisaoId,
                        principalTable: "RevisoesVendaExterna",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DevolucoesVendaExterna_VendasExternas_VendaId",
                        column: x => x.VendaId,
                        principalTable: "VendasExternas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CorrecoesRecebimentoVendaExterna_RevisaoId",
                table: "CorrecoesRecebimentoVendaExterna",
                column: "RevisaoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CorrecoesRecebimentoVendaExterna_SubstitutoId",
                table: "CorrecoesRecebimentoVendaExterna",
                column: "SubstitutoId",
                unique: true,
                filter: "[SubstitutoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CorrecoesRecebimentoVendaExterna_VendaId_RecebimentoId",
                table: "CorrecoesRecebimentoVendaExterna",
                columns: new[] { "VendaId", "RecebimentoId" });

            migrationBuilder.CreateIndex(
                name: "IX_CorrecoesRecebimentoVendaExterna_VendaId_SubstitutoId",
                table: "CorrecoesRecebimentoVendaExterna",
                columns: new[] { "VendaId", "SubstitutoId" });

            migrationBuilder.CreateIndex(
                name: "IX_DevolucoesVendaExterna_RevisaoId",
                table: "DevolucoesVendaExterna",
                column: "RevisaoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DevolucoesVendaExterna_VendaId_RecebimentoId",
                table: "DevolucoesVendaExterna",
                columns: new[] { "VendaId", "RecebimentoId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CorrecoesRecebimentoVendaExterna");

            migrationBuilder.DropTable(
                name: "DevolucoesVendaExterna");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_RecebimentosVendaExterna_VendaId_Id",
                table: "RecebimentosVendaExterna");

            migrationBuilder.DropColumn(
                name: "ObrigacaoDesdeUtc",
                table: "VendasExternas");

            migrationBuilder.CreateIndex(
                name: "IX_RecebimentosVendaExterna_VendaId",
                table: "RecebimentosVendaExterna",
                column: "VendaId");
        }
    }
}
