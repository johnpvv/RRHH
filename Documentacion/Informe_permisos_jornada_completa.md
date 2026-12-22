# Permisos de jornada completa en el cálculo de horas

**Informe de cambios del proyecto web · 19 de diciembre de 2026**
Proyecto RR. HH. Lo Espejo · `FuenteJV - copia (2)`

## Dónde consultar los permisos

En **Gestión de Marcaciones**, seleccione al trabajador y abra **Calcular Horas**. Elija el mes y el año y ejecute el cálculo. Entre el resumen del período y el detalle diario aparece **Permisos de jornada completa**.

El panel muestra los días con permiso, los días justificados, las horas justificadas y los días de permiso por revisar. La tabla ordena las fechas de menor a mayor y muestra el tipo, la cantidad de permisos de cada fecha, las horas justificadas y el estado. El texto del estado y el fondo amarillo identifican los casos pendientes. Si el mes está sin permisos, se muestran los totales en cero y un mensaje.

Las horas justificadas se presentan separadas de las horas trabajadas. El contador de permisos pendientes también se distingue del de colación o salida por revisar.

| Estado | Cómo interpretar la fecha |
| --- | --- |
| Justificado | El procedimiento reconoció las horas de permiso correspondientes al turno. |
| Revisar marcas | Hay marcaciones y un permiso completo. Se conservan las horas trabajadas y quedan cero horas justificadas hasta la revisión. |
| Revisar coincidencia | Hay varios permisos en la fecha. La jornada se justifica una sola vez y queda señalada para revisión. |
| Revisar horario | Faltan datos para determinar la duración del turno. La justificación queda pendiente. |

**Ejemplo de prueba.** En noviembre de 2026 se simularon 9 días con permiso. De ellos, 7 quedaron justificados por un total de 63 horas. Hubo 3 días por revisar, dos con marcaciones y uno con permisos coincidentes. Este último también figura entre los 7 justificados. Por eso los dos contadores no se deben sumar para obtener el total de días con permiso.

## Inventario de los cinco archivos web modificados

Las rutas son relativas a la carpeta del proyecto. El informe se entrega como archivo adicional de documentación.

| Formulario o componente | Archivo | Objetos modificados o incorporados |
| --- | --- | --- |
| Gestión de Marcaciones | [GestionMarcaciones.aspx](../contenido/GestionRRHH/GestionMarcaciones.aspx) | Se agregaron los paneles `pnlPermisosHoras` y `pnlDetallePermisos`, la grilla `dgPermisosHoras`, los indicadores `lblDiasPermisoCompleto`, `lblDiasJustificados`, `lblHorasPermiso`, `lblPermisosRevisar` y el mensaje `lblSinPermisosHoras`. Se precisó el rótulo de revisión de colación o salida y se actualizó la referencia al CSS. |
| Gestión de Marcaciones | [GestionMarcaciones.aspx.cs](../contenido/GestionRRHH/GestionMarcaciones.aspx.cs) | `mfCargarCalculoHoras` llama al nuevo método `CargarPermisosHoras`. El evento `dgPermisosHoras_RowDataBound` destaca las revisiones. `limpiaPanelCalc` borra la selección anterior. `btnExportarPDFHoras_Click` y `generaPDFLista1` incorporan los permisos en el PDF. |
| Reporte de marcaciones por trabajador | [RepMarcaTrabajadores.aspx.cs](../contenido/Reportes/RepMarcaTrabajadores.aspx.cs) | `generaPDFLista` incluye el resumen y, si hay permisos, una tabla por trabajador en el PDF. Se conserva el diseño del formulario `RepMarcaTrabajadores.aspx`. |
| Clase compartida | [ReporteHoras.cs](../App_Code/ReporteHoras.cs) | `IncluyePermisos` comprueba las columnas disponibles. `PermisosPorFecha` filtra y ordena las jornadas. `AgregarResumenPdf` incorpora el resumen y la tabla de permisos. Se ajustaron los títulos y los anchos en `ConfigurarPdf`. |
| Estilos | [EstiloRRHH.css](../css/EstiloRRHH.css) | Se incorporaron estilos para `.permisos-horas`, `.indicadores-permiso`, `.tabla-permisos-horas` y `.permiso-pendiente`. La tabla tiene desplazamiento propio y los indicadores se adaptan al ancho disponible. |

## Datos y exportaciones

La web utiliza los dos resultados de `dbo.PU_CALCULAR_HORAS_TRABAJADOR`. El cálculo permanece en SQL Server. Este cambio web conserva las reglas de asistencia, colación, salida anticipada y permisos. Los permisos parciales quedan fuera de esta etapa.

| Origen | Campos que utiliza el panel |
| --- | --- |
| Detalle diario | Filtra `PERMISO_DIA_COMPLETO = 1` y presenta `FECHA`, `TIPO_PERMISO`, `CANT_PERMISOS`, `HORAS_PERMISO_TEXTO` y `ESTADO_PERMISO`. |
| Resumen mensual | `TOTAL_DIAS_PERMISO_COMPLETO`, `TOTAL_DIAS_JUSTIFICADOS`, `TOTAL_HORAS_PERMISO_TEXTO` y `TOTAL_DIAS_PERMISO_REVISAR`. |

El PDF individual y el reporte de varios trabajadores muestran los cuatro indicadores en el resumen y el detalle de permisos cuando hay registros. El Excel existente exporta las columnas del procedimiento en las hojas de detalle y resumen, incluidos los campos numéricos. Se conservó el exportador de Excel.

## Verificaciones realizadas

| Prueba | Resultado |
| --- | --- |
| Precompilación con ASP.NET 4.8 | Correcta para 36 páginas y las clases de `App_Code`. |
| Generación del HTML del formulario con datos ficticios | Se verificaron los cuatro indicadores, las 63 horas justificadas, los estados y las 3 filas destacadas. |
| Mes sin permisos, respuesta sin la columna de estado y limpieza del panel | Se comprobó el mensaje de mes sin permisos. El panel se ocultó al faltar la columna y al limpiar el cálculo. |
| PDF individual y de dos trabajadores | Se generaron archivos de 2 y 4 páginas. Se verificaron los totales, los estados y la separación de los permisos por persona. |
| Excel | Se comprobaron las dos hojas con 30 días de detalle y una fila de resumen, además de los encabezados. |

Las pruebas se ejecutaron en un entorno local aislado con datos ficticios y salida a archivos de prueba. Se comprobó el HTML generado por Web Forms. Queda pendiente la verificación visual en un navegador con una sesión real de IIS.

## Entrega

La actualización está en la carpeta indicada y queda sin publicar. Para desplegarla, incluir los cinco archivos del inventario. **Conviene comprobar especialmente `App_Code/ReporteHoras.cs`**, que figura sin seguimiento en Git y es necesario para compilar los dos formularios. No se modificaron `Web.config`, el procedimiento almacenado ni las tablas de la base de datos en esta entrega.
