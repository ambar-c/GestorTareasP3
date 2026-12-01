// Guarda el token de la sesión actual.
function guardarSesion(token) {
    sessionStorage.setItem("token", token);
}

// Obtiene el token de la sesión actual.
function obtenerToken() {
    return sessionStorage.getItem("token");
}

// Elimina la sesión local sin hacer una petición a la API.
function cerrarSesionLocal() {
    sessionStorage.removeItem("token");
}

// Ejecuta una petición relativa a la API.
async function api(ruta, opciones = {}) {
    const configuracion = { ...opciones, headers: { ...(opciones.headers || {}) } };
    const token = obtenerToken();

    if (configuracion.body && typeof configuracion.body === "object") {
        configuracion.body = JSON.stringify(configuracion.body);
        configuracion.headers["Content-Type"] = "application/json";
    }

    if (token) {
        configuracion.headers.Authorization = `Bearer ${token}`;
    }

    const respuesta = await fetch(ruta, configuracion);
    const texto = await respuesta.text();
    let datos = null;

    if (texto) {
        try {
            datos = JSON.parse(texto);
        } catch {
            datos = null;
        }
    }

    if (respuesta.status === 401 && ruta !== "/api/login") {
        cerrarSesionLocal();
        window.location.href = "login.html";
    }

    return {
        ok: respuesta.ok,
        estado: respuesta.status,
        datos
    };
}

// Convierte los errores conocidos de la API en un mensaje visible.
function mensajeError(datos) {
    if (datos && Array.isArray(datos.errores)) {
        return datos.errores.join(" ");
    }

    if (datos && typeof datos.error === "string") {
        return datos.error;
    }

    return "Ocurrió un error inesperado.";
}

// Cierra la sesión en la API y después elimina la sesión local.
async function cerrarSesion() {
    try {
        await api("/api/logout", { method: "POST" });
    } catch {
        // Un fallo al cerrar en la API no impide cerrar la sesión local.
    }

    cerrarSesionLocal();
    window.location.href = "login.html";
}

// Redirige al login cuando no hay una sesión local.
function requerirSesion() {
    if (!obtenerToken()) {
        window.location.href = "login.html";
    }
}
