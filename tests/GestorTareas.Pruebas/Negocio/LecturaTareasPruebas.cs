using GestorTareas.Negocio;
using GestorTareas.Negocio.Entidades;
using GestorTareas.Negocio.Estados;
using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Pruebas.Negocio;

public class LecturaTareasPruebas
{
    private static readonly Guid IdPrioridadAlta =
        new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid IdPrioridadMedia =
        new("22222222-2222-2222-2222-222222222222");
    private static readonly Guid IdPrioridadBaja =
        new("33333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task Lectura_TareasPorProyecto_FiltraEstadoPrioridadYOrdenaAltaAntesQueBaja()
    {
        // Preparar
        Guid creador = Guid.NewGuid();
        using var contexto = CrearContextoConPrioridades();
        Proyecto proyecto = CrearProyecto(creador);
        contexto.Proyectos.Add(proyecto);
        Tarea tareaBaja = CrearTarea(proyecto.Id, IdPrioridadBaja, "Baja");
        Tarea tareaAlta = CrearTarea(proyecto.Id, IdPrioridadAlta, "Alta");
        tareaAlta.UsuarioAsignadoId = creador;
        tareaAlta.CambiarEstado(EstadoTarea.EnProgreso, ActorTransicion.Responsable);
        contexto.Tareas.AddRange(tareaBaja, tareaAlta);
        await contexto.SaveChangesAsync();
        var servicio = new ServicioTareas(contexto);

        // Actuar
        ResultadoListaTareas resultado = await servicio.ListarPorProyectoAsync(
            creador, false, proyecto.Id, EstadoTarea.EnProgreso, null, 1, 20);
        ResultadoListaTareas resultadoPrioridad = await servicio.ListarPorProyectoAsync(
            creador, false, proyecto.Id, null, IdPrioridadBaja, 1, 20);
        ResultadoListaTareas resultadoOrden = await servicio.ListarPorProyectoAsync(
            creador, false, proyecto.Id, null, null, 1, 20);

        // Verificar
        Assert.Equal(EstadoOperacionTarea.Exitoso, resultado.Estado);
        Assert.Single(resultado.Pagina!.Elementos);
        Assert.Equal("Alta", resultado.Pagina.Elementos[0].Titulo);
        Assert.Single(resultadoPrioridad.Pagina!.Elementos);
        Assert.Equal("Baja", resultadoPrioridad.Pagina.Elementos[0].Titulo);
        Assert.Equal("Alta", resultadoOrden.Pagina!.Elementos[0].Titulo);
        Assert.Equal("Baja", resultadoOrden.Pagina.Elementos[1].Titulo);
    }

    [Fact]
    public async Task Lectura_TareasPorProyecto_EstandarAjenoDevuelveSinPermiso()
    {
        // Preparar
        Guid creador = Guid.NewGuid();
        using var contexto = CrearContextoConPrioridades();
        Proyecto proyecto = CrearProyecto(creador);
        contexto.Proyectos.Add(proyecto);
        await contexto.SaveChangesAsync();
        var servicio = new ServicioTareas(contexto);

        // Actuar
        ResultadoListaTareas resultado = await servicio.ListarPorProyectoAsync(
            Guid.NewGuid(), false, proyecto.Id, null, null, 1, 20);

        // Verificar
        Assert.Equal(EstadoOperacionTarea.SinPermiso, resultado.Estado);
        Assert.Null(resultado.Pagina);
    }

    [Fact]
    public async Task Lectura_TareasAsignadas_DevuelveTambienTareasDeProyectosAjeno()
    {
        // Preparar
        Guid creador = Guid.NewGuid();
        Guid responsable = Guid.NewGuid();
        using var contexto = CrearContextoConPrioridades();
        Proyecto proyectoAjeno = CrearProyecto(creador);
        Proyecto otroProyecto = CrearProyecto(Guid.NewGuid());
        contexto.Proyectos.AddRange(proyectoAjeno, otroProyecto);
        Tarea asignada = CrearTarea(proyectoAjeno.Id, IdPrioridadMedia, "Asignada");
        asignada.UsuarioAsignadoId = responsable;
        Tarea noAsignada = CrearTarea(otroProyecto.Id, IdPrioridadAlta, "Otra");
        noAsignada.UsuarioAsignadoId = Guid.NewGuid();
        contexto.Tareas.AddRange(asignada, noAsignada);
        await contexto.SaveChangesAsync();
        var servicio = new ServicioTareas(contexto);

        // Actuar
        PaginaResultado<Tarea> resultado = await servicio.ListarAsignadasAsync(
            responsable, null, 1, 20);

        // Verificar
        Assert.Single(resultado.Elementos);
        Assert.Equal(asignada.Id, resultado.Elementos[0].Id);
    }

    [Fact]
    public async Task Lectura_TareaObtener_AdministradorCreadorYResponsablePuedenVerlaYOtroNo()
    {
        // Preparar
        Guid creador = Guid.NewGuid();
        Guid responsable = Guid.NewGuid();
        using var contexto = CrearContextoConPrioridades();
        Proyecto proyecto = CrearProyecto(creador);
        contexto.Proyectos.Add(proyecto);
        Tarea tarea = CrearTarea(proyecto.Id, IdPrioridadAlta, "Tarea");
        tarea.UsuarioAsignadoId = responsable;
        contexto.Tareas.Add(tarea);
        await contexto.SaveChangesAsync();
        var servicio = new ServicioTareas(contexto);

        // Actuar
        ResultadoDetalleTarea administrador = await servicio.ObtenerAsync(
            Guid.NewGuid(), true, tarea.Id);
        ResultadoDetalleTarea creadorResultado = await servicio.ObtenerAsync(
            creador, false, tarea.Id);
        ResultadoDetalleTarea responsableResultado = await servicio.ObtenerAsync(
            responsable, false, tarea.Id);
        ResultadoDetalleTarea otro = await servicio.ObtenerAsync(
            Guid.NewGuid(), false, tarea.Id);

        // Verificar
        Assert.Equal(EstadoOperacionTarea.Exitoso, administrador.Estado);
        Assert.Equal(EstadoOperacionTarea.Exitoso, creadorResultado.Estado);
        Assert.Equal(EstadoOperacionTarea.Exitoso, responsableResultado.Estado);
        Assert.Equal(EstadoOperacionTarea.SinPermiso, otro.Estado);
        Assert.Equal("No tienes permiso para ver esta tarea.", otro.Error);
    }

    [Fact]
    public async Task Lectura_TareaObtener_ComentariosSalenEnOrdenCronologico()
    {
        // Preparar
        Guid creador = Guid.NewGuid();
        using var contexto = CrearContextoConPrioridades();
        Proyecto proyecto = CrearProyecto(creador);
        Tarea tarea = CrearTarea(proyecto.Id, IdPrioridadAlta, "Tarea");
        contexto.Proyectos.Add(proyecto);
        contexto.Tareas.Add(tarea);
        contexto.Comentarios.AddRange(
            new Comentario
            {
                Id = Guid.NewGuid(), TareaId = tarea.Id, UsuarioId = creador,
                Texto = "Segundo", FechaCreacion = new DateTime(2026, 1, 2)
            },
            new Comentario
            {
                Id = Guid.NewGuid(), TareaId = tarea.Id, UsuarioId = creador,
                Texto = "Primero", FechaCreacion = new DateTime(2026, 1, 1)
            });
        await contexto.SaveChangesAsync();
        var servicio = new ServicioTareas(contexto);

        // Actuar
        ResultadoDetalleTarea resultado = await servicio.ObtenerAsync(
            creador, false, tarea.Id);

        // Verificar
        Assert.Equal(EstadoOperacionTarea.Exitoso, resultado.Estado);
        Assert.Equal("Primero", resultado.Comentarios[0].Texto);
        Assert.Equal("Segundo", resultado.Comentarios[1].Texto);
    }

    [Fact]
    public async Task Lectura_Prioridades_DevuelveAltaMediaYBajaEnOrden()
    {
        // Preparar
        using var contexto = CrearContextoConPrioridades();
        var servicio = new ServicioTareas(contexto);

        // Actuar
        IReadOnlyList<Prioridad> resultado = await servicio.ListarPrioridadesAsync();

        // Verificar
        Assert.Equal(new[] { "Alta", "Media", "Baja" }, resultado.Select(prioridad => prioridad.Nombre));
    }

    private static Proyecto CrearProyecto(Guid idUsuario)
    {
        return new Proyecto
        {
            Id = Guid.NewGuid(),
            Nombre = "Proyecto",
            UsuarioCreadorId = idUsuario,
            FechaCreacion = DateTime.UtcNow
        };
    }

    private static Tarea CrearTarea(Guid idProyecto, Guid idPrioridad, string titulo)
    {
        return new Tarea
        {
            Id = Guid.NewGuid(),
            Titulo = titulo,
            ProyectoId = idProyecto,
            PrioridadId = idPrioridad,
            FechaCreacion = DateTime.UtcNow
        };
    }

    private static NegocioDbContext CrearContextoConPrioridades()
    {
        var opciones = new DbContextOptionsBuilder<NegocioDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var contexto = new NegocioDbContext(opciones);
        contexto.Prioridades.AddRange(
            new Prioridad { Id = IdPrioridadBaja, Nombre = "Baja", Nivel = 3 },
            new Prioridad { Id = IdPrioridadAlta, Nombre = "Alta", Nivel = 1 },
            new Prioridad { Id = IdPrioridadMedia, Nombre = "Media", Nivel = 2 });
        contexto.SaveChanges();
        return contexto;
    }
}
