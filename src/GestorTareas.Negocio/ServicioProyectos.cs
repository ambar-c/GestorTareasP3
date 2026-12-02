using GestorTareas.Negocio.Entidades;
using GestorTareas.GestionPermisos;
using GestorTareas.GestionPermisos.Permisos;
using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Negocio;

public enum EstadoCrearProyecto
{
    Exitoso,
    SinPermiso,
    NombreInvalido
}

public sealed record ResultadoCrearProyecto(
    EstadoCrearProyecto Estado,
    string? Error,
    Proyecto? Proyecto)
{
    public bool Exito => Estado == EstadoCrearProyecto.Exitoso;
}

public enum EstadoConsultaProyecto
{
    Exitoso,
    NoEncontrado,
    SinPermiso
}

public sealed record ProgresoProyecto(
    Guid IdProyecto,
    string Nombre,
    int Total,
    int Pendientes,
    int EnProgreso,
    int Completadas,
    int Canceladas,
    int PorcentajeCompletado);

public sealed record ResultadoProgresoProyecto(
    EstadoConsultaProyecto Estado,
    string? Error,
    ProgresoProyecto? Progreso,
    string? Ciudad);

public sealed record ResultadoObtenerProyecto(
    EstadoConsultaProyecto Estado,
    string? Error,
    Proyecto? Proyecto);

public enum EstadoAsignarCiudadProyecto
{
    Exitoso,
    NoEncontrado,
    SinPermiso,
    DatosInvalidos
}

public sealed record ResultadoAsignarCiudadProyecto(
    EstadoAsignarCiudadProyecto Estado,
    string? Error,
    Proyecto? Proyecto);

public sealed class ServicioProyectos(
    NegocioDbContext contexto,
    ServicioSolicitudesPermiso servicioSolicitudesPermiso)
{
    public static decimal CalcularPorcentajeCompletado(
        int completadas,
        int total,
        int canceladas)
    {
        int totalSinCanceladas = total - canceladas;
        return totalSinCanceladas == 0
            ? 0.0m
            : Math.Round((decimal)completadas * 100m / totalSinCanceladas, 1);
    }

    public async Task<ResultadoCrearProyecto> CrearAsync(
        Guid idUsuarioCreador,
        string? nombre,
        bool esAdministrador)
    {
        if (!esAdministrador
            && !await servicioSolicitudesPermiso.TienePermisoAsync(
                idUsuarioCreador,
                Permiso.CrearProyecto))
        {
            return new ResultadoCrearProyecto(
                EstadoCrearProyecto.SinPermiso,
                "No tienes permiso para crear proyectos.",
                null);
        }

        string? nombreNormalizado = nombre?.Trim();
        if (string.IsNullOrWhiteSpace(nombreNormalizado)
            || nombreNormalizado.Length > 100)
        {
            return new ResultadoCrearProyecto(
                EstadoCrearProyecto.NombreInvalido,
                "El nombre del proyecto no es válido.",
                null);
        }

        var proyecto = new Proyecto
        {
            Id = Guid.NewGuid(),
            Nombre = nombreNormalizado,
            UsuarioCreadorId = idUsuarioCreador,
            FechaCreacion = DateTime.UtcNow
        };

        contexto.Proyectos.Add(proyecto);
        await contexto.SaveChangesAsync();

        return new ResultadoCrearProyecto(EstadoCrearProyecto.Exitoso, null, proyecto);
    }

    public async Task<PaginaResultado<Proyecto>> ListarAsync(
        Guid idUsuario,
        bool esAdministrador,
        int pagina,
        int tamano)
    {
        pagina = Math.Clamp(pagina, 1, int.MaxValue);
        tamano = Math.Clamp(tamano, 1, Paginacion.Maximo);

        IQueryable<Proyecto> consulta = contexto.Proyectos.AsNoTracking();
        if (!esAdministrador)
        {
            consulta = consulta.Where(proyecto => proyecto.UsuarioCreadorId == idUsuario);
        }

        int total = await consulta.CountAsync();
        long desplazamiento = ((long)pagina - 1) * tamano;
        int salto = (int)Math.Min(desplazamiento, int.MaxValue);
        List<Proyecto> elementos = await consulta
            .OrderByDescending(proyecto => proyecto.FechaCreacion)
            .ThenBy(proyecto => proyecto.Id)
            .Skip(salto)
            .Take(tamano)
            .ToListAsync();

        return new PaginaResultado<Proyecto>(pagina, tamano, total, elementos);
    }

    public async Task<ResultadoObtenerProyecto> ObtenerAsync(
        Guid idUsuario,
        bool esAdministrador,
        Guid idProyecto)
    {
        Proyecto? proyecto = await contexto.Proyectos
            .AsNoTracking()
            .SingleOrDefaultAsync(proyecto => proyecto.Id == idProyecto);

        if (proyecto is null)
        {
            return new ResultadoObtenerProyecto(
                EstadoConsultaProyecto.NoEncontrado,
                "El proyecto no existe.",
                null);
        }

        if (!esAdministrador && proyecto.UsuarioCreadorId != idUsuario)
        {
            return new ResultadoObtenerProyecto(
                EstadoConsultaProyecto.SinPermiso,
                "No tienes permiso para consultar el progreso del proyecto.",
                null);
        }

        return new ResultadoObtenerProyecto(
            EstadoConsultaProyecto.Exitoso,
            null,
            proyecto);
    }

    public async Task<ResultadoProgresoProyecto> ObtenerProgresoAsync(
        Guid idUsuario,
        bool esAdministrador,
        Guid idProyecto)
    {
        Proyecto? proyecto = await contexto.Proyectos
            .AsNoTracking()
            .SingleOrDefaultAsync(proyecto => proyecto.Id == idProyecto);

        if (proyecto is null)
        {
            return new ResultadoProgresoProyecto(
                EstadoConsultaProyecto.NoEncontrado,
                "El proyecto no existe.",
                null,
                null);
        }

        if (!esAdministrador && proyecto.UsuarioCreadorId != idUsuario)
        {
            return new ResultadoProgresoProyecto(
                EstadoConsultaProyecto.SinPermiso,
                "No tienes permiso para consultar el progreso del proyecto.",
                null,
                null);
        }

        List<EstadoTarea> estados = await contexto.Tareas
            .AsNoTracking()
            .Where(tarea => tarea.ProyectoId == idProyecto)
            .Select(tarea => tarea.Estado)
            .ToListAsync();

        int total = estados.Count;
        int pendientes = estados.Count(estado => estado == EstadoTarea.Pendiente);
        int enProgreso = estados.Count(estado => estado == EstadoTarea.EnProgreso);
        int completadas = estados.Count(estado => estado == EstadoTarea.Completada);
        int canceladas = estados.Count(estado => estado == EstadoTarea.Cancelada);
        int porcentajeCompletado = (int)CalcularPorcentajeCompletado(
            completadas,
            total,
            canceladas);

        return new ResultadoProgresoProyecto(
            EstadoConsultaProyecto.Exitoso,
            null,
            new ProgresoProyecto(
                proyecto.Id,
                proyecto.Nombre,
                total,
                pendientes,
                enProgreso,
                completadas,
                canceladas,
                porcentajeCompletado),
            proyecto.Ciudad);
    }

    public async Task<ResultadoAsignarCiudadProyecto> AsignarCiudadAsync(
        Guid idUsuario,
        bool esAdministrador,
        Guid idProyecto,
        string? ciudad)
    {
        Proyecto? proyecto = await contexto.Proyectos
            .SingleOrDefaultAsync(proyecto => proyecto.Id == idProyecto);

        if (proyecto is null)
        {
            return new ResultadoAsignarCiudadProyecto(
                EstadoAsignarCiudadProyecto.NoEncontrado,
                "El proyecto no existe.",
                null);
        }

        if (!esAdministrador && proyecto.UsuarioCreadorId != idUsuario)
        {
            return new ResultadoAsignarCiudadProyecto(
                EstadoAsignarCiudadProyecto.SinPermiso,
                "No tienes permiso para asignar la ciudad del proyecto.",
                null);
        }

        string ciudadNormalizada = ciudad?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(ciudadNormalizada)
            || ciudadNormalizada.Length > 100)
        {
            return new ResultadoAsignarCiudadProyecto(
                EstadoAsignarCiudadProyecto.DatosInvalidos,
                "La ciudad no es válida.",
                null);
        }

        proyecto.Ciudad = ciudadNormalizada;
        await contexto.SaveChangesAsync();

        return new ResultadoAsignarCiudadProyecto(
            EstadoAsignarCiudadProyecto.Exitoso,
            null,
            proyecto);
    }
}
