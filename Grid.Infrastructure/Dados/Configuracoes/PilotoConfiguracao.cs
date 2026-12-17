using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Grid.Infrastructure.Dados.Configuracoes;

internal sealed class PilotoConfiguracao : IEntityTypeConfiguration<Piloto>
{
    public void Configure(EntityTypeBuilder<Piloto> builder)
    {
        builder.ToTable("pilotos");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.UsuarioId).HasColumnName("usuario_id").IsRequired();
        builder.Property(p => p.Apelido).HasColumnName("apelido").HasMaxLength(40).IsRequired();
        builder.Property(p => p.ApelidoNormalizado).HasColumnName("apelido_normalizado").HasMaxLength(40).IsRequired();
        builder.Property(p => p.NomeCompleto).HasColumnName("nome_completo").HasMaxLength(120);
        builder.Property(p => p.UrlAvatar).HasColumnName("url_avatar").HasMaxLength(500);
        builder.Property(p => p.Regiao).HasColumnName("regiao").HasMaxLength(100);
        builder.Property(p => p.PontuacaoElo).HasColumnName("pontuacao_elo").IsRequired();

        builder.Property(p => p.AceitouTermoSeguranca).HasColumnName("aceitou_termo_seguranca").IsRequired();
        builder.Property(p => p.VersaoTermoSeguranca).HasColumnName("versao_termo_seguranca").HasMaxLength(20);
        builder.Property(p => p.TermoSegurancaAceitoEm).HasColumnName("termo_seguranca_aceito_em");

        builder.Property(p => p.CriadoEm).HasColumnName("criado_em").IsRequired();
        builder.Property(p => p.AtualizadoEm).HasColumnName("atualizado_em").IsRequired();

        builder.HasIndex(p => p.ApelidoNormalizado).IsUnique();
        builder.HasIndex(p => p.UsuarioId).IsUnique();

        builder.HasOne(p => p.Usuario)
            .WithOne(u => u.Piloto)
            .HasForeignKey<Piloto>(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
