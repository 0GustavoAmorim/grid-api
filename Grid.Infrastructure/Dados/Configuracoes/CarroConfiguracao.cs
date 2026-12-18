using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Grid.Infrastructure.Dados.Configuracoes;

internal sealed class CarroConfiguracao : IEntityTypeConfiguration<Carro>
{
    public void Configure(EntityTypeBuilder<Carro> builder)
    {
        builder.ToTable("carros");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("id");
        builder.Property(c => c.PilotoId).HasColumnName("piloto_id").IsRequired();
        builder.Property(c => c.Marca).HasColumnName("marca").HasMaxLength(80).IsRequired();
        builder.Property(c => c.Modelo).HasColumnName("modelo").HasMaxLength(100).IsRequired();
        builder.Property(c => c.Ano).HasColumnName("ano").IsRequired();

        builder.Property(c => c.Tracao)
            .HasColumnName("tracao")
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(c => c.PotenciaCv).HasColumnName("potencia_cv").IsRequired();
        builder.Property(c => c.PesoKg).HasColumnName("peso_kg").HasPrecision(8, 2).IsRequired();

        builder.Property(c => c.Preparacao)
            .HasColumnName("preparacao")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(c => c.RelacaoPesoPotenciaKgPorCv)
            .HasColumnName("relacao_peso_potencia_kg_por_cv")
            .HasPrecision(8, 3)
            .IsRequired();

        builder.Property(c => c.RelacaoPotenciaPesoCvPorTon)
            .HasColumnName("relacao_potencia_peso_cv_por_ton")
            .HasPrecision(8, 2)
            .IsRequired();

        builder.Property(c => c.Classe)
            .HasColumnName("classe")
            .HasConversion<string>()
            .HasMaxLength(5)
            .IsRequired();

        builder.Property(c => c.UrlFoto).HasColumnName("url_foto").HasMaxLength(500);
        builder.Property(c => c.Principal).HasColumnName("principal").IsRequired();
        builder.Property(c => c.Ativo).HasColumnName("ativo").IsRequired();
        builder.Property(c => c.CriadoEm).HasColumnName("criado_em").IsRequired();
        builder.Property(c => c.AtualizadoEm).HasColumnName("atualizado_em").IsRequired();

        builder.HasOne<Piloto>()
            .WithMany()
            .HasForeignKey(c => c.PilotoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => new { c.PilotoId, c.Ativo, c.Principal });
        builder.HasIndex(c => c.Classe);
    }
}
