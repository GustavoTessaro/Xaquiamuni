using Microsoft.EntityFrameworkCore;
using Xaquiamuni.Dominio.Entidades;
using Xaquiamuni.Dominio.Estoque;

namespace Xaquiamuni.Infraestrutura.Persistencia;

internal static class VendaExternaMapping
{
    public static void MapearVendasExternas(this ModelBuilder model)
    {
        model.Entity<VendaExterna>(v =>
        {
            v.ToTable("VendasExternas", t => t.HasCheckConstraint("CK_VendasExternas_Total", "[TotalCentavos] > 0"));
            v.Property(x => x.Canal).HasConversion<string>().HasMaxLength(12);
            v.Property(x => x.Situacao).HasConversion<string>().HasMaxLength(12);
            v.Property(x => x.Comprador).HasMaxLength(160);
            v.Property(x => x.DescricaoCanal).HasMaxLength(100);
            v.Property(x => x.MotivoCancelamento).HasMaxLength(500);
            v.Property(x => x.Versao).IsConcurrencyToken();
            v.HasIndex(x => new { x.DataVenda, x.Id });
            v.HasMany(x => x.Itens).WithOne().HasForeignKey("VendaId").IsRequired().OnDelete(DeleteBehavior.Restrict);
            v.HasMany(x => x.Recebimentos).WithOne().HasForeignKey(r => r.VendaId).OnDelete(DeleteBehavior.Restrict);
            v.HasMany(x => x.Correcoes).WithOne().HasForeignKey(r => r.VendaId).OnDelete(DeleteBehavior.Restrict);
            v.HasMany(x => x.Devolucoes).WithOne().HasForeignKey(r => r.VendaId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ItemVendaExterna>(i =>
        {
            i.ToTable("ItensVendaExterna", t => t.HasCheckConstraint("CK_ItensVendaExterna_Valores",
                "[Quantidade] > 0 AND [PrecoUnitarioCentavos] >= 0 AND [DescontoCentavos] >= 0 AND [SubtotalCentavos] >= 0"));
            i.Property(x => x.NomeProduto).HasMaxLength(Produto.NomeMaxLength);
            i.Property(x => x.NomeVariante).HasMaxLength(ProdutoVariante.IdentificacaoMaxLength);
            i.Property(x => x.Vigente).HasDefaultValue(true);
            i.HasIndex("VendaId", nameof(ItemVendaExterna.VarianteId)).IsUnique().HasFilter("[Vigente] = 1");
            i.HasOne<Produto>().WithMany().HasForeignKey(x => x.ProdutoId).OnDelete(DeleteBehavior.Restrict);
            i.HasOne<ProdutoVariante>().WithMany().HasForeignKey(x => x.VarianteId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<RecebimentoVendaExterna>(r =>
        {
            r.ToTable("RecebimentosVendaExterna", t => t.HasCheckConstraint("CK_RecebimentosVendaExterna_Valor", "[ValorCentavos] > 0"));
            r.Property(x => x.Meio).HasConversion<string>().HasMaxLength(12);
            r.HasIndex(x => new { x.ResponsavelId, x.Chave }).IsUnique();
        });
        model.Entity<BaixaVendaExterna>(b =>
        {
            b.ToTable("BaixasVendaExterna", t => t.HasCheckConstraint("CK_BaixasVendaExterna_Quantidade", "[Quantidade] > 0"));
            b.HasKey(x => x.MovimentoId);
            b.HasOne<ItemVendaExterna>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<LoteProdutoAcabado>().WithMany().HasForeignKey(x => x.LoteId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<MovimentoProdutoAcabado>().WithMany().HasForeignKey(x => x.MovimentoId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<MovimentoProdutoAcabado>().WithMany().HasForeignKey(x => x.MovimentoCancelamentoId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.ItemId, x.LoteId });
            b.HasOne<RevisaoVendaExterna>().WithMany().HasForeignKey(x => x.RevisaoId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => x.MovimentoCancelamentoId).IsUnique().HasFilter("[MovimentoCancelamentoId] IS NOT NULL");
        });
        model.Entity<CorrecaoRecebimentoVendaExterna>(r =>
        {
            r.ToTable("CorrecoesRecebimentoVendaExterna", t => t.HasCheckConstraint(
                "CK_CorrecoesRecebimentoVendaExterna_Substituto", "[SubstitutoId] IS NULL OR [SubstitutoId] <> [RecebimentoId]"));
            r.HasKey(x => x.RecebimentoId);
            r.HasIndex(x => x.SubstitutoId).IsUnique().HasFilter("[SubstitutoId] IS NOT NULL");
            r.HasIndex(x => x.RevisaoId).IsUnique();
            r.HasOne<RecebimentoVendaExterna>().WithMany().HasForeignKey(x => new { x.VendaId, Id = x.RecebimentoId })
                .HasPrincipalKey(x => new { x.VendaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<RecebimentoVendaExterna>().WithMany().HasForeignKey(x => new { x.VendaId, Id = x.SubstitutoId })
                .HasPrincipalKey(x => new { x.VendaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<RevisaoVendaExterna>().WithMany().HasForeignKey(x => x.RevisaoId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<DevolucaoVendaExterna>(r =>
        {
            r.ToTable("DevolucoesVendaExterna", t => t.HasCheckConstraint("CK_DevolucoesVendaExterna_Valor", "[ValorCentavos] > 0"));
            r.HasKey(x => x.Id);
            r.HasIndex(x => x.RevisaoId).IsUnique();
            r.Property(x => x.Meio).HasConversion<string>().HasMaxLength(12);
            r.Property(x => x.Referencia).HasMaxLength(120);
            r.HasOne<RecebimentoVendaExterna>().WithMany().HasForeignKey(x => new { x.VendaId, Id = x.RecebimentoId })
                .HasPrincipalKey(x => new { x.VendaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<RevisaoVendaExterna>().WithMany().HasForeignKey(x => x.RevisaoId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<RevisaoVendaExterna>(r =>
        {
            r.ToTable("RevisoesVendaExterna", t => t.HasCheckConstraint("CK_RevisoesVendaExterna_Numero", "[Numero] > 0"));
            r.HasKey(x => x.Id);
            r.HasIndex(x => new { x.VendaId, x.Numero }).IsUnique();
            r.Property(x => x.Tipo).HasMaxLength(24);
            r.Property(x => x.Motivo).HasMaxLength(500);
            r.HasOne<VendaExterna>().WithMany().HasForeignKey(x => x.VendaId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<RecomposicaoVendaExterna>(r =>
        {
            r.ToTable("RecomposicoesVendaExterna", t => t.HasCheckConstraint(
                "CK_RecomposicoesVendaExterna_Quantidade", "[Quantidade] > 0"));
            r.HasKey(x => x.MovimentoId);
            r.HasIndex(x => new { x.BaixaOrigemId, x.RevisaoId }).IsUnique();
            r.HasOne<VendaExterna>().WithMany().HasForeignKey(x => x.VendaId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<ItemVendaExterna>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<LoteProdutoAcabado>().WithMany().HasForeignKey(x => x.LoteId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<RevisaoVendaExterna>().WithMany().HasForeignKey(x => x.RevisaoId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<BaixaVendaExterna>().WithMany().HasForeignKey(x => x.BaixaOrigemId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<MovimentoProdutoAcabado>().WithMany().HasForeignKey(x => x.MovimentoId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<OperacaoVendaExterna>(o =>
        {
            o.ToTable("OperacoesVendaExterna");
            o.HasKey(x => new { x.ResponsavelId, x.Chave });
            o.Property(x => x.Tipo).HasMaxLength(12);
            o.Property(x => x.Fingerprint).HasMaxLength(64).IsFixedLength();
            o.Property(x => x.Resultado).HasMaxLength(1024);
            o.HasOne<VendaExterna>().WithMany().HasForeignKey(x => x.VendaId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
