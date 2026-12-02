// Devuelve la etiqueta visible de un estado de tarea.
function etiquetaEstado(estado) {
    return estado === "EnProgreso" ? "En curso" : estado;
}

// Devuelve la clase de color correspondiente a un estado de tarea.
function claseEstado(estado) {
    const clases = {
        Pendiente: "pendiente",
        EnProgreso: "curso",
        Completada: "completada",
        Cancelada: "cancelada"
    };
    return clases[estado] || "";
}

// Calcula las transiciones que puede solicitar un usuario para una tarea.
function accionesDeEstado(tarea, yo) {
    const acciones = [];
    if (tarea.usuarioAsignadoId === yo.id) {
        if (tarea.estado === "Pendiente") {
            acciones.push({ etiqueta: "Iniciar", estado: "EnProgreso", pideMotivo: false });
        } else if (tarea.estado === "EnProgreso") {
            acciones.push({ etiqueta: "Completar", estado: "Completada", pideMotivo: false });
            acciones.push({ etiqueta: "Devolver", estado: "Pendiente", pideMotivo: false });
        }
    }

    if (yo.rol === "Administrador"
        && (tarea.estado === "Pendiente" || tarea.estado === "EnProgreso")) {
        acciones.push({ etiqueta: "Cancelar", estado: "Cancelada", pideMotivo: true });
    }

    return acciones;
}

// Cambia el estado de una tarea mediante la API.
async function cambiarEstado(idTarea, estado, motivo) {
    const resultado = await api(`/api/tareas/${encodeURIComponent(idTarea)}/estado`, {
        method: "POST",
        body: { estado, motivo }
    });
    return { ok: resultado.ok, datos: resultado.datos };
}
