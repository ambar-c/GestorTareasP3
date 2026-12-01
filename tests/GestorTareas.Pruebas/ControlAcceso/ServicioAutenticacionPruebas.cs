using GestorTareas.ControlAcceso;
using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Pruebas.ControlAcceso;

public class ServicioAutenticacionPruebas
{
    [Fact]
    public async Task Lectura_IniciarSesion_BloqueoVencidoYContrasenaIncorrecta_ReiniciaContador()
    {
        // Preparar
        var opciones = new DbContextOptionsBuilder<ContextoControlAcceso>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var contexto = new ContextoControlAcceso(opciones);
        (byte[] sal, byte[] hash) = HasheadorContrasena.Hashear("Contraseña correcta 123!");
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nombre = "Usuario activo",
            Correo = "activo@ejemplo.com",
            Sal = sal,
            HashContrasena = hash,
            Activo = true,
            FallosInicioSesion = 5,
            BloqueadoHasta = DateTime.UtcNow.AddMinutes(-1)
        };
        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
        var servicio = new ServicioAutenticacion(contexto, new ServicioSesion(contexto));

        // Actuar
        ResultadoInicioSesion resultado = await servicio.IniciarSesionAsync(
            usuario.Correo,
            "Contraseña incorrecta 123!");

        // Verificar
        Usuario usuarioGuardado = await contexto.Usuarios.SingleAsync();
        Assert.Equal(EstadoInicioSesion.CredencialesInvalidas, resultado.Estado);
        Assert.Equal(1, usuarioGuardado.FallosInicioSesion);
        Assert.Null(usuarioGuardado.BloqueadoHasta);
    }
}
