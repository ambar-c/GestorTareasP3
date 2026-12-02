using GestorTareas.GestionPermisos;
using GestorTareas.Negocio;
using GestorTareas.Negocio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Pruebas.Negocio;

public class LecturaProyectosPruebas
{
    [Fact]
    public async Task Lectura_Proyectos_EstandarSoloVeLosPropiosYAdministradorVeTodos()
    {
        // Preparar
        Guid idEstandar = Guid.NewGuid();
        Guid idOtroUsuario = Guid.NewGuid();
        using var contexto = CrearContexto();
        contexto.Proyectos.AddRange(
            CrearProyecto(idEstandar, "Propio"),
            CrearProyecto(idOtroUsuario, "Ajeno"));
        await contexto.SaveChangesAsync();
        var servicio = new ServicioProyectos(contexto, CrearServicioPermisos());

        // Actuar
        PaginaResultado<Proyecto> resultadoEstandar = await servicio.ListarAsync(
            idEstandar, false, 1, 20);
        PaginaResultado<Proyecto> resultadoAdministrador = await servicio.ListarAsync(
            Guid.NewGuid(), true, 1, 20);

        // Verificar
        Assert.Single(resultadoEstandar.Elementos);
        Assert.Equal("Propio", resultadoEstandar.Elementos[0].Nombre);
        Assert.Equal(2, resultadoAdministrador.Total);
        Assert.Collection(resultadoAdministrador.Elementos, _ => { }, _ => { });
    }

    [Fact]
    public async Task Lectura_Proyectos_PaginacionDevuelveDosYLuegoUnoConTotalCinco()
    {
        // Preparar
        Guid idUsuario = Guid.NewGuid();
        using var contexto = CrearContexto();
        for (int indice = 0; indice < 5; indice++)
        {
            contexto.Proyectos.Add(CrearProyecto(
                idUsuario,
                $"Proyecto {indice}",
                DateTime.UtcNow.AddMinutes(-indice)));
        }
        await contexto.SaveChangesAsync();
        var servicio = new ServicioProyectos(contexto, CrearServicioPermisos());

        // Actuar
        PaginaResultado<Proyecto> paginaUno = await servicio.ListarAsync(
            idUsuario, false, 1, 2);
        PaginaResultado<Proyecto> paginaTres = await servicio.ListarAsync(
            idUsuario, false, 3, 2);

        // Verificar
        Assert.Equal(2, paginaUno.Elementos.Count);
        Assert.Single(paginaTres.Elementos);
        Assert.Equal(5, paginaUno.Total);
        Assert.Equal(5, paginaTres.Total);
    }

    [Fact]
    public async Task Lectura_ProyectoObtener_InexistenteDevuelveNoEncontrado()
    {
        // Preparar
        using var contexto = CrearContexto();
        var servicio = new ServicioProyectos(contexto, CrearServicioPermisos());

        // Actuar
        ResultadoObtenerProyecto resultado = await servicio.ObtenerAsync(
            Guid.NewGuid(), false, Guid.NewGuid());

        // Verificar
        Assert.Equal(EstadoConsultaProyecto.NoEncontrado, resultado.Estado);
    }

    [Fact]
    public async Task Lectura_ProyectoObtener_AjenoDevuelveSinPermiso()
    {
        // Preparar
        Guid creador = Guid.NewGuid();
        using var contexto = CrearContexto();
        Proyecto proyecto = CrearProyecto(creador, "Proyecto");
        contexto.Proyectos.Add(proyecto);
        await contexto.SaveChangesAsync();
        var servicio = new ServicioProyectos(contexto, CrearServicioPermisos());

        // Actuar
        ResultadoObtenerProyecto resultado = await servicio.ObtenerAsync(
            Guid.NewGuid(), false, proyecto.Id);

        // Verificar
        Assert.Equal(EstadoConsultaProyecto.SinPermiso, resultado.Estado);
    }

    [Fact]
    public async Task Lectura_ProyectoObtener_PropioDevuelveExitoso()
    {
        // Preparar
        Guid creador = Guid.NewGuid();
        using var contexto = CrearContexto();
        Proyecto proyecto = CrearProyecto(creador, "Proyecto");
        contexto.Proyectos.Add(proyecto);
        await contexto.SaveChangesAsync();
        var servicio = new ServicioProyectos(contexto, CrearServicioPermisos());

        // Actuar
        ResultadoObtenerProyecto resultado = await servicio.ObtenerAsync(
            creador, false, proyecto.Id);

        // Verificar
        Assert.Equal(EstadoConsultaProyecto.Exitoso, resultado.Estado);
        Assert.Equal(proyecto.Id, resultado.Proyecto!.Id);
    }

    [Fact]
    public async Task Lectura_ProgresoProyecto_PropioDevuelveCiudad()
    {
        Guid creador = Guid.NewGuid();
        using var contexto = CrearContexto();
        Proyecto proyecto = CrearProyecto(creador, "Proyecto");
        proyecto.Ciudad = "Córdoba";
        contexto.Proyectos.Add(proyecto);
        await contexto.SaveChangesAsync();
        var servicio = new ServicioProyectos(contexto, CrearServicioPermisos());

        ResultadoProgresoProyecto resultado = await servicio.ObtenerProgresoAsync(
            creador, false, proyecto.Id);

        Assert.Equal(EstadoConsultaProyecto.Exitoso, resultado.Estado);
        Assert.Equal("Córdoba", resultado.Ciudad);
    }

    [Fact]
    public async Task Lectura_ProgresoProyecto_SinCiudadDevuelveCiudadNula()
    {
        Guid creador = Guid.NewGuid();
        using var contexto = CrearContexto();
        Proyecto proyecto = CrearProyecto(creador, "Proyecto");
        contexto.Proyectos.Add(proyecto);
        await contexto.SaveChangesAsync();
        var servicio = new ServicioProyectos(contexto, CrearServicioPermisos());

        ResultadoProgresoProyecto resultado = await servicio.ObtenerProgresoAsync(
            creador, false, proyecto.Id);

        Assert.Equal(EstadoConsultaProyecto.Exitoso, resultado.Estado);
        Assert.Null(resultado.Ciudad);
    }

    [Fact]
    public async Task Lectura_ProgresoProyecto_AjenoConCiudadDevuelveSinPermiso()
    {
        Guid creador = Guid.NewGuid();
        using var contexto = CrearContexto();
        Proyecto proyecto = CrearProyecto(creador, "Proyecto");
        proyecto.Ciudad = "Córdoba";
        contexto.Proyectos.Add(proyecto);
        await contexto.SaveChangesAsync();
        var servicio = new ServicioProyectos(contexto, CrearServicioPermisos());

        ResultadoProgresoProyecto resultado = await servicio.ObtenerProgresoAsync(
            Guid.NewGuid(), false, proyecto.Id);

        Assert.Equal(EstadoConsultaProyecto.SinPermiso, resultado.Estado);
        Assert.Null(resultado.Ciudad);
    }

    [Fact]
    public void Lectura_Paginacion_ValidaPorDefectoYRechazaValoresInvalidos()
    {
        // Preparar: los valores llegan directamente al validador

        // Actuar
        var paginaCero = Paginacion.Validar(0, 20);
        var tamanoCero = Paginacion.Validar(1, 0);
        var tamanoExcesivo = Paginacion.Validar(1, 101);
        var valoresPorDefecto = Paginacion.Validar(null, null);

        // Verificar
        Assert.False(paginaCero.Valido);
        Assert.False(tamanoCero.Valido);
        Assert.False(tamanoExcesivo.Valido);
        Assert.True(valoresPorDefecto.Valido);
        Assert.Equal(1, valoresPorDefecto.Pagina);
        Assert.Equal(Paginacion.PorDefecto, valoresPorDefecto.Tamano);
    }

    private static Proyecto CrearProyecto(
        Guid idUsuario,
        string nombre,
        DateTime? fechaCreacion = null)
    {
        return new Proyecto
        {
            Id = Guid.NewGuid(),
            Nombre = nombre,
            UsuarioCreadorId = idUsuario,
            FechaCreacion = fechaCreacion ?? DateTime.UtcNow
        };
    }

    private static NegocioDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<NegocioDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new NegocioDbContext(opciones);
    }

    private static ServicioSolicitudesPermiso CrearServicioPermisos()
    {
        var opciones = new DbContextOptionsBuilder<ContextoGestionPermisos>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ServicioSolicitudesPermiso(new ContextoGestionPermisos(opciones));
    }
}
