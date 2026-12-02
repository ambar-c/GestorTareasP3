using GestorTareas.Notificaciones;
using Microsoft.EntityFrameworkCore;

namespace GestorTareas.Pruebas.Notificaciones;

public sealed class ServicioCorreosPruebas
{
    [Fact]
    public async Task ListarAsync_DevuelveCamposYOrdenPorFechaDescendente()
    {
        using var contexto = CrearContexto();
        DateTime fechaAnterior = DateTime.UtcNow.AddMinutes(-2);
        DateTime fechaPosterior = DateTime.UtcNow.AddMinutes(-1);
        Guid idAnterior = Guid.NewGuid();
        Guid idPosterior = Guid.NewGuid();

        contexto.CorreosEnCola.AddRange(
            new CorreoEnCola
            {
                Id = idAnterior,
                Destinatario = "anterior@correo.com",
                Asunto = "Asunto anterior",
                Cuerpo = "Cuerpo anterior",
                Estado = EstadoCorreo.Pendiente,
                Intentos = 1,
                FechaCreacion = fechaAnterior
            },
            new CorreoEnCola
            {
                Id = idPosterior,
                Destinatario = "posterior@correo.com",
                Asunto = "Asunto posterior",
                Cuerpo = "Cuerpo posterior",
                Estado = EstadoCorreo.Fallido,
                Intentos = 3,
                FechaCreacion = fechaPosterior,
                FechaEnvio = fechaPosterior.AddSeconds(1),
                UltimoError = "Error de prueba"
            });
        await contexto.SaveChangesAsync();

        var resultado = await new ServicioCorreos(contexto).ListarAsync();

        Assert.Equal(2, resultado.Count);
        Assert.Equal(idPosterior, resultado[0].Id);
        Assert.Equal("posterior@correo.com", resultado[0].Destinatario);
        Assert.Equal("Asunto posterior", resultado[0].Asunto);
        Assert.Equal("Fallido", resultado[0].Estado);
        Assert.Equal(3, resultado[0].Intentos);
        Assert.Equal(fechaPosterior, resultado[0].FechaCreacion);
        Assert.Equal(fechaPosterior.AddSeconds(1), resultado[0].FechaEnvio);
        Assert.Equal("Error de prueba", resultado[0].UltimoError);

        Assert.Equal(idAnterior, resultado[1].Id);
        Assert.Equal("Pendiente", resultado[1].Estado);
        Assert.Null(resultado[1].FechaEnvio);
        Assert.Null(resultado[1].UltimoError);
    }

    private static ContextoNotificaciones CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoNotificaciones>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ContextoNotificaciones(opciones);
    }
}
