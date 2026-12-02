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
    marca.textContent = "GestorTareasP3";
    barraLateral.append(marca);

    const navegacion = document.createElement("nav");
    navegacion.className = "navegacion";
    const enlaces = [
        { pagina: "proyectos", texto: "Proyectos", href: "index.html" },
        { pagina: "mis tareas", texto: "Mis tareas", href: "mis-tareas.html" }
    ];

    for (const enlace of enlaces) {
        const elemento = document.createElement("a");
        elemento.href = enlace.href;
        elemento.textContent = enlace.texto;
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

    return { usuario, main: principal };
}
