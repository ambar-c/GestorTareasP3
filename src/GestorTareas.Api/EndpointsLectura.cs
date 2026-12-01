using System.Security.Claims;
using GestorTareas.Negocio;
using GestorTareas.Negocio.Entidades;

namespace GestorTareas.Api;

public static class EndpointsLectura
{
    public static void MapLectura(this WebApplication app)
    {
        app.MapGet("/api/prioridades", async (ServicioTareas servicioTareas) =>
        {
            IReadOnlyList<Prioridad> prioridades = await servicioTareas.ListarPrioridadesAsync();
            return Results.Ok(prioridades.Select(prioridad => new
            {
                id = prioridad.Id,
                nombre = prioridad.Nombre,
                nivel = prioridad.Nivel
            }));
        })
        .RequireAuthorization(Politicas.Autenticado);

        app.MapGet("/api/proyectos", async (
            int? pagina,
            int? tamano,
            ClaimsPrincipal usuarioAutenticado,
            ServicioProyectos servicioProyectos) =>
        {
            (bool valido, int paginaValidada, int tamanoValidado, string? error) =
                Paginacion.Validar(pagina, tamano);
            if (!valido)
            {
                return Results.BadRequest(new { error });
            }

            if (!IntentarObtenerUsuario(usuarioAutenticado, out Guid idUsuario, out IResult? errorIdentidad))
            {
                return errorIdentidad!;
            }

            PaginaResultado<Proyecto> resultado = await servicioProyectos.ListarAsync(
                idUsuario,
                usuarioAutenticado.IsInRole("Administrador"),
                paginaValidada,
                tamanoValidado);

            return Results.Ok(new
            {
                pagina = resultado.Pagina,
                tamano = resultado.Tamano,
                total = resultado.Total,
                elementos = resultado.Elementos.Select(RespuestaProyecto.Desde)
            });
        })
        .RequireAuthorization(Politicas.Autenticado);

        app.MapGet("/api/proyectos/{id:guid}", async (
            Guid id,
            ClaimsPrincipal usuarioAutenticado,
            ServicioProyectos servicioProyectos) =>
        {
            if (!IntentarObtenerUsuario(usuarioAutenticado, out Guid idUsuario, out IResult? errorIdentidad))
            {
                return errorIdentidad!;
            }

            ResultadoObtenerProyecto resultado = await servicioProyectos.ObtenerAsync(
                idUsuario,
                usuarioAutenticado.IsInRole("Administrador"),
                id);

            return resultado.Estado switch
            {
                EstadoConsultaProyecto.Exitoso => Results.Ok(RespuestaProyecto.Desde(resultado.Proyecto!)),
                EstadoConsultaProyecto.NoEncontrado => Results.NotFound(new { error = resultado.Error }),
                EstadoConsultaProyecto.SinPermiso => Results.Json(
                    new { error = resultado.Error },
                    statusCode: StatusCodes.Status403Forbidden),
                _ => Results.BadRequest(new { error = resultado.Error })
            };
        })
        .RequireAuthorization(Politicas.Autenticado);

        app.MapGet("/api/proyectos/{id:guid}/tareas", async (
            Guid id,
            string? estado,
            string? prioridad,
            int? pagina,
            int? tamano,
            ClaimsPrincipal usuarioAutenticado,
            ServicioTareas servicioTareas) =>
        {
            if (!IntentarObtenerEstado(estado, out EstadoTarea? estadoValidado, out string? errorEstado))
            {
                return Results.BadRequest(new { error = errorEstado });
            }

            if (!IntentarObtenerPrioridad(prioridad, out Guid? prioridadValidada, out string? errorPrioridad))
            {
                return Results.BadRequest(new { error = errorPrioridad });
            }

            (bool valido, int paginaValidada, int tamanoValidado, string? error) =
                Paginacion.Validar(pagina, tamano);
            if (!valido)
            {
                return Results.BadRequest(new { error });
            }

            if (!IntentarObtenerUsuario(usuarioAutenticado, out Guid idUsuario, out IResult? errorIdentidad))
            {
                return errorIdentidad!;
            }

            ResultadoListaTareas resultado = await servicioTareas.ListarPorProyectoAsync(
                idUsuario,
                usuarioAutenticado.IsInRole("Administrador"),
                id,
                estadoValidado,
                prioridadValidada,
                paginaValidada,
                tamanoValidado);

            return resultado.Estado switch
            {
                EstadoOperacionTarea.Exitoso => CrearRespuestaPaginaTareas(resultado.Pagina!),
                EstadoOperacionTarea.NoEncontrado => Results.NotFound(new { error = resultado.Error }),
                EstadoOperacionTarea.SinPermiso => Results.Json(
                    new { error = resultado.Error },
                    statusCode: StatusCodes.Status403Forbidden),
                _ => Results.BadRequest(new { error = resultado.Error })
            };
        })
        .RequireAuthorization(Politicas.Autenticado);

        app.MapGet("/api/tareas/mias", async (
            string? estado,
            int? pagina,
            int? tamano,
            ClaimsPrincipal usuarioAutenticado,
            ServicioTareas servicioTareas) =>
        {
            if (!IntentarObtenerEstado(estado, out EstadoTarea? estadoValidado, out string? errorEstado))
            {
                return Results.BadRequest(new { error = errorEstado });
            }

            (bool valido, int paginaValidada, int tamanoValidado, string? error) =
                Paginacion.Validar(pagina, tamano);
            if (!valido)
            {
                return Results.BadRequest(new { error });
            }

            if (!IntentarObtenerUsuario(usuarioAutenticado, out Guid idUsuario, out IResult? errorIdentidad))
            {
                return errorIdentidad!;
            }

            PaginaResultado<Tarea> resultado = await servicioTareas.ListarAsignadasAsync(
                idUsuario,
                estadoValidado,
                paginaValidada,
                tamanoValidado);

            return CrearRespuestaPaginaTareas(resultado);
        })
        .RequireAuthorization(Politicas.Autenticado);

        app.MapGet("/api/tareas/{id:guid}", async (
            Guid id,
            ClaimsPrincipal usuarioAutenticado,
            ServicioTareas servicioTareas) =>
        {
            if (!IntentarObtenerUsuario(usuarioAutenticado, out Guid idUsuario, out IResult? errorIdentidad))
            {
                return errorIdentidad!;
            }

            ResultadoDetalleTarea resultado = await servicioTareas.ObtenerAsync(
                idUsuario,
                usuarioAutenticado.IsInRole("Administrador"),
                id);

            return resultado.Estado switch
            {
                EstadoOperacionTarea.Exitoso => Results.Ok(new
                {
                    tarea = RespuestaTarea.Desde(resultado.Tarea!),
                    comentarios = resultado.Comentarios.Select(RespuestaComentario.Desde)
                }),
                EstadoOperacionTarea.NoEncontrado => Results.NotFound(new { error = resultado.Error }),
                EstadoOperacionTarea.SinPermiso => Results.Json(
                    new { error = resultado.Error },
                    statusCode: StatusCodes.Status403Forbidden),
                _ => Results.BadRequest(new { error = resultado.Error })
            };
        })
        .RequireAuthorization(Politicas.Autenticado);
    }

    private static IResult CrearRespuestaPaginaTareas(PaginaResultado<Tarea> pagina)
    {
        return Results.Ok(new
        {
            pagina = pagina.Pagina,
            tamano = pagina.Tamano,
            total = pagina.Total,
            elementos = pagina.Elementos.Select(RespuestaTarea.Desde)
        });
    }

    private static bool IntentarObtenerUsuario(
        ClaimsPrincipal usuarioAutenticado,
        out Guid idUsuario,
        out IResult? error)
    {
        if (Guid.TryParse(
            usuarioAutenticado.FindFirstValue(ClaimTypes.NameIdentifier),
            out idUsuario))
        {
            error = null;
            return true;
        }

        error = Results.BadRequest(new { error = "La identidad del usuario no es válida." });
        return false;
    }

    private static bool IntentarObtenerEstado(
        string? valor,
        out EstadoTarea? estado,
        out string? error)
    {
        estado = null;
        error = null;
        if (valor is null)
        {
            return true;
        }

        if (Enum.TryParse(valor, true, out EstadoTarea estadoParseado)
            && Enum.IsDefined(estadoParseado)
            && !int.TryParse(valor, out _))
        {
            estado = estadoParseado;
            return true;
        }

        error = "El estado no es válido.";
        return false;
    }

    private static bool IntentarObtenerPrioridad(
        string? valor,
        out Guid? prioridad,
        out string? error)
    {
        prioridad = null;
        error = null;
        if (valor is null)
        {
            return true;
        }

        if (Guid.TryParse(valor, out Guid idPrioridad))
        {
            prioridad = idPrioridad;
            return true;
        }

        error = "La prioridad no es válida.";
        return false;
    }
}

public sealed record RespuestaProyecto(
    Guid Id,
    string Nombre,
    string? Ciudad,
    Guid UsuarioCreadorId,
    DateTime FechaCreacion)
{
    public static RespuestaProyecto Desde(Proyecto proyecto) => new(
        proyecto.Id,
        proyecto.Nombre,
        proyecto.Ciudad,
        proyecto.UsuarioCreadorId,
        proyecto.FechaCreacion);
}
