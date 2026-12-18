using Grid.Domain.Modulos.Corrida.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Grid.Infrastructure.Dados.Configuracoes;

internal sealed class PontoTelemetriaConfiguracao : IEntityTypeConfiguration<PontoTelemetria>
{
    public void Configure(EntityTypeBuilder<PontoTelemetria> builder)
    {
        builder.ToTable("pontos_telemetria");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.TentativaRotaId).HasColumnName("tentativa_rota_id").IsRequired();
        builder.Property(p => p.Sequencia).HasColumnName("sequencia").IsRequired();

        builder.Property(p => p.Posicao)
            .HasColumnName("posicao")
            .HasColumnType("geography (point, 4326)")
            .IsRequired();

        builder.Property(p => p.VelocidadeKmh).HasColumnName("velocidade_kmh").IsRequired();
        builder.Property(p => p.DirecaoGraus).HasColumnName("direcao_graus").IsRequired();
        builder.Property(p => p.AltitudeMetros).HasColumnName("altitude_metros");
        builder.Property(p => p.PrecisaoHorizontalMetros).HasColumnName("precisao_horizontal_metros");
        builder.Property(p => p.RegistradoEm).HasColumnName("registrado_em").IsRequired();

        builder.Property(p => p.CriadoEm).HasColumnName("criado_em").IsRequired();
        builder.Property(p => p.AtualizadoEm).HasColumnName("atualizado_em").IsRequired();

        builder.HasIndex(p => p.Posicao).HasMethod("gist");
        builder.HasIndex(p => new { p.TentativaRotaId, p.Sequencia }).IsUnique();
    }
}
