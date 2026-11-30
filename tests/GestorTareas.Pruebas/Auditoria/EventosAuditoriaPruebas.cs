using System.Text;
using GestorTareas.Auditoria;
using GestorTareas.ControlAcceso;
using GestorTareas.Documentos;
using GestorTareas.Documentos.Entidades;
using GestorTareas.GestionPermisos;
using GestorTareas.GestionPermisos.Entidades;
using GestorTareas.GestionPermisos.Estados;
using GestorTareas.GestionPermisos.Permisos;
using GestorTareas.Notificaciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

namespace GestorTareas.Pruebas.Auditoria;

public sealed class EventosAuditoriaPruebas
{
    [Fact]
    public async Task RF_AUD_02_AprobarSolicitud_RegistraQuienAproboYValores()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idSolicitud = Guid.NewGuid();
        Guid idSolicitante = Guid.NewGuid();
        Guid idAdministrador = Guid.NewGuid();
        DateTime antes;
        DateTime despues;

        using var contexto = CrearContextoPermisos(nombreBase);
        contexto.SolicitudesPermiso.Add(new SolicitudPermiso
        {
            Id = idSolicitud,
            IdSolicitante = idSolicitante,
            PermisoSolicitado = Permiso.CrearProyecto,
            Estado = EstadoSolicitudPermiso.Pendiente,
            FechaCreacion = DateTime.UtcNow
        });
        await contexto.SaveChangesAsync();
        var servicio = new ServicioSolicitudesPermiso(contexto);

        // Actuar
        antes = DateTime.UtcNow;
        var resultado = await servicio.AprobarAsync(idSolicitud, idAdministrador);
        despues = DateTime.UtcNow;

        // Verificar
        Assert.Equal(EstadoResolucionSolicitudPermiso.Exitoso, resultado.Estado);
        var registro = await UnicoRegistroAsync(contexto);
        VerificarRegistro(registro, idAdministrador, "Aprobar", "SolicitudPermiso", idSolicitud,
            antes, despues, "Pendiente", "Aprobada");
    }

    [Fact]
    public async Task RF_AUD_02_RechazarSolicitud_RegistraMotivoEnValorNuevo()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idSolicitud = Guid.NewGuid();
        Guid idAdministrador = Guid.NewGuid();
        const string motivo = "No cumple los requisitos";
        DateTime antes;
        DateTime despues;

        using var contexto = CrearContextoPermisos(nombreBase);
        contexto.SolicitudesPermiso.Add(new SolicitudPermiso
        {
            Id = idSolicitud,
            IdSolicitante = Guid.NewGuid(),
            PermisoSolicitado = Permiso.CrearProyecto,
            Estado = EstadoSolicitudPermiso.Pendiente,
            FechaCreacion = DateTime.UtcNow
        });
        await contexto.SaveChangesAsync();
        var servicio = new ServicioSolicitudesPermiso(contexto);

        // Actuar
        antes = DateTime.UtcNow;
        var resultado = await servicio.RechazarAsync(idSolicitud, idAdministrador, motivo);
        despues = DateTime.UtcNow;

        // Verificar
        Assert.Equal(EstadoResolucionSolicitudPermiso.Exitoso, resultado.Estado);
        var registro = await UnicoRegistroAsync(contexto);
        VerificarRegistro(registro, idAdministrador, "Rechazar", "SolicitudPermiso", idSolicitud,
            antes, despues, "Pendiente", $"Rechazada; motivo: {motivo}");
    }

    [Fact]
    public async Task RF_AUD_03_SubirDocumento_RegistraMetadatos()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        string carpeta = Path.Combine(Path.GetTempPath(), "GestorTareasPruebas", Guid.NewGuid().ToString());
        Directory.CreateDirectory(carpeta);
        Guid idUsuario = Guid.NewGuid();
        const string nombre = "informe.txt";
        const string tipo = "text/plain";
        byte[] contenido = Encoding.UTF8.GetBytes("Contenido de prueba");
        DateTime antes;
        DateTime despues;

        try
        {
            using var contexto = CrearContextoDocumentos(nombreBase);
            var servicio = new ServicioDocumentos(contexto, new OpcionesAlmacenamientoDocumentos(carpeta));

            // Actuar
            await using var archivo = new MemoryStream(contenido);
            antes = DateTime.UtcNow;
            var resultado = await servicio.SubirAsync(idUsuario, nombre, tipo, archivo);
            despues = DateTime.UtcNow;

            // Verificar
            Assert.True(resultado.Exito);
            Assert.NotNull(resultado.Documento);
            var documento = resultado.Documento!;
            var registro = await UnicoRegistroAsync(contexto);
            VerificarRegistro(registro, idUsuario, "SubirDocumento", "Documento", documento.Id,
                antes, despues, "(ninguno)",
                "{\"nombre\":\"informe.txt\",\"tipo\":\"text/plain\",\"tamano\":19}");
        }
        finally
        {
            if (Directory.Exists(carpeta))
            {
                Directory.Delete(carpeta, true);
            }
        }
    }

    [Fact]
    public async Task RF_AUD_03_EliminarDocumento_RegistraCambioLogico()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idDocumento = Guid.NewGuid();
        Guid idUsuario = Guid.NewGuid();
        DateTime antes;
        DateTime despues;

        using var contexto = CrearContextoDocumentos(nombreBase);
        contexto.Documentos.Add(new Documento
        {
            Id = idDocumento,
            NombreOriginal = "informe.txt",
            TipoContenido = "text/plain",
            TamanoBytes = 10,
            FechaSubida = DateTime.UtcNow,
            IdUsuarioPropietario = idUsuario,
            NombreAlmacenado = "archivo",
            Eliminado = false
        });
        await contexto.SaveChangesAsync();
        var servicio = new ServicioDocumentos(
            contexto,
            new OpcionesAlmacenamientoDocumentos(Path.GetTempPath()));

        // Actuar
        antes = DateTime.UtcNow;
        var resultado = await servicio.EliminarAsync(idUsuario, false, idDocumento);
        despues = DateTime.UtcNow;

        // Verificar
        Assert.True(resultado.Exito);
        var registro = await UnicoRegistroAsync(contexto);
        VerificarRegistro(registro, idUsuario, "EliminarDocumento", "Documento", idDocumento,
            antes, despues, "Eliminado=false", "Eliminado=true");
    }

    [Fact]
    public async Task RF_AUD_04_CambiarRol_RegistraRolesAnteriorYNuevo()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idAdministrador = Guid.NewGuid();
        Guid idUsuario = Guid.NewGuid();
        DateTime antes;
        DateTime despues;

        using var contexto = CrearContextoControlAcceso(nombreBase);
        contexto.Usuarios.Add(CrearUsuario(idUsuario, Rol.Estandar));
        await contexto.SaveChangesAsync();
        var servicio = CrearServicioUsuarios(contexto);

        // Actuar
        antes = DateTime.UtcNow;
        var resultado = await servicio.CambiarRolAsync(idAdministrador, idUsuario, Rol.Administrador);
        despues = DateTime.UtcNow;

        // Verificar
        Assert.Equal(EstadoCambioRol.Exitoso, resultado.Estado);
        var registro = await UnicoRegistroAsync(contexto);
        VerificarRegistro(registro, idAdministrador, "CambiarRol", "Usuario", idUsuario,
            antes, despues, "Estandar", "Administrador");
    }

    [Fact]
    public async Task RF_AUD_04_DesactivarUsuario_RegistraCambio()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idAdministrador = Guid.NewGuid();
        Guid idUsuario = Guid.NewGuid();
        DateTime antes;
        DateTime despues;

        using var contexto = CrearContextoControlAcceso(nombreBase);
        contexto.Usuarios.Add(CrearUsuario(idUsuario, Rol.Estandar));
        await contexto.SaveChangesAsync();
        var servicio = CrearServicioUsuarios(contexto);

        // Actuar
        antes = DateTime.UtcNow;
        var resultado = await servicio.DesactivarAsync(idAdministrador, idUsuario);
        despues = DateTime.UtcNow;

        // Verificar
        Assert.Equal(EstadoCambioEstadoUsuario.Exitoso, resultado.Estado);
        var registro = await UnicoRegistroAsync(contexto);
        VerificarRegistro(registro, idAdministrador, "Desactivar", "Usuario", idUsuario,
            antes, despues, "Desactivado=false", "Desactivado=true");
    }

    [Fact]
    public async Task RF_AUD_04_ReactivarUsuario_RegistraCambio()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idAdministrador = Guid.NewGuid();
        Guid idUsuario = Guid.NewGuid();
        DateTime antes;
        DateTime despues;

        using var contexto = CrearContextoControlAcceso(nombreBase);
        var usuario = CrearUsuario(idUsuario, Rol.Estandar);
        usuario.Desactivado = true;
        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
        var servicio = CrearServicioUsuarios(contexto);

        // Actuar
        antes = DateTime.UtcNow;
        var resultado = await servicio.ReactivarAsync(idAdministrador, idUsuario);
        despues = DateTime.UtcNow;

        // Verificar
        Assert.Equal(EstadoCambioEstadoUsuario.Exitoso, resultado.Estado);
        var registro = await UnicoRegistroAsync(contexto);
        VerificarRegistro(registro, idAdministrador, "Reactivar", "Usuario", idUsuario,
            antes, despues, "Desactivado=true", "Desactivado=false");
    }

    [Fact]
    public async Task RF_AUD_05_RestablecerContrasenaConCodigo_NoGuardaSecretos()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idUsuario = Guid.NewGuid();
        const string contrasenaNueva = "NuevaClave123!";
        string codigo = GeneradorTokenActivacion.Generar().Token;
        using var contexto = CrearContextoControlAcceso(nombreBase);
        var usuario = CrearUsuario(idUsuario, Rol.Estandar);
        contexto.Usuarios.Add(usuario);
        contexto.CodigosRecuperacion.Add(new CodigoRecuperacion
        {
            Id = Guid.NewGuid(),
            UsuarioId = idUsuario,
            HashCodigo = GeneradorTokenActivacion.Hashear(codigo),
            FechaEmision = DateTime.UtcNow,
            FechaVencimiento = DateTime.UtcNow.AddMinutes(30),
            Usado = false
        });
        await contexto.SaveChangesAsync();
        byte[] hashAnterior = usuario.HashContrasena;
        DateTime antes = DateTime.UtcNow;
        var servicio = CrearServicioRecuperacion(contexto);

        // Actuar
        var resultado = await servicio.RestablecerAsync(codigo, contrasenaNueva);
        DateTime despues = DateTime.UtcNow;

        // Verificar
        Assert.True(resultado.Estado == EstadoRestablecimiento.Exitoso);
        var registro = await UnicoRegistroAsync(contexto);
        VerificarRegistro(registro, idUsuario, "RestablecerContrasenaPropia", "Usuario", idUsuario,
            antes, despues, "[no se guarda]", "[no se guarda]");
        AssertNoContieneSecretos(registro, contrasenaNueva, codigo, usuario.HashContrasena, hashAnterior);
    }

    [Fact]
    public async Task RF_AUD_05_CambiarContrasenaConSesion_NoGuardaSecretos()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idUsuario = Guid.NewGuid();
        const string contrasenaActual = "Actual123!";
        const string contrasenaNueva = "Nueva123!";
        using var contexto = CrearContextoControlAcceso(nombreBase);
        var usuario = CrearUsuario(idUsuario, Rol.Estandar, contrasenaActual);
        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
        byte[] hashAnterior = usuario.HashContrasena;
        DateTime antes = DateTime.UtcNow;
        var servicio = new ServicioContrasenas(contexto, new ServicioSesion(contexto));

        // Actuar
        var resultado = await servicio.CambiarAsync(idUsuario, contrasenaActual, contrasenaNueva);
        DateTime despues = DateTime.UtcNow;

        // Verificar
        Assert.True(resultado.Exitoso);
        var registro = await UnicoRegistroAsync(contexto);
        VerificarRegistro(registro, idUsuario, "RestablecerContrasenaPropia", "Usuario", idUsuario,
            antes, despues, "[no se guarda]", "[no se guarda]");
        AssertNoContieneSecretos(registro, contrasenaNueva, null, usuario.HashContrasena, hashAnterior);
    }

    [Fact]
    public async Task RF_AUD_05_RestablecimientoForzado_NoGuardaCodigoNiSecretos()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idAdministrador = Guid.NewGuid();
        Guid idUsuario = Guid.NewGuid();
        using var contexto = CrearContextoControlAcceso(nombreBase);
        contexto.Usuarios.Add(CrearUsuario(idUsuario, Rol.Estandar));
        await contexto.SaveChangesAsync();
        var cola = new ColaCorreosPrueba();
        var servicio = CrearServicioUsuarios(contexto, cola);
        DateTime antes = DateTime.UtcNow;

        // Actuar
        var resultado = await servicio.ForzarRestablecimientoAsync(idAdministrador, idUsuario);
        DateTime despues = DateTime.UtcNow;

        // Verificar
        Assert.Equal(EstadoRestablecimientoForzado.Exitoso, resultado.Estado);
        Assert.NotNull(cola.Cuerpo);
        const string prefijoCodigo = "Tu código de recuperación es: ";
        int inicioCodigo = cola.Cuerpo!.IndexOf(prefijoCodigo, StringComparison.Ordinal) + prefijoCodigo.Length;
        string codigo = cola.Cuerpo[inicioCodigo..].Split('\n')[0].Trim();
        var usuario = await contexto.Usuarios.SingleAsync(usuario => usuario.Id == idUsuario);
        var registro = await UnicoRegistroAsync(contexto);
        VerificarRegistro(registro, idAdministrador, "RestablecerContrasenaAdministrador", "Usuario", idUsuario,
            antes, despues, "[no se guarda]", "[no se guarda]");
        AssertNoContieneSecretos(registro, null, codigo, usuario.HashContrasena);
    }

    [Fact]
    public async Task RF_AUD_02_AprobarSolicitudNoPendiente_NoRegistra()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idSolicitud = Guid.NewGuid();
        using var contexto = CrearContextoPermisos(nombreBase);
        contexto.SolicitudesPermiso.Add(new SolicitudPermiso
        {
            Id = idSolicitud,
            IdSolicitante = Guid.NewGuid(),
            PermisoSolicitado = Permiso.CrearProyecto,
            Estado = EstadoSolicitudPermiso.Rechazada,
            FechaCreacion = DateTime.UtcNow
        });
        await contexto.SaveChangesAsync();
        var servicio = new ServicioSolicitudesPermiso(contexto);

        // Actuar
        var resultado = await servicio.AprobarAsync(idSolicitud, Guid.NewGuid());

        // Verificar
        Assert.Equal(EstadoResolucionSolicitudPermiso.TransicionNoValida, resultado.Estado);
        Assert.Empty(await contexto.Set<RegistroAuditoria>().ToListAsync());
    }

    [Fact]
    public async Task RF_AUD_02_RechazarSinMotivo_NoRegistra()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        Guid idSolicitud = Guid.NewGuid();
        using var contexto = CrearContextoPermisos(nombreBase);
        contexto.SolicitudesPermiso.Add(new SolicitudPermiso
        {
            Id = idSolicitud,
            IdSolicitante = Guid.NewGuid(),
            PermisoSolicitado = Permiso.CrearProyecto,
            Estado = EstadoSolicitudPermiso.Pendiente,
            FechaCreacion = DateTime.UtcNow
        });
        await contexto.SaveChangesAsync();
        var servicio = new ServicioSolicitudesPermiso(contexto);

        // Actuar
        var resultado = await servicio.RechazarAsync(idSolicitud, Guid.NewGuid(), " ");

        // Verificar
        Assert.Equal(EstadoResolucionSolicitudPermiso.MotivoRechazoInvalido, resultado.Estado);
        Assert.Empty(await contexto.Set<RegistroAuditoria>().ToListAsync());
    }

    [Fact]
    public async Task RF_AUD_05_RestablecerCodigoInvalido_NoRegistra()
    {
        // Preparar
        string nombreBase = Guid.NewGuid().ToString();
        using var contexto = CrearContextoControlAcceso(nombreBase);
        var servicio = CrearServicioRecuperacion(contexto);

        // Actuar
        var resultado = await servicio.RestablecerAsync("codigo-invalido", "NuevaClave123!");

        // Verificar
        Assert.Equal(EstadoRestablecimiento.CodigoInvalido, resultado.Estado);
        Assert.Empty(await contexto.Set<RegistroAuditoria>().ToListAsync());
    }

    private static ContextoControlAcceso CrearContextoControlAcceso(string nombreBase) =>
        new(new DbContextOptionsBuilder<ContextoControlAcceso>()
            .UseInMemoryDatabase(nombreBase)
            .ConfigureWarnings(opciones => opciones.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options);

    private static ContextoGestionPermisos CrearContextoPermisos(string nombreBase) =>
        new(new DbContextOptionsBuilder<ContextoGestionPermisos>()
            .UseInMemoryDatabase(nombreBase)
            .Options);

    private static ContextoDocumentos CrearContextoDocumentos(string nombreBase) =>
        new(new DbContextOptionsBuilder<ContextoDocumentos>()
            .UseInMemoryDatabase(nombreBase)
            .Options);

    private static Usuario CrearUsuario(
        Guid id,
        Rol rol,
        string contrasena = "Anterior123!")
    {
        (byte[] sal, byte[] hash) = HasheadorContrasena.Hashear(contrasena);
        return new Usuario
        {
            Id = id,
            Nombre = "Usuario de prueba",
            Correo = $"{id}@pruebas.local",
            Sal = sal,
            HashContrasena = hash,
            Rol = rol,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };
    }

    private static ServicioUsuarios CrearServicioUsuarios(
        ContextoControlAcceso contexto,
        ColaCorreosPrueba? cola = null)
    {
        var servicioSesion = new ServicioSesion(contexto);
        var servicioContrasenas = new ServicioContrasenas(contexto, servicioSesion);
        var servicioRecuperacion = new ServicioRecuperacion(
            contexto,
            cola ?? new ColaCorreosPrueba(),
            NullLogger<ServicioRecuperacion>.Instance,
            servicioContrasenas);
        return new ServicioUsuarios(
            contexto,
            servicioSesion,
            servicioContrasenas,
            servicioRecuperacion);
    }

    private static ServicioRecuperacion CrearServicioRecuperacion(ContextoControlAcceso contexto) =>
        new(
            contexto,
            new ColaCorreosPrueba(),
            NullLogger<ServicioRecuperacion>.Instance,
            new ServicioContrasenas(contexto, new ServicioSesion(contexto)));

    private static async Task<RegistroAuditoria> UnicoRegistroAsync(DbContext contexto) =>
        await contexto.Set<RegistroAuditoria>().SingleAsync();

    private static void VerificarRegistro(
        RegistroAuditoria registro,
        Guid usuarioId,
        string accion,
        string entidad,
        Guid entidadId,
        DateTime antes,
        DateTime despues,
        string valorAnterior,
        string valorNuevo)
    {
        Assert.Equal(usuarioId, registro.UsuarioId);
        Assert.Equal(accion, registro.Accion);
        Assert.Equal(entidad, registro.Entidad);
        Assert.Equal(entidadId.ToString(), registro.EntidadId);
        Assert.Equal(DateTimeKind.Utc, registro.FechaHora.Kind);
        Assert.InRange(registro.FechaHora, antes, despues);
        Assert.Equal(valorAnterior, registro.ValorAnterior);
        Assert.Equal(valorNuevo, registro.ValorNuevo);
    }

    private static void AssertNoContieneSecretos(
        RegistroAuditoria registro,
        string? contrasena,
        string? codigo,
        params byte[][] hashes)
    {
        string contenido = string.Join('|',
            registro.Id,
            registro.UsuarioId,
            registro.Accion,
            registro.Entidad,
            registro.EntidadId,
            registro.FechaHora,
            registro.ValorAnterior,
            registro.ValorNuevo);

        if (contrasena is not null)
        {
            Assert.DoesNotContain(contrasena, contenido, StringComparison.Ordinal);
        }

        if (codigo is not null)
        {
            Assert.DoesNotContain(codigo, contenido, StringComparison.Ordinal);
        }

        foreach (byte[] hash in hashes)
        {
            Assert.DoesNotContain(Convert.ToBase64String(hash), contenido, StringComparison.Ordinal);
        }
    }

    private sealed class ColaCorreosPrueba : IColaCorreos
    {
        public string? Cuerpo { get; private set; }

        public Task EncolarAsync(string destinatario, string asunto, string cuerpo)
        {
            Cuerpo = cuerpo;
            return Task.CompletedTask;
        }
    }
}
