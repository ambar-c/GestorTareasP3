namespace GestorTareas.Auditoria;

public sealed class RegistroAuditoria
{
    public Guid Id { get; init; }
    public Guid UsuarioId { get; init; }
    public string Accion { get; init; } = string.Empty;
    public string Entidad { get; init; } = string.Empty;
    public string EntidadId { get; init; } = string.Empty;
    public DateTime FechaHora { get; init; }
    public string ValorAnterior { get; init; } = string.Empty;
    public string ValorNuevo { get; init; } = string.Empty;
}
