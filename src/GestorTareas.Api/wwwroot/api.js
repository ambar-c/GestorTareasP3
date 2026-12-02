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

// Interpreta las fechas de la API como UTC y las muestra en la zona local.
function fechaApiComoDate(texto) {
    if (texto === null || texto === undefined || texto === "") {
        return null;
    }

    const valor = String(texto);
    const valorUtc = /(?:Z|[+-]\d{2}:\d{2})$/i.test(valor)
        ? valor
        : `${valor}Z`;
    const fecha = new Date(valorUtc);
    return Number.isNaN(fecha.getTime()) ? null : fecha;
}

// Formatea una fecha de la API con la configuración regional de República Dominicana.
function formatearFecha(texto) {
    const fecha = fechaApiComoDate(texto);
    return fecha ? fecha.toLocaleString("es-DO") : "";
}

// Prepara una petición autenticada sin alterar los datos multipart.
function crearConfiguracionApi(opciones = {}) {
    const configuracion = { ...opciones, headers: { ...(opciones.headers || {}) } };
    const token = obtenerToken();

    if (configuracion.body instanceof FormData) {
        // El navegador agrega automáticamente el Content-Type con su boundary.
    } else if (configuracion.body && typeof configuracion.body === "object") {
        configuracion.body = JSON.stringify(configuracion.body);
        configuracion.headers["Content-Type"] = "application/json";
    }

    if (token) {
        configuracion.headers.Authorization = `Bearer ${token}`;
    }
    return configuracion;
}

// Aplica el comportamiento común cuando la sesión ya no es válida.
function procesarRespuestaNoAutorizada(ruta, respuesta) {
    if (respuesta.status === 401 && ruta !== "/api/login") {
        cerrarSesionLocal();
        window.location.href = "login.html";
    }
}

// Lee una respuesta JSON sin fallar cuando el cuerpo está vacío o no es JSON.
async function leerRespuestaJson(respuesta) {
    const texto = await respuesta.text();
    if (!texto) {
        return null;
    }
    try {
        return JSON.parse(texto);
    } catch {
        return null;
    }
}

// Ejecuta una petición relativa a la API.
async function api(ruta, opciones = {}) {
    const configuracion = crearConfiguracionApi(opciones);

    const respuesta = await fetch(ruta, configuracion);
    const datos = await leerRespuestaJson(respuesta);
    procesarRespuestaNoAutorizada(ruta, respuesta);

    return {
        ok: respuesta.ok,
        estado: respuesta.status,
        datos
    };
}

// Ejecuta una petición cuya respuesta exitosa es un archivo.
async function apiArchivo(ruta, opciones = {}) {
    const respuesta = await fetch(ruta, crearConfiguracionApi(opciones));
    procesarRespuestaNoAutorizada(ruta, respuesta);
    if (respuesta.ok) {
        return { ok: true, estado: respuesta.status, datos: await respuesta.blob() };
    }
    return { ok: false, estado: respuesta.status, datos: await leerRespuestaJson(respuesta) };
}

// Ejecuta una petición cuyo éxito no contiene cuerpo, conservando los errores JSON.
async function apiSinContenido(ruta, opciones = {}) {
    const respuesta = await fetch(ruta, crearConfiguracionApi(opciones));
    procesarRespuestaNoAutorizada(ruta, respuesta);
    return {
        ok: respuesta.ok,
        estado: respuesta.status,
        datos: respuesta.ok ? null : await leerRespuestaJson(respuesta)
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
