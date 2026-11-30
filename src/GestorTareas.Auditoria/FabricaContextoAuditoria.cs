using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GestorTareas.Auditoria;

public class FabricaContextoAuditoria : IDesignTimeDbContextFactory<ContextoAuditoria>
{
    public ContextoAuditoria CreateDbContext(string[] args)
    {
        var cadenaConexion = Environment.GetEnvironmentVariable("ConnectionStrings__Default");

        if (string.IsNullOrWhiteSpace(cadenaConexion))
        {
            throw new InvalidOperationException(
                "No se encontró la variable de entorno ConnectionStrings__Default con la cadena de conexión.");
        }

        var opciones = new DbContextOptionsBuilder<ContextoAuditoria>()
            .UseSqlServer(
                cadenaConexion,
                opcionesSql => opcionesSql.MigrationsHistoryTable("__EFMigrationsHistory_Auditoria"))
            .Options;

        return new ContextoAuditoria(opciones);
    }
}
