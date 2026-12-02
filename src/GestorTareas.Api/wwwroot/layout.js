let contadorPeticionesInsignia = 0;

// Construye un icono SVG de trazo sin usar HTML inyectado.
function icono(nombre) {
    const rutas = {
        proyectos: "M3 7.5h7l2 2H21v9.5H3z M3 7.5V5h7l2 2",
        tareas: "M5 4h14v16H5z M8 9h8 M8 13h8 M8 17h5",
        notificaciones: "M6 16h12l-1.5-2.5V9a4.5 4.5 0 0 0-9 0v4.5z M10 19h4",
        documentos: "M6 3h8l4 4v14H6z M14 3v5h4 M9 13h6 M9 17h6",
        solicitudes: "M4 5h16v14H4z M8 10l2.5 2.5L16 7",
        usuarios: "M8 11a3 3 0 1 0 0-6 3 3 0 0 0 0 6 M3 20a5 5 0 0 1 10 0 M16 11a2.5 2.5 0 1 0 0-5 M15 15a4 4 0 0 1 5 4"
    };
    const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    svg.setAttribute("viewBox", "0 0 24 24");
    svg.setAttribute("aria-hidden", "true");
    svg.setAttribute("focusable", "false");
    const ruta = document.createElementNS("http://www.w3.org/2000/svg", "path");
    ruta.setAttribute("d", rutas[nombre] || rutas.proyectos);
    svg.append(ruta);
    return svg;
}

// Obtiene las iniciales visibles del usuario autenticado.
function inicialesUsuario(nombre) {
    return String(nombre || "")
        .trim()
        .split(/\s+/)
        .filter(Boolean)
        .slice(0, 2)
        .map((parte) => parte[0].toUpperCase())
        .join("");
}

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
    const logo = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    logo.setAttribute("viewBox", "0 0 24 24");
    logo.setAttribute("aria-hidden", "true");
    logo.setAttribute("focusable", "false");
    const logoCuadrado = document.createElementNS("http://www.w3.org/2000/svg", "rect");
    logoCuadrado.setAttribute("x", "3");
    logoCuadrado.setAttribute("y", "3");
    logoCuadrado.setAttribute("width", "18");
    logoCuadrado.setAttribute("height", "18");
    logoCuadrado.setAttribute("rx", "4");
    const logoMarca = document.createElementNS("http://www.w3.org/2000/svg", "path");
    logoMarca.setAttribute("d", "m7 12 3 3 7-7");
    logo.append(logoCuadrado, logoMarca);
    const textoMarca = document.createElement("span");
    textoMarca.textContent = "TaskSpace";
    marca.append(logo, textoMarca);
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
        const nombreIcono = {
            proyectos: "proyectos",
            "mis tareas": "tareas",
            notificaciones: "notificaciones",
            documentos: "documentos",
            solicitudes: "solicitudes",
            usuarios: "usuarios"
        }[enlace.pagina];
        elemento.append(icono(nombreIcono));
        const textoEnlace = document.createElement("span");
        textoEnlace.textContent = enlace.texto;
        elemento.append(textoEnlace);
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
    const identidad = document.createElement("div");
    identidad.className = "identidad-usuario";
    const avatar = document.createElement("span");
    avatar.className = "avatar-usuario";
    avatar.textContent = inicialesUsuario(usuario.nombre);
    const datosIdentidad = document.createElement("span");
    datosIdentidad.className = "datos-identidad";
    const nombreUsuario = document.createElement("strong");
    nombreUsuario.textContent = usuario.nombre;
    const rolUsuario = document.createElement("small");
    rolUsuario.textContent = usuario.rol;
    datosIdentidad.append(nombreUsuario, rolUsuario);
    identidad.append(avatar, datosIdentidad);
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
