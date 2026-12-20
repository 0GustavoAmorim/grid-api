using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Grid.Infrastructure.Dados.Configuracoes;

internal sealed class RotaConfiguracao : IEntityTypeConfiguration<Rota>
{
    public void Configure(EntityTypeBuilder<Rota> builder)
    {
        builder.ToTable("rotas");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.CriadoPorPilotoId).HasColumnName("criado_por_piloto_id");
        builder.Property(r => r.Nome).HasColumnName("nome").HasMaxLength(160).IsRequired();
        builder.Property(r => r.Descricao).HasColumnName("descricao").HasMaxLength(1000);
        builder.Property(r => r.DistanciaMetros).HasColumnName("distancia_metros").HasPrecision(10, 2).IsRequired();

        builder.Property(r => r.PontoLargada)
            .HasColumnName("ponto_largada")
            .HasColumnType("geography (point, 4326)")
            .IsRequired();

        builder.Property(r => r.PontoChegada)
            .HasColumnName("ponto_chegada")
            .HasColumnType("geography (point, 4326)")
            .IsRequired();

        builder.Property(r => r.NomeLocalLargada).HasColumnName("nome_local_largada").HasMaxLength(200);
        builder.Property(r => r.NomeLocalChegada).HasColumnName("nome_local_chegada").HasMaxLength(200);

        builder.Property(r => r.Trajeto)
            .HasColumnName("trajeto")
            .HasColumnType("geography (linestring, 4326)")
            .IsRequired();

        builder.Property(r => r.RaioLargadaMetros).HasColumnName("raio_largada_metros").IsRequired();
        builder.Property(r => r.RaioChegadaMetros).HasColumnName("raio_chegada_metros").IsRequired();
        builder.Property(r => r.ToleranciaDesvioMetros).HasColumnName("tolerancia_desvio_metros").IsRequired();

        builder.Property(r => r.Oficial).HasColumnName("oficial").IsRequired();
        builder.Property(r => r.Publica).HasColumnName("publica").IsRequired();
        builder.Property(r => r.Cidade).HasColumnName("cidade").HasMaxLength(100);
        builder.Property(r => r.Estado).HasColumnName("estado").HasMaxLength(60);

        builder.Property(r => r.CriadoEm).HasColumnName("criado_em").IsRequired();
        builder.Property(r => r.AtualizadoEm).HasColumnName("atualizado_em").IsRequired();

        builder.HasOne<Piloto>()
            .WithMany()
            .HasForeignKey(r => r.CriadoPorPilotoId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(r => r.CriadoPorPilotoId);
        builder.HasIndex(r => r.PontoLargada).HasMethod("gist");
        builder.HasIndex(r => r.PontoChegada).HasMethod("gist");
        builder.HasIndex(r => r.Trajeto).HasMethod("gist");
        builder.HasIndex(r => new { r.Publica, r.Oficial, r.Nome })
            .IsDescending(false, true, false);
    }
}
