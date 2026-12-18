using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.Corrida.Entidades;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Grid.Infrastructure.Dados.Configuracoes;

internal sealed class TentativaRotaConfiguracao : IEntityTypeConfiguration<TentativaRota>
{
    public void Configure(EntityTypeBuilder<TentativaRota> builder)
    {
        builder.ToTable("tentativas_rota");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id).HasColumnName("id");
        builder.Property(t => t.RotaId).HasColumnName("rota_id").IsRequired();
        builder.Property(t => t.PilotoId).HasColumnName("piloto_id").IsRequired();
        builder.Property(t => t.CarroId).HasColumnName("carro_id");

        builder.Property(t => t.ClasseCarro)
            .HasColumnName("classe_carro")
            .HasConversion<string>()
            .HasMaxLength(5);

        builder.Property(t => t.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(t => t.MotivoRejeicao).HasColumnName("motivo_rejeicao").HasMaxLength(500);
        builder.Property(t => t.IniciadaEm).HasColumnName("iniciada_em").IsRequired();
        builder.Property(t => t.FinalizadaEm).HasColumnName("finalizada_em").IsRequired();

        builder.Property(t => t.TempoTotal)
            .HasColumnName("tempo_total")
            .HasColumnType("interval")
            .IsRequired();

        builder.Property(t => t.VelocidadeMediaKmh).HasColumnName("velocidade_media_kmh").IsRequired();
        builder.Property(t => t.VelocidadeMaximaKmh).HasColumnName("velocidade_maxima_kmh").IsRequired();
        builder.Property(t => t.ZeroACemSegundos).HasColumnName("zero_a_cem_segundos");
        builder.Property(t => t.DistanciaPercorridaMetros).HasColumnName("distancia_percorrida_metros").IsRequired();

        builder.Property(t => t.CriadoEm).HasColumnName("criado_em").IsRequired();
        builder.Property(t => t.AtualizadoEm).HasColumnName("atualizado_em").IsRequired();

        builder.HasOne<Rota>()
            .WithMany()
            .HasForeignKey(t => t.RotaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Carro>()
            .WithMany()
            .HasForeignKey(t => t.CarroId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(t => t.Pontos)
            .WithOne()
            .HasForeignKey(p => p.TentativaRotaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => new { t.RotaId, t.Status, t.TempoTotal });
        builder.HasIndex(t => new { t.RotaId, t.Status, t.ClasseCarro, t.TempoTotal });
        builder.HasIndex(t => new { t.PilotoId, t.CriadoEm });
    }
}
