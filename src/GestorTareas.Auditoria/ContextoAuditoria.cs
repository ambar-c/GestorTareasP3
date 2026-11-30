using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Auditoria;

public class ContextoAuditoria(DbContextOptions<ContextoAuditoria> opciones)
    : DbContext(opciones)
{
    public DbSet<RegistroAuditoria> RegistrosAuditoria => Set<RegistroAuditoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AplicarAuditoria();
    }
}
