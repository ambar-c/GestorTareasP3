using GestorTareas.Auditoria;
using Microsoft.EntityFrameworkCore;

namespace GestorTareas.ControlAcceso;

public enum EstadoCambioRol
{
    Exitoso,
    UsuarioNoEncontrado,
    MismoUsuario
}

public sealed record ResultadoCambioRol(
    EstadoCambioRol Estado,
    string? Motivo,
    Usuario? Usuario);

public enum EstadoCambioEstadoUsuario
{
    Exitoso,
    UsuarioNoEncontrado,
    MismoUsuario
}

public sealed record ResultadoCambioEstadoUsuario(
    EstadoCambioEstadoUsuario Estado,
    string? Motivo,
    Usuario? Usuario);

public enum EstadoRestablecimientoForzado
{
    Exitoso,
    UsuarioNoEncontrado,
    MismoUsuario
}

public sealed record ResultadoRestablecimientoForzado(
    EstadoRestablecimientoForzado Estado,
    string? Motivo);

public sealed record UsuarioResumen(
    Guid Id,
    string Nombre,
    string Correo,
    Rol Rol,
    bool Activo,
    bool Desactivado);

public sealed class ServicioUsuarios(
    ContextoControlAcceso contexto,
    ServicioSesion servicioSesion,
    ServicioContrasenas servicioContrasenas,
    ServicioRecuperacion servicioRecuperacion)
{
    public async Task<ResultadoCambioRol> CambiarRolAsync(
        Guid idAdministrador,
        Guid idUsuario,
        Rol nuevoRol)
    {
        Usuario? usuario = await contexto.Usuarios
            .SingleOrDefaultAsync(usuario => usuario.Id == idUsuario);

        if (usuario is null)
        {
            return new ResultadoCambioRol(
                EstadoCambioRol.UsuarioNoEncontrado,
                "Usuario no encontrado.",
                null);
        }

        if (idUsuario == idAdministrador)
        {
            return new ResultadoCambioRol(
                EstadoCambioRol.MismoUsuario,
                "No puedes cambiar tu propio rol.",
                null);
        }

        Rol rolAnterior = usuario.Rol;
        usuario.Rol = nuevoRol;
        if (rolAnterior != nuevoRol)
        {
            contexto.RegistrarAuditoria(
                idAdministrador,
                "CambiarRol",
                "Usuario",
                usuario.Id.ToString(),
                rolAnterior.ToString(),
                nuevoRol.ToString());
        }

        await contexto.SaveChangesAsync();

        return new ResultadoCambioRol(
            EstadoCambioRol.Exitoso,
            null,
            usuario);
    }

    public async Task<ResultadoCambioEstadoUsuario> DesactivarAsync(
        Guid idAdministrador,
        Guid idUsuario)
    {
        Usuario? usuario = await contexto.Usuarios
            .SingleOrDefaultAsync(usuario => usuario.Id == idUsuario);

        if (usuario is null)
        {
            return new ResultadoCambioEstadoUsuario(
                EstadoCambioEstadoUsuario.UsuarioNoEncontrado,
                "Usuario no encontrado.",
                null);
        }

        if (idUsuario == idAdministrador)
        {
            return new ResultadoCambioEstadoUsuario(
                EstadoCambioEstadoUsuario.MismoUsuario,
                "No puedes desactivarte a ti mismo.",
                null);
        }

        bool estabaDesactivado = usuario.Desactivado;
        usuario.Desactivado = true;
        if (!estabaDesactivado)
        {
            contexto.RegistrarAuditoria(
                idAdministrador,
                "Desactivar",
                "Usuario",
                usuario.Id.ToString(),
                "Desactivado=false",
                "Desactivado=true");
        }

        await contexto.SaveChangesAsync();
        await servicioSesion.RevocarPorUsuarioAsync(idUsuario);

        return new ResultadoCambioEstadoUsuario(
            EstadoCambioEstadoUsuario.Exitoso,
            null,
            usuario);
    }

    public async Task<ResultadoCambioEstadoUsuario> ReactivarAsync(
        Guid idAdministrador,
        Guid idUsuario)
    {
        Usuario? usuario = await contexto.Usuarios
            .SingleOrDefaultAsync(usuario => usuario.Id == idUsuario);

        if (usuario is null)
        {
            return new ResultadoCambioEstadoUsuario(
                EstadoCambioEstadoUsuario.UsuarioNoEncontrado,
                "Usuario no encontrado.",
                null);
        }

        bool estabaDesactivado = usuario.Desactivado;
        usuario.Desactivado = false;
        if (estabaDesactivado)
        {
            contexto.RegistrarAuditoria(
                idAdministrador,
                "Reactivar",
                "Usuario",
                usuario.Id.ToString(),
                "Desactivado=true",
                "Desactivado=false");
        }

        await contexto.SaveChangesAsync();

        return new ResultadoCambioEstadoUsuario(
            EstadoCambioEstadoUsuario.Exitoso,
            null,
            usuario);
    }

    public Task<List<UsuarioResumen>> ListarAsync()
    {
        return contexto.Usuarios
            .OrderBy(usuario => usuario.Correo)
            .Select(usuario => new UsuarioResumen(
                usuario.Id,
                usuario.Nombre,
                usuario.Correo,
                usuario.Rol,
                usuario.Activo,
                usuario.Desactivado))
            .ToListAsync();
    }

    public Task<string?> ObtenerCorreoAsync(Guid idUsuario)
    {
        return contexto.Usuarios
            .AsNoTracking()
            .Where(usuario => usuario.Id == idUsuario)
            .Select(usuario => (string?)usuario.Correo)
            .SingleOrDefaultAsync();
    }

    public Task<List<UsuarioResumen>> ListarAdministradoresActivosAsync()
    {
        return contexto.Usuarios
            .AsNoTracking()
            .Where(usuario => usuario.Rol == Rol.Administrador
                && usuario.Activo
                && !usuario.Desactivado)
            .OrderBy(usuario => usuario.Correo)
            .Select(usuario => new UsuarioResumen(
                usuario.Id,
                usuario.Nombre,
                usuario.Correo,
                usuario.Rol,
                usuario.Activo,
                usuario.Desactivado))
            .ToListAsync();
    }

    public async Task<ResultadoRestablecimientoForzado> ForzarRestablecimientoAsync(
        Guid idAdministrador,
        Guid idUsuario)
    {
        Usuario? usuario = await contexto.Usuarios
            .SingleOrDefaultAsync(usuario => usuario.Id == idUsuario);

        if (usuario is null)
        {
            return new ResultadoRestablecimientoForzado(
                EstadoRestablecimientoForzado.UsuarioNoEncontrado,
                "Usuario no encontrado.");
        }

        if (idUsuario == idAdministrador)
        {
            return new ResultadoRestablecimientoForzado(
                EstadoRestablecimientoForzado.MismoUsuario,
                "No puedes forzar el restablecimiento de tu propia contraseña; usa el cambio de contraseña.");
        }

        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaccion =
            await contexto.Database.BeginTransactionAsync();

        await servicioContrasenas.InvalidarContrasenaAsync(usuario);

        contexto.RegistrarAuditoria(
            idAdministrador,
            "RestablecerContrasenaAdministrador",
            "Usuario",
            usuario.Id.ToString(),
            "[no se guarda]",
            "[no se guarda]");

        await servicioRecuperacion.EmitirCodigoAsync(usuario);
        await transaccion.CommitAsync();

        return new ResultadoRestablecimientoForzado(
            EstadoRestablecimientoForzado.Exitoso,
            null);
    }
}
