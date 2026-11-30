using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Auditoria;

public enum EstadoConsultaAuditoria
{
    Exitoso,
    NoAutorizado,
    FiltroInvalido
}

public sealed record ResultadoConsultaAuditoria(
    EstadoConsultaAuditoria Estado,
    string? Error,
    IReadOnlyList<RegistroAuditoria> Registros);

public sealed class ServicioConsultaAuditoria(ContextoAuditoria contexto)
{
    public async Task<ResultadoConsultaAuditoria> ConsultarAsync(
        bool esAdministrador,
        string? usuario,
        string? entidad,
        string? desde,
        string? hasta)
    {
        if (!esAdministrador)
        {
            return new ResultadoConsultaAuditoria(
                EstadoConsultaAuditoria.NoAutorizado,
                "Solo un Administrador puede consultar el historial de auditoría.",
                []);
        }

        Guid? idUsuario = null;
        if (!string.IsNullOrWhiteSpace(usuario))
        {
            if (!Guid.TryParse(usuario, out Guid usuarioParseado))
            {
                return ErrorFiltro("El parámetro usuario debe ser un Guid válido.");
            }

            idUsuario = usuarioParseado;
        }

        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(desde))
        {
            if (!DateOnly.TryParseExact(
                    desde,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateOnly fechaParseada))
            {
                return ErrorFiltro("El parámetro desde debe tener el formato yyyy-MM-dd.");
            }

            fechaDesde = fechaParseada.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        DateTime? fechaHastaExclusiva = null;
        if (!string.IsNullOrWhiteSpace(hasta))
        {
            if (!DateOnly.TryParseExact(
                    hasta,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateOnly fechaParseada))
            {
                return ErrorFiltro("El parámetro hasta debe tener el formato yyyy-MM-dd.");
            }

            fechaHastaExclusiva = fechaParseada
                .ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                .AddDays(1);
        }

        if (fechaDesde.HasValue
            && fechaHastaExclusiva.HasValue
            && fechaDesde.Value >= fechaHastaExclusiva.Value)
        {
            return ErrorFiltro("El parámetro desde no puede ser posterior a hasta.");
        }

        IQueryable<RegistroAuditoria> consulta = contexto.RegistrosAuditoria
            .AsNoTracking();

        if (idUsuario.HasValue)
        {
            consulta = consulta.Where(registro => registro.UsuarioId == idUsuario.Value);
        }

        if (!string.IsNullOrWhiteSpace(entidad))
        {
            consulta = consulta.Where(registro => registro.Entidad == entidad);
        }

        if (fechaDesde.HasValue)
        {
            consulta = consulta.Where(registro => registro.FechaHora >= fechaDesde.Value);
        }

        if (fechaHastaExclusiva.HasValue)
        {
            consulta = consulta.Where(registro => registro.FechaHora < fechaHastaExclusiva.Value);
        }

        List<RegistroAuditoria> registros = await consulta
            .OrderByDescending(registro => registro.FechaHora)
            .ToListAsync();

        return new ResultadoConsultaAuditoria(
            EstadoConsultaAuditoria.Exitoso,
            null,
            registros);
    }

    private static ResultadoConsultaAuditoria ErrorFiltro(string mensaje) =>
        new(EstadoConsultaAuditoria.FiltroInvalido, mensaje, []);
}
