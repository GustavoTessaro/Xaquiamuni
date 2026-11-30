using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xaquiamuni.Infraestrutura.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class RastrearCorrecaoEstoqueVendaExterna : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ItensVendaExterna_VendaId_VarianteId",
                table: "ItensVendaExterna");

            migrationBuilder.DropIndex(
                name: "IX_BaixasVendaExterna_ItemId_LoteId",
                table: "BaixasVendaExterna");

            migrationBuilder.AddColumn<bool>(
                name: "Vigente",
                table: "ItensVendaExterna",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "Ordem",
                table: "BaixasVendaExterna",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevisaoId",
                table: "BaixasVendaExterna",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RecomposicoesVendaExterna",
                columns: table => new
                {
                    MovimentoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VendaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaixaOrigemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantidade = table.Column<int>(type: "int", nullable: false),
                    AutorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RegistradaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecomposicoesVendaExterna", x => x.MovimentoId);
                    table.CheckConstraint("CK_RecomposicoesVendaExterna_Quantidade", "[Quantidade] > 0");
                    table.ForeignKey(
                        name: "FK_RecomposicoesVendaExterna_BaixasVendaExterna_BaixaOrigemId",
                        column: x => x.BaixaOrigemId,
                        principalTable: "BaixasVendaExterna",
                        principalColumn: "MovimentoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecomposicoesVendaExterna_ItensVendaExterna_ItemId",
                        column: x => x.ItemId,
                        principalTable: "ItensVendaExterna",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecomposicoesVendaExterna_LotesProdutoAcabado_LoteId",
                        column: x => x.LoteId,
                        principalTable: "LotesProdutoAcabado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecomposicoesVendaExterna_MovimentosProdutoAcabado_MovimentoId",
                        column: x => x.MovimentoId,
                        principalTable: "MovimentosProdutoAcabado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecomposicoesVendaExterna_RevisoesVendaExterna_RevisaoId",
                        column: x => x.RevisaoId,
                        principalTable: "RevisoesVendaExterna",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecomposicoesVendaExterna_VendasExternas_VendaId",
                        column: x => x.VendaId,
                        principalTable: "VendasExternas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ItensVendaExterna_VendaId_VarianteId",
                table: "ItensVendaExterna",
                columns: new[] { "VendaId", "VarianteId" },
                unique: true,
                filter: "[Vigente] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_BaixasVendaExterna_ItemId_LoteId",
                table: "BaixasVendaExterna",
                columns: new[] { "ItemId", "LoteId" });

            migrationBuilder.CreateIndex(
                name: "IX_BaixasVendaExterna_RevisaoId",
                table: "BaixasVendaExterna",
                column: "RevisaoId");

            migrationBuilder.CreateIndex(
                name: "IX_RecomposicoesVendaExterna_BaixaOrigemId_RevisaoId",
                table: "RecomposicoesVendaExterna",
                columns: new[] { "BaixaOrigemId", "RevisaoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecomposicoesVendaExterna_ItemId",
                table: "RecomposicoesVendaExterna",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_RecomposicoesVendaExterna_LoteId",
                table: "RecomposicoesVendaExterna",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_RecomposicoesVendaExterna_RevisaoId",
                table: "RecomposicoesVendaExterna",
                column: "RevisaoId");

            migrationBuilder.CreateIndex(
                name: "IX_RecomposicoesVendaExterna_VendaId",
                table: "RecomposicoesVendaExterna",
                column: "VendaId");

            migrationBuilder.AddForeignKey(
                name: "FK_BaixasVendaExterna_RevisoesVendaExterna_RevisaoId",
                table: "BaixasVendaExterna",
                column: "RevisaoId",
                principalTable: "RevisoesVendaExterna",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BaixasVendaExterna_RevisoesVendaExterna_RevisaoId",
                table: "BaixasVendaExterna");

            migrationBuilder.DropTable(
                name: "RecomposicoesVendaExterna");

            migrationBuilder.DropIndex(
                name: "IX_ItensVendaExterna_VendaId_VarianteId",
                table: "ItensVendaExterna");

            migrationBuilder.DropIndex(
                name: "IX_BaixasVendaExterna_ItemId_LoteId",
                table: "BaixasVendaExterna");

            migrationBuilder.DropIndex(
                name: "IX_BaixasVendaExterna_RevisaoId",
                table: "BaixasVendaExterna");

            migrationBuilder.DropColumn(
                name: "Vigente",
                table: "ItensVendaExterna");

            migrationBuilder.DropColumn(
                name: "Ordem",
                table: "BaixasVendaExterna");

            migrationBuilder.DropColumn(
                name: "RevisaoId",
                table: "BaixasVendaExterna");

            migrationBuilder.CreateIndex(
                name: "IX_ItensVendaExterna_VendaId_VarianteId",
                table: "ItensVendaExterna",
                columns: new[] { "VendaId", "VarianteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BaixasVendaExterna_ItemId_LoteId",
                table: "BaixasVendaExterna",
                columns: new[] { "ItemId", "LoteId" },
                unique: true);
        }
    }
}
