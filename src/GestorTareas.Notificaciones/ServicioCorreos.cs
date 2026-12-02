using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Notificaciones;

public sealed record CorreoListado(
    Guid Id,
    string Destinatario,
    string Asunto,
    string Estado,
    int Intentos,
    DateTime FechaCreacion,
    DateTime? FechaEnvio,
    string? UltimoError);

public sealed class ServicioCorreos(ContextoNotificaciones contexto)
{
    public async Task<IReadOnlyList<CorreoListado>> ListarAsync()
    {
        return await contexto.CorreosEnCola
            .AsNoTracking()
            .OrderByDescending(correo => correo.FechaCreacion)
            .Select(correo => new CorreoListado(
                correo.Id,
                correo.Destinatario,
                correo.Asunto,
                correo.Estado.ToString(),
                correo.Intentos,
                correo.FechaCreacion,
                correo.FechaEnvio,
                correo.UltimoError))
            .ToListAsync();
    }
}
