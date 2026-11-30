using System.Reflection;
using GestorTareas.Auditoria;
using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Pruebas.Auditoria;

public sealed class ConsultaAuditoriaPruebas
{
    [Fact]
    public async Task RF_AUD_07_EstandarConsulta_NoEstaAutorizadoYNoRecibeDatos()
    {
        // Preparar
        using var contexto = CrearContexto();
        contexto.RegistrosAuditoria.Add(CrearRegistro(Guid.NewGuid(), "Aprobar", "SolicitudPermiso"));
        await contexto.SaveChangesAsync();
        var servicio = new ServicioConsultaAuditoria(contexto);

        // Actuar
        ResultadoConsultaAuditoria resultado = await servicio.ConsultarAsync(
            false, null, null, null, null);

        // Verificar
        Assert.Equal(EstadoConsultaAuditoria.NoAutorizado, resultado.Estado);
        Assert.Empty(resultado.Registros);
        Assert.NotNull(resultado.Error);
    }

    [Fact]
    public async Task RF_AUD_07_AdministradorConsultaSinFiltros_RecibeTodosDelMasRecienteAlMasAntiguo()
    {
        // Preparar
        using var contexto = CrearContexto();
        DateTime fechaAntigua = Fecha(2026, 1, 1, 8);
        DateTime fechaIntermedia = Fecha(2026, 1, 2, 8);
        DateTime fechaReciente = Fecha(2026, 1, 3, 8);
        Guid idAntiguo = Guid.NewGuid();
        Guid idIntermedio = Guid.NewGuid();
        Guid idReciente = Guid.NewGuid();
        contexto.RegistrosAuditoria.AddRange(
            CrearRegistro(Guid.NewGuid(), "A", "Entidad", idAntiguo, fechaAntigua),
            CrearRegistro(Guid.NewGuid(), "B", "Entidad", idIntermedio, fechaIntermedia),
            CrearRegistro(Guid.NewGuid(), "C", "Entidad", idReciente, fechaReciente));
        await contexto.SaveChangesAsync();
        var servicio = new ServicioConsultaAuditoria(contexto);

        // Actuar
        ResultadoConsultaAuditoria resultado = await servicio.ConsultarAsync(
            true, null, null, null, null);

        // Verificar
        Assert.Equal(EstadoConsultaAuditoria.Exitoso, resultado.Estado);
        Assert.Equal(3, resultado.Registros.Count);
        Assert.Equal(
            new[] { idReciente, idIntermedio, idAntiguo },
            resultado.Registros.Select(registro => Guid.Parse(registro.EntidadId)));
    }

    [Fact]
    public async Task RF_AUD_07_FiltroPorUsuario_DevuelveSoloLosRegistrosDeCadaUsuario()
    {
        // Preparar
        using var contexto = CrearContexto();
        Guid usuarioUno = Guid.NewGuid();
        Guid usuarioDos = Guid.NewGuid();
        contexto.RegistrosAuditoria.AddRange(
            CrearRegistro(usuarioUno, "A", "Entidad"),
            CrearRegistro(usuarioUno, "B", "Entidad"),
            CrearRegistro(usuarioDos, "C", "Entidad"));
        await contexto.SaveChangesAsync();
        var servicio = new ServicioConsultaAuditoria(contexto);

        // Actuar
        ResultadoConsultaAuditoria resultadoUno = await servicio.ConsultarAsync(
            true, usuarioUno.ToString(), null, null, null);
        ResultadoConsultaAuditoria resultadoDos = await servicio.ConsultarAsync(
            true, usuarioDos.ToString(), null, null, null);

        // Verificar
        Assert.Equal(EstadoConsultaAuditoria.Exitoso, resultadoUno.Estado);
        Assert.Equal(2, resultadoUno.Registros.Count);
        Assert.All(resultadoUno.Registros, registro => Assert.Equal(usuarioUno, registro.UsuarioId));
        Assert.Single(resultadoDos.Registros);
        Assert.All(resultadoDos.Registros, registro => Assert.Equal(usuarioDos, registro.UsuarioId));
    }

    [Fact]
    public async Task RF_AUD_07_FiltroPorEntidad_DevuelveSoloLaEntidadSolicitada()
    {
        // Preparar
        using var contexto = CrearContexto();
        contexto.RegistrosAuditoria.AddRange(
            CrearRegistro(Guid.NewGuid(), "A", "Usuario"),
            CrearRegistro(Guid.NewGuid(), "B", "Documento"),
            CrearRegistro(Guid.NewGuid(), "C", "Usuario"));
        await contexto.SaveChangesAsync();
        var servicio = new ServicioConsultaAuditoria(contexto);

        // Actuar
        ResultadoConsultaAuditoria resultado = await servicio.ConsultarAsync(
            true, null, "Usuario", null, null);

        // Verificar
        Assert.Equal(EstadoConsultaAuditoria.Exitoso, resultado.Estado);
        Assert.Equal(2, resultado.Registros.Count);
        Assert.All(resultado.Registros, registro => Assert.Equal("Usuario", registro.Entidad));
    }

    [Fact]
    public async Task RF_AUD_07_RangoDeFechas_HastaIncluyeUltimoSegundoYExcluyeLimites()
    {
        // Preparar
        using var contexto = CrearContexto();
        DateTime fechaAntesDeDesde = Fecha(2026, 2, 9, 23, 59, 59);
        DateTime fechaIncluida = Fecha(2026, 2, 10, 23, 59, 59);
        DateTime fechaFuera = Fecha(2026, 2, 11, 0, 0, 0);
        Guid idAntes = Guid.NewGuid();
        Guid idIncluido = Guid.NewGuid();
        Guid idFuera = Guid.NewGuid();
        contexto.RegistrosAuditoria.AddRange(
            CrearRegistro(Guid.NewGuid(), "Antes", "Entidad", idAntes, fechaAntesDeDesde),
            CrearRegistro(Guid.NewGuid(), "Incluido", "Entidad", idIncluido, fechaIncluida),
            CrearRegistro(Guid.NewGuid(), "Fuera", "Entidad", idFuera, fechaFuera));
        await contexto.SaveChangesAsync();
        var servicio = new ServicioConsultaAuditoria(contexto);

        // Actuar
        ResultadoConsultaAuditoria resultado = await servicio.ConsultarAsync(
            true, null, null, "2026-02-10", "2026-02-10");

        // Verificar
        Assert.Equal(EstadoConsultaAuditoria.Exitoso, resultado.Estado);
        var registro = Assert.Single(resultado.Registros);
        Assert.Equal(idIncluido.ToString(), registro.EntidadId);
    }

    [Fact]
    public async Task RF_AUD_07_FiltrosCombinados_AplicaTodosConAND()
    {
        // Preparar
        using var contexto = CrearContexto();
        Guid usuarioObjetivo = Guid.NewGuid();
        DateTime fechaIncluida = Fecha(2026, 3, 15, 12);
        contexto.RegistrosAuditoria.AddRange(
            CrearRegistro(usuarioObjetivo, "Coincide", "Documento", Guid.NewGuid(), fechaIncluida),
            CrearRegistro(usuarioObjetivo, "EntidadIncorrecta", "Usuario", Guid.NewGuid(), fechaIncluida),
            CrearRegistro(Guid.NewGuid(), "UsuarioIncorrecto", "Documento", Guid.NewGuid(), fechaIncluida),
            CrearRegistro(usuarioObjetivo, "FechaIncorrecta", "Documento", Guid.NewGuid(), Fecha(2026, 3, 16, 12)));
        await contexto.SaveChangesAsync();
        var servicio = new ServicioConsultaAuditoria(contexto);

        // Actuar
        ResultadoConsultaAuditoria resultado = await servicio.ConsultarAsync(
            true, usuarioObjetivo.ToString(), "Documento", "2026-03-15", "2026-03-15");

        // Verificar
        Assert.Equal(EstadoConsultaAuditoria.Exitoso, resultado.Estado);
        var registro = Assert.Single(resultado.Registros);
        Assert.Equal("Coincide", registro.Accion);
        Assert.Equal(usuarioObjetivo, registro.UsuarioId);
        Assert.Equal("Documento", registro.Entidad);
    }

    [Fact]
    public async Task RF_AUD_07_FiltroUsuarioInvalido_RechazaControladamente()
    {
        // Preparar
        using var contexto = CrearContexto();
        var servicio = new ServicioConsultaAuditoria(contexto);

        // Actuar
        ResultadoConsultaAuditoria resultado = await servicio.ConsultarAsync(
            true, "no-es-un-guid", null, null, null);

        // Verificar
        Assert.Equal(EstadoConsultaAuditoria.FiltroInvalido, resultado.Estado);
        Assert.Empty(resultado.Registros);
        Assert.NotNull(resultado.Error);
    }

    [Fact]
    public async Task RF_AUD_07_FechaMalEscrita_RechazaControladamente()
    {
        // Preparar
        using var contexto = CrearContexto();
        var servicio = new ServicioConsultaAuditoria(contexto);

        // Actuar
        ResultadoConsultaAuditoria resultado = await servicio.ConsultarAsync(
            true, null, null, "15-03-2026", null);

        // Verificar
        Assert.Equal(EstadoConsultaAuditoria.FiltroInvalido, resultado.Estado);
        Assert.Empty(resultado.Registros);
        Assert.NotNull(resultado.Error);
    }

    [Fact]
    public async Task RF_AUD_07_DesdeMayorQueHasta_RechazaControladamente()
    {
        // Preparar
        using var contexto = CrearContexto();
        var servicio = new ServicioConsultaAuditoria(contexto);

        // Actuar
        ResultadoConsultaAuditoria resultado = await servicio.ConsultarAsync(
            true, null, null, "2026-03-20", "2026-03-19");

        // Verificar
        Assert.Equal(EstadoConsultaAuditoria.FiltroInvalido, resultado.Estado);
        Assert.Empty(resultado.Registros);
        Assert.NotNull(resultado.Error);
    }

    [Fact]
    public void RF_AUD_06_EnsambladoAuditoria_NoExponeEdicionBorradoNiSettersMutables()
    {
        // Preparar
        Assembly ensamblado = typeof(RegistroAuditoria).Assembly;
        string[] nombresProhibidos =
        [
            "Editar", "Actualizar", "Modificar", "Eliminar", "Borrar",
            "Update", "Delete", "Remove"
        ];

        // Actuar
        Type[] tiposPublicos = ensamblado.GetExportedTypes();
        MethodInfo[] metodosPublicos = tiposPublicos
            .SelectMany(tipo => tipo.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            .Where(metodo => metodo.DeclaringType?.Assembly == ensamblado)
            .ToArray();
        PropertyInfo[] propiedadesDeRegistro = typeof(RegistroAuditoria)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance);

        // Verificar
        Assert.DoesNotContain(metodosPublicos, metodo =>
            nombresProhibidos.Contains(metodo.Name, StringComparer.OrdinalIgnoreCase));
        Assert.DoesNotContain(propiedadesDeRegistro, propiedad =>
            propiedad.SetMethod is not null && !EsSetterInit(propiedad.SetMethod));
    }

    private static ContextoAuditoria CrearContexto() =>
        new(new DbContextOptionsBuilder<ContextoAuditoria>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static RegistroAuditoria CrearRegistro(
        Guid usuarioId,
        string accion,
        string entidad,
        Guid? entidadId = null,
        DateTime? fechaHora = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Accion = accion,
            Entidad = entidad,
            EntidadId = (entidadId ?? Guid.NewGuid()).ToString(),
            FechaHora = fechaHora ?? DateTime.UtcNow,
            ValorAnterior = "(ninguno)",
            ValorNuevo = "valor"
        };

    private static DateTime Fecha(
        int año,
        int mes,
        int día,
        int hora,
        int minuto = 0,
        int segundo = 0) =>
        new(año, mes, día, hora, minuto, segundo, DateTimeKind.Utc);

    private static bool EsSetterInit(MethodInfo setter)
    {
        return setter.ReturnParameter.GetRequiredCustomModifiers()
            .Contains(typeof(System.Runtime.CompilerServices.IsExternalInit));
    }
}
