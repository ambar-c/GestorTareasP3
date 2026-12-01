using GestorTareas.ControlAcceso;
using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Pruebas.ControlAcceso;

public class ServicioSesionPruebas
{
    [Fact]
    public async Task Lectura_CrearSesion_LimpiaSesionesVencidasYRevocadasSoloDelUsuario()
    {
        // Preparar
        var opciones = new DbContextOptionsBuilder<ContextoControlAcceso>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var contexto = new ContextoControlAcceso(opciones);
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nombre = "Usuario activo",
            Correo = "usuario@ejemplo.com",
            Activo = true
        };
        var otroUsuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nombre = "Otro usuario",
            Correo = "otro@ejemplo.com",
            Activo = true
        };
        (string tokenVigente, byte[] hashVigente) = GeneradorTokenActivacion.Generar();
        (_, byte[] hashVencido) = GeneradorTokenActivacion.Generar();
        (_, byte[] hashRevocado) = GeneradorTokenActivacion.Generar();
        (_, byte[] hashVencidoOtro) = GeneradorTokenActivacion.Generar();
        DateTime ahora = DateTime.UtcNow;
        contexto.Usuarios.AddRange(usuario, otroUsuario);
        contexto.Sesiones.AddRange(
            new Sesion
            {
                Id = Guid.NewGuid(),
                HashToken = hashVencido,
                UsuarioId = usuario.Id,
                FechaEmision = ahora.AddHours(-2),
                FechaVencimiento = ahora.AddMinutes(-1)
            },
            new Sesion
            {
                Id = Guid.NewGuid(),
                HashToken = hashRevocado,
                UsuarioId = usuario.Id,
                FechaEmision = ahora.AddHours(-1),
                FechaVencimiento = ahora.AddHours(1),
                Revocada = true
            },
            new Sesion
            {
                Id = Guid.NewGuid(),
                HashToken = hashVigente,
                UsuarioId = usuario.Id,
                FechaEmision = ahora.AddMinutes(-5),
                FechaVencimiento = ahora.AddHours(1)
            },
            new Sesion
            {
                Id = Guid.NewGuid(),
                HashToken = hashVencidoOtro,
                UsuarioId = otroUsuario.Id,
                FechaEmision = ahora.AddHours(-2),
                FechaVencimiento = ahora.AddMinutes(-1)
            });
        await contexto.SaveChangesAsync();
        var servicio = new ServicioSesion(contexto);

        // Actuar
        (string tokenNuevo, DateTime _) = await servicio.CrearAsync(usuario.Id);

        // Verificar
        List<Sesion> sesionesUsuario = await contexto.Sesiones
            .Where(sesion => sesion.UsuarioId == usuario.Id)
            .ToListAsync();
        Sesion sesionVigente = Assert.Single(
            sesionesUsuario,
            sesion => sesion.HashToken.SequenceEqual(hashVigente));
        Assert.Equal(2, sesionesUsuario.Count);
        Assert.Contains(
            sesionesUsuario,
            sesion => sesion.HashToken.SequenceEqual(
                GeneradorTokenActivacion.Hashear(tokenNuevo)));
        Assert.False(sesionVigente.Revocada);
        Assert.True(sesionVigente.FechaVencimiento > DateTime.UtcNow);
        Assert.Same(usuario, await servicio.ObtenerUsuarioActualAsync(tokenVigente));
        Assert.Single(await contexto.Sesiones
            .Where(sesion => sesion.UsuarioId == otroUsuario.Id)
            .ToListAsync());
    }
}
