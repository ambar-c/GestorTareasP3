using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Auditoria;

public static class ExtensionesAuditoria
{
    public static void RegistrarAuditoria(
        this DbContext contexto,
        Guid usuarioId,
        string accion,
        string entidad,
        string entidadId,
        string valorAnterior,
        string valorNuevo)
    {
        ArgumentNullException.ThrowIfNull(contexto);
        ValidarIdentificador(usuarioId, nameof(usuarioId));
        ValidarTexto(accion, nameof(accion));
        ValidarTexto(entidad, nameof(entidad));
        ValidarTexto(entidadId, nameof(entidadId));
        ValidarTexto(valorAnterior, nameof(valorAnterior));
        ValidarTexto(valorNuevo, nameof(valorNuevo));

        contexto.Add(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Accion = accion,
            Entidad = entidad,
            EntidadId = entidadId,
            FechaHora = DateTime.UtcNow,
            ValorAnterior = valorAnterior,
            ValorNuevo = valorNuevo
        });
    }

    private static void ValidarIdentificador(Guid valor, string nombre)
    {
        if (valor == Guid.Empty)
        {
            throw new ArgumentException("El valor no puede estar vacío.", nombre);
        }
    }

    private static void ValidarTexto(string? valor, string nombre)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ArgumentException("El valor no puede estar vacío.", nombre);
        }
    }
}
