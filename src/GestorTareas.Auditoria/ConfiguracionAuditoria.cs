using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Auditoria;

public static class ConfiguracionAuditoria
{
    public static void AplicarAuditoria(
        this ModelBuilder modelBuilder,
        bool excluirDeMigraciones = false)
    {
        var entidad = modelBuilder.Entity<RegistroAuditoria>();
        entidad.ToTable(
            "RegistrosAuditoria",
            tabla =>
            {
                if (excluirDeMigraciones)
                {
                    tabla.ExcludeFromMigrations();
                }
            });

        entidad.HasKey(registro => registro.Id);
        entidad.Property(registro => registro.UsuarioId).IsRequired();
        entidad.Property(registro => registro.Accion).IsRequired().HasMaxLength(100);
        entidad.Property(registro => registro.Entidad).IsRequired().HasMaxLength(100);
        entidad.Property(registro => registro.EntidadId).IsRequired().HasMaxLength(100);
        entidad.Property(registro => registro.FechaHora).IsRequired();
        entidad.Property(registro => registro.ValorAnterior).IsRequired();
        entidad.Property(registro => registro.ValorNuevo).IsRequired();
        entidad.HasIndex(registro => new { registro.Entidad, registro.EntidadId });
        entidad.HasIndex(registro => registro.FechaHora);
    }
}
