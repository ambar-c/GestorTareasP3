let contadorPeticionesInsignia = 0;

// Actualiza la cantidad de notificaciones sin leer de la barra lateral.
async function actualizarInsigniaNotificaciones() {
    const numeroPeticion = ++contadorPeticionesInsignia;
    const insignia = document.querySelector("[data-insignia-notificaciones]");
    if (!insignia) {
        return;
    }

    try {
        const resultado = await api("/api/notificaciones?leida=false");
        if (numeroPeticion !== contadorPeticionesInsignia) {
            return;
        }

        if (!resultado.ok || !Array.isArray(resultado.datos)) {
            return;
        }

        if (resultado.datos.length === 0) {
            insignia.hidden = true;
            return;
        }

        insignia.textContent = resultado.datos.length > 99
            ? "99+"
            : String(resultado.datos.length);
        insignia.hidden = false;
    } catch {
        // Un fallo no debe modificar la insignia que ya se está mostrando.
    }
}

// Construye la estructura común de las páginas autenticadas.
async function montarLayout(paginaActiva) {
    requerirSesion();

    const resultado = await api("/api/yo");
    if (!resultado.ok || !resultado.datos) {
        throw new Error(mensajeError(resultado.datos));
    }

    const usuario = resultado.datos;
    document.body.replaceChildren();

    const barraLateral = document.createElement("aside");
    barraLateral.className = "barra-lateral";

    const marca = document.createElement("a");
    marca.className = "marca";
    marca.href = "index.html";
    marca.textContent = "TaskSpace";
    barraLateral.append(marca);

    const navegacion = document.createElement("nav");
    navegacion.className = "navegacion";
    const enlaces = [
        { pagina: "proyectos", texto: "Proyectos", href: "index.html" },
        { pagina: "mis tareas", texto: "Mis tareas", href: "mis-tareas.html" },
        { pagina: "notificaciones", texto: "Notificaciones", href: "notificaciones.html" },
        { pagina: "documentos", texto: "Documentos", href: "documentos.html" }
    ];
    if (usuario.rol === "Administrador") {
        enlaces.push({ pagina: "solicitudes", texto: "Solicitudes", href: "solicitudes.html" });
        enlaces.push({ pagina: "usuarios", texto: "Usuarios", href: "usuarios.html" });
    }

    for (const enlace of enlaces) {
        const elemento = document.createElement("a");
        elemento.href = enlace.href;
        elemento.textContent = enlace.texto;
        if (enlace.pagina === "notificaciones") {
            const insignia = document.createElement("span");
            insignia.className = "insignia-notificaciones";
            insignia.dataset.insigniaNotificaciones = "true";
            insignia.hidden = true;
            elemento.append(insignia);
        }
        if (enlace.pagina.toLowerCase() === paginaActiva.toLowerCase()) {
            elemento.className = "activo";
            elemento.setAttribute("aria-current", "page");
        }
        navegacion.append(elemento);
    }
    barraLateral.append(navegacion);

    const pieBarra = document.createElement("div");
    pieBarra.className = "pie-barra";
    const identidad = document.createElement("p");
    identidad.className = "identidad-usuario";
    identidad.textContent = `${usuario.nombre} (${usuario.rol})`;
    const botonCerrar = document.createElement("button");
    botonCerrar.className = "boton-cerrar-sesion";
    botonCerrar.type = "button";
    botonCerrar.textContent = "Cerrar sesión";
    botonCerrar.addEventListener("click", cerrarSesion);
    pieBarra.append(identidad, botonCerrar);
    barraLateral.append(pieBarra);

    const principal = document.createElement("main");
    principal.className = "contenido-principal";
    document.body.append(barraLateral, principal);
    actualizarInsigniaNotificaciones();

    return { usuario, main: principal };
}
