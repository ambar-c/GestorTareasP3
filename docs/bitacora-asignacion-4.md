# Bitácora de delegación — Asignación 4

**Proyecto:** Gestor de Tareas por Proyecto (GestorTareasP3)  
**Herramienta:** OpenCode, con apoyo de Claude para planear y revisar  
**Alcance:** Implementación y revisión del historial de auditoría, RF-AUD-01 a RF-AUD-07.

---

## Entrada 1 — Mapa del proyecto antes de auditar

**Fecha:** 27 de noviembre de 2026

**Qué le pedí:** Le pedí que revisara el repositorio sin modificar archivos. Quería una tabla con el archivo, la clase, el método y el `DbContext` de cada operación que debía auditar. También debía indicarme si faltaba alguna operación y explicarme cómo se manejaban las fechas, los guardados, las transacciones y las referencias entre proyectos. La respuesta debía estar en español.

**Qué devolvió:** Entregó una tabla con 13 operaciones y confirmó que todas existían. Ubicó la aprobación y el rechazo en `ServicioSolicitudesPermiso`, la subida y eliminación en `ServicioDocumentos`, y los cambios de rol, estado y contraseña en los servicios de ControlAcceso. También identificó que la eliminación de documentos es lógica (`Documento.Eliminado = true`) y que el restablecimiento forzado invalida la contraseña actual y emite un código de recuperación.

Encontró que los módulos usan `DateTime.UtcNow`. En cuanto a persistencia, señaló que el restablecimiento con código y el forzado usan transacciones explícitas. También encontró que `SubirAsync` escribe el archivo antes de guardar la entidad y elimina el archivo si el guardado falla. Para cumplir RD-03, propuso que `GestorTareas.Auditoria` fuera un proyecto independiente, referenciado por los módulos que registran eventos. OpenCode reportó que no modificó archivos.

**Qué tomé / qué descarté:** Tomé la tabla como mapa para decidir en qué servicio registrar cada evento. Conservé UTC como criterio de fecha y hora y la propuesta de un módulo independiente. Distinguí la emisión del código del restablecimiento exitoso, porque la emisión por sí sola no es el evento que se debe registrar como cambio de contraseña.

---

## Entrada 2 — Crear el módulo de auditoría y preparar la migración

**Qué le pedí:** Le pedí crear el módulo de Auditoría y preparar el arranque y la migración de su tabla. El registro debía poder agregarse al mismo guardado que el cambio de negocio, y las migraciones de ControlAcceso, Gestión de Permisos y Documentos debían conservar su responsabilidad sobre sus propias tablas.

**Qué devolvió:** Creó `src/GestorTareas.Auditoria` para `net10.0` y lo agregó a `GestorTareas.slnx`. Incorporó `RegistroAuditoria` con propiedades `init`, `ContextoAuditoria`, `AplicarAuditoria(...)` y `RegistrarAuditoria(...)`. Este último agrega el registro al contexto sin llamar a `SaveChanges`. Configuró `RegistrosAuditoria` en los tres contextos que escriben los eventos y la excluyó de sus migraciones. También configuró `__EFMigrationsHistory_Auditoria`, hizo que `ContextoAuditoria` migrara antes que los demás contextos y agregó el `.csproj` de Auditoría al `Dockerfile`. Reportó 85 pruebas aprobadas.

**Qué tomé / qué descarté:** Conservé la estructura del módulo y el historial de migraciones propio. Descarté el primer comando que propuso el agente para crear la migración porque falló cuando lo ejecuté.

**Fallo del agente y cómo lo corregí:** El comando que me dio usaba `--startup-project src/GestorTareas.Api/GestorTareas.Api.csproj`. EF indicó que la API, como proyecto de arranque, carecía de la referencia a `Microsoft.EntityFrameworkCore.Design`. Le pedí que corrigiera el diseño de Auditoría. Agregó `FabricaContextoAuditoria.cs` y devolvió un comando que apunta a Auditoría y a `ContextoAuditoria`, sin usar la API como proyecto de arranque.

```powershell
dotnet ef migrations add CrearRegistrosAuditoria `
  --project src/GestorTareas.Auditoria/GestorTareas.Auditoria.csproj `
  --context ContextoAuditoria `
  --output-dir Migrations
```

En un intento posterior apareció un error de carga de `Microsoft.CodeAnalysis.Workspaces`. Limpié `bin` y `obj` del proyecto de Auditoría, reconstruí y repetí el comando. La consola confirmó la creación de la migración con «Done. To undo this action…». La evidencia de esta entrada es el comando inicial de OpenCode, el error de EF y la salida del intento que creó la migración.

---

## Entrada 3 — Auditar solicitudes y documentos

**Qué le pedí:** Le pedí registrar la aprobación y el rechazo de solicitudes y la subida y eliminación de documentos. Quería que el cambio de negocio y su registro quedaran guardados juntos. Para la subida, al principio indiqué dos guardados en una transacción porque asumí que el identificador del documento se obtenía después de guardarlo.

**Qué devolvió:** Para las solicitudes registró `Pendiente` → `Aprobada` o `Pendiente` → `Rechazada; motivo: ...`. Dejó las validaciones antes del registro para que una operación rechazada no agregara una entrada al historial. En documentos, dejó el nombre, el tipo y el tamaño como valor nuevo de `SubirDocumento`. En `EliminarDocumento` registró `Eliminado=false` → `Eliminado=true`. La primera versión de `SubirAsync` usaba dos guardados dentro de una transacción. OpenCode reportó que durante las pruebas InMemory apareció una excepción por el uso de transacciones.

**Qué tomé / qué descarté:** Conservé los eventos, sus valores y la limpieza del archivo cuando falla el guardado. Revisé la decisión de los dos guardados después de identificar que `Documento.Id` es un `Guid`. Le pedí al agente confirmar cuándo se asignaba. En el resumen posterior reportó que el identificador se genera con `Guid.NewGuid()` antes de guardar y que `SubirAsync` quedó con un solo `SaveChangesAsync` para el documento y su registro de auditoría. Mi instrucción inicial contribuyó al problema. Aprendí a revisar cómo se genera la clave antes de pedirle al agente que agregue un guardado adicional.

---

## Entrada 4 — Auditar cambios de usuario y restablecimiento de contraseña

**Qué le pedí:** Primero le pedí revisar cómo se conectaban `RestablecerAsync`, `CambiarAsync` y `EstablecerContrasenaAsync` antes de modificar código. Luego le pedí agregar la auditoría de cambios de rol, desactivación, reactivación y restablecimiento propio o forzado. En la instrucción del restablecimiento forzado indiqué literalmente: «anterior [no se guarda], nuevo [no se guarda]». Pedí el mismo marcador para el restablecimiento propio y que los códigos de recuperación quedaran fuera del historial.

**Qué devolvió:** Identificó que el restablecimiento con código y el cambio con sesión pasan por `EstablecerContrasenaAsync`. Propuso registrar allí `RestablecerContrasenaPropia` una sola vez por operación exitosa y registrar `RestablecerContrasenaAdministrador` por separado en `ForzarRestablecimientoAsync`, dentro de la transacción existente. En el diff también vi los registros de cambio de rol, desactivación y reactivación. En los dos registros de contraseña, el agente escribió `(ninguno)` en ambos campos.

**Qué tomé / qué descarté:** Conservé la ubicación de los registros en los servicios y el punto común para los dos flujos propios. Rechacé el marcador `(ninguno)` en los registros de contraseña porque sugería que el dato no existía. `[no se guarda]` expresa que se omitió deliberadamente.

**Fallo del agente y cómo lo corregí:** Comparé el prompt con el `git diff` de `ServicioContrasenas.cs` y `ServicioUsuarios.cs`. En los dos registros de contraseña encontré estas líneas en el diff:

```diff
+    "(ninguno)",
+    "(ninguno)");
```

Le pedí que cambiara exclusivamente el valor anterior y el nuevo de `EstablecerContrasenaAsync` y `ForzarRestablecimientoAsync` a `[no se guarda]`. En su resumen posterior confirmó que los valores de contraseña se guardaban con el marcador acordado. La evidencia de la desviación es el fragmento del diff anterior y la instrucción original. En próximas revisiones voy a comparar los valores exactos, porque una prueba que solo busca que no aparezcan secretos puede pasar aunque el texto del registro sea incorrecto.

---

## Entrada 5 — Consultar el historial de auditoría

**Qué le pedí:** Le pedí implementar una consulta de solo lectura para Administradores, con filtros opcionales por usuario, entidad y rango de fechas. La autorización y la validación de filtros debían aplicarse en el servicio para que también funcionaran cuando se invocara directamente.

**Qué devolvió:** Creó `ServicioConsultaAuditoria.ConsultarAsync` y `GET /api/auditoria`, protegido por `Politicas.Administrador`. La consulta devuelve los ocho campos del registro, ordena por `FechaHora` descendente y combina los filtros con `AND`. Para `hasta` usa como límite exclusivo el inicio del día siguiente, de modo que el último día solicitado quede incluido. Reportó respuestas `200` para una consulta válida, `400` para un filtro inválido, `401` sin sesión y `403` para un usuario sin rol de Administrador.

**Qué tomé / qué descarté:** Conservé la validación dentro del servicio y dejé el endpoint a cargo de invocarlo y traducir el resultado a HTTP. Usé los nombres de los parámetros que reportó el agente (`usuario`, `entidad`, `desde` y `hasta`) para documentar la consulta en el README.

---

## Entrada 6 — Agregar y ejecutar las pruebas de auditoría

**Qué le pedí:** Le pedí agregar pruebas aisladas para revisar los eventos, sus campos y valores, el rechazo al usuario Estándar, los filtros y la ausencia de operaciones expuestas para editar o borrar el historial. También le pedí ejecutar compilación y pruebas en orden.

**Qué devolvió:** En la primera parte agregó 13 pruebas de eventos y reportó **98 aprobadas**. Incluyó casos exitosos y operaciones que no debían generar registros, como aprobar una solicitud que ya no estaba pendiente, rechazar sin motivo y restablecer con un código inválido. En la segunda parte agregó 10 pruebas de consulta, filtros, autorización e inmutabilidad. También reportó un ajuste para que las rutas de revocación de sesiones y emisión de códigos pudieran probarse con EF Core InMemory, que no admite `ExecuteUpdateAsync`.

**Qué tomé / qué descarté:** Conservé las pruebas y ejecuté `dotnet test` en mi equipo. El resultado fue **108 aprobadas, 0 fallidas y 0 omitidas**. Dejé pendiente la verificación con SQL Server de los flujos de sesiones y códigos, porque el ajuste para InMemory permite ejecutar la suite aislada y la comprobación con SQL Server usa el proveedor real de la aplicación.

---

## Entrada 7 — Verificar las rutas para el README

**Qué le pedí:** Le pedí consultar el código de rutas y servicios, sin modificar archivos, para obtener los métodos HTTP, permisos, cuerpos de las peticiones y valores auditados tal como estaban implementados.

**Qué devolvió:** Entregó las rutas de aprobación y rechazo de solicitudes, subida y eliminación de documentos, cambio de rol, desactivación y reactivación, y los flujos de contraseña. Confirmó que la subida usa `multipart/form-data` con el campo `archivo`, que solicitar un código de recuperación no genera por sí mismo un registro, y que los restablecimientos guardan `[no se guarda]` en los dos campos de valor.

**Qué tomé / qué descarté:** Tomé esa información para agregar la sección **Auditoría** al final del `README.md`. Dejé pendiente reproducir los ejemplos con la API y SQL Server. La última salida de Docker mostró la publicación de los proyectos durante la compilación. Me faltó confirmar el arranque de los contenedores, recorrer los casos del README y verificar que el historial se conserva después de `docker compose down` sin `-v` y volver a levantar la aplicación.

---

## Paralelo entre un registro de auditoría y un commit de Git

Para la comparación usé el ejemplo de una aprobación de solicitud. En la aplicación, el registro permite reconstruir qué pasó con esa solicitud. En Git, el commit permite reconstruir qué cambió en los archivos del proyecto.

| Campo del registro | Equivalente en Git | Comparación |
| --- | --- | --- |
| `Id` | Hash del commit | Identifica de manera individual el registro o el commit. |
| `UsuarioId` | Autor | Identifica al usuario que aprobó la solicitud o al autor atribuido al cambio en el repositorio. |
| `Accion` | Mensaje del commit | `Aprobar` es el nombre de la operación. El mensaje de Git describe el propósito del cambio. |
| `Entidad` | Rutas de archivos en el diff | `SolicitudPermiso` identifica el tipo de objeto. Git indica qué archivos resultaron afectados. |
| `EntidadId` | Sin equivalente directo | Identifica la solicitud concreta. Git identifica el commit con el hash y muestra los archivos afectados. |
| `FechaHora` | Fecha del autor y del committer | La aplicación guarda el momento de la aprobación en UTC. Git distingue la fecha de autoría y la de registro del commit. |
| `ValorAnterior` | Lado anterior del diff | Para la aprobación, guarda `Pendiente`. En Git, el diff muestra el contenido previo de los archivos. |
| `ValorNuevo` | Lado nuevo del diff | Para la aprobación, guarda `Aprobada`. En Git, el diff muestra el contenido resultante. |

La auditoría guarda el actor, la entidad y el cambio que ocurrió al usar la aplicación. Git guarda una versión de los archivos y la relación del commit con su historial. En los eventos de contraseña, la auditoría conserva la acción realizada y usa `[no se guarda]` para proteger los valores sensibles.

## Entrada 8 — Verificación con SQL Server real después de la entrega

**Fecha:** 30 de noviembre de 2026, después de entregar la asignación. El tag `asignacion-4` sigue en el commit `4257510`; no se cambió código y esta entrada solo deja constancia de la verificación que quedó pendiente en las entradas 6 y 7.

**Qué hice:** No delegué esta parte al agente. Levanté `docker compose` con `docker-compose.yml` y `docker-compose.ssms.yml`, abrí la base `GestorTareas` en SSMS y recorrí los eventos con el Administrador y dos usuarios Estándar de prueba (Estándar A y Estándar B). Primero comprobé que `RegistrosAuditoria` y `__EFMigrationsHistory_Auditoria` existían. Después subí un PDF, consulté `GET /api/auditoria` y provoqué los demás eventos: aprobar y rechazar solicitudes, cambiar el rol, desactivar y reactivar, restablecimiento administrativo, cambio de contraseña con sesión, restablecimiento con código y eliminar el documento. Hice `docker compose down` sin `-v` y volví a levantar los contenedores.

**Qué observé:** Cada evento dejó una fila en SQL Server con el usuario, la entidad y los valores esperados, incluyendo `Pendiente` → `Aprobada` y `Pendiente` → `Rechazada; motivo: No cumple los requisitos`. Los registros de contraseña guardaron `[no se guarda]` en ambos campos, y una búsqueda de `Clave1234`, `hash`, `salt`, `Bearer` y `eyJ` en los valores devolvió cero filas. Cambiar el rol de A a `Administrador` y de vuelta a `Estandar` dejó dos registros; repetir `Estandar` no creó otro. Con el código de recuperación de B, el primer restablecimiento dejó un registro y el segundo intento con el mismo código respondió `400` sin crear otro.

La consulta respondió `200` para el Administrador, `400` con una fecha mal formada, un `usuario` que no es Guid y `desde` posterior a `hasta`, `401` sin sesión y `403` para un usuario Estándar. Con `entidad=Usuario`, un rango de fechas futuro y un `usuario` inexistente devolvió `[]`, así que los filtros sí excluyen. Los tokens anteriores dieron `401` después de desactivar a B, de restablecer su contraseña como Administrador y de cambiar la contraseña de A. El registro de la subida conservó el mismo Id después del `down` sin `-v`.

**Qué tomé / qué descarté:** Tomé esto como la verificación con el proveedor real que dejé pendiente en la Entrada 6, porque la suite de 108 pruebas usa EF Core InMemory. No probé por separado si el restablecimiento con código revoca las sesiones abiertas, y la búsqueda de secretos cubre solo los patrones indicados. Vi que `fechaHora` aparece en el JSON sin la `Z` (`2026-11-30T21:47:54.9039089`). El valor guardado sí es UTC, porque es cuatro horas posterior a mi hora local, pero un cliente podría leerlo como hora local. No lo cambié porque la asignación ya estaba entregada; queda como mejora posible.

Aprendí que las pruebas InMemory demuestran la lógica, pero la persistencia entre reinicios y las sesiones revocadas solo las confirmé contra SQL Server real.