using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Grid.Infrastructure.Dados.Configuracoes;

internal sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuarios");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Id).HasColumnName("id");
        builder.Property(u => u.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
        builder.Property(u => u.EmailNormalizado).HasColumnName("email_normalizado").HasMaxLength(255).IsRequired();
        builder.Property(u => u.SenhaHash).HasColumnName("senha_hash").HasMaxLength(512).IsRequired();
        builder.Property(u => u.Ativo).HasColumnName("ativo").HasDefaultValue(true);
        builder.Property(u => u.CriadoEm).HasColumnName("criado_em").IsRequired();
        builder.Property(u => u.AtualizadoEm).HasColumnName("atualizado_em").IsRequired();

        builder.HasIndex(u => u.EmailNormalizado).IsUnique();
    }
}

internal sealed class PilotoConfiguration : IEntityTypeConfiguration<Piloto>
{
    public void Configure(EntityTypeBuilder<Piloto> builder)
    {
        builder.ToTable("pilotos");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.UsuarioId).HasColumnName("usuario_id").IsRequired();
        builder.Property(p => p.Apelido).HasColumnName("apelido").HasMaxLength(40).IsRequired();
        builder.Property(p => p.NomeCompleto).HasColumnName("nome_completo").HasMaxLength(120);
        builder.Property(p => p.UrlAvatar).HasColumnName("url_avatar").HasMaxLength(500);
        builder.Property(p => p.Regiao).HasColumnName("regiao").HasMaxLength(100);
        builder.Property(p => p.PontuacaoElo).HasColumnName("pontuacao_elo").HasDefaultValue(1200);

        builder.Property(p => p.AceitouTermoSeguranca).HasColumnName("aceitou_termo_seguranca").IsRequired();
        builder.Property(p => p.VersaoTermoSeguranca).HasColumnName("versao_termo_seguranca").HasMaxLength(20);
        builder.Property(p => p.TermoSegurancaAceitoEm).HasColumnName("termo_seguranca_aceito_em");

        builder.Property(p => p.CriadoEm).HasColumnName("criado_em").IsRequired();
        builder.Property(p => p.AtualizadoEm).HasColumnName("atualizado_em").IsRequired();

        builder.HasIndex(p => p.Apelido).IsUnique();
        builder.HasIndex(p => p.UsuarioId).IsUnique();

        builder.HasOne(p => p.Usuario)
            .WithOne(u => u.Piloto)
            .HasForeignKey<Piloto>(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
