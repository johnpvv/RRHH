# Permisos intermedios, exceso de tiempo y colación

**Informe de cambios del proyecto web de RR. HH. Lo Espejo · Segunda etapa de horas compensatorias**

La entrega incluye seis archivos web modificados en `FuenteJV - copia (2)` y este informe. El procedimiento `dbo.PU_CALCULAR_HORAS_TRABAJADOR` sigue siendo el origen de las cifras. No se modificaron el procedimiento instalado, las constantes, los scripts SQL ni `Web.config`.

## Cómo consultar el resultado

En **Gestión de Marcaciones**, seleccione al trabajador, abra **Calcular Horas**, elija el período y ejecute el cálculo.

| Sección | Qué puede revisar |
| --- | --- |
| Resumen del período | Tiempo de exceso de permiso, cantidad de días con exceso y atraso total del mes. |
| Permisos del período y Horas compensatorias | Tramos de inicio, intermedios y de término. Cuando existen varios tramos intermedios, se presentan separados por una barra. |
| Auditoría de movimientos intermedios | Una fila por bloque de permiso, colación o pausa. Incluye los intervalos autorizados, las marcas reales, los minutos utilizados, los pendientes y el motivo de revisión. |
| Detalle diario del cálculo | Cantidad y estado de los permisos intermedios, secuencia de marcas, tiempo de colación, exceso de permiso y atraso consolidado. |

La auditoría se muestra también cuando solo hay colaciones. Permite filtrar por compensatorios, colaciones, otras pausas, movimientos con exceso y casos por revisar. El contador indica cuántas filas quedan visibles. **El filtro solo afecta la tabla de auditoría.** Los indicadores y las exportaciones corresponden al mes completo.

### Cómo leer los minutos

- **Antes** indica cuánto se adelantó la salida respecto del inicio autorizado. **Después** indica cuánto se retrasó el regreso respecto del término autorizado.
- **Exceso** muestra los minutos que SQL asignó a ese movimiento. En una colación corresponde al exceso sobre los 60 minutos permitidos. Las celdas con exceso se destacan en rojo y las filas pendientes de revisión, en amarillo.
- **ID de permisos** y **Cantidad** permiten identificar varios registros que SQL consolidó en un mismo bloque. El número de autorizaciones puede ser superior al número de filas.
- Un guion señala un dato ausente o que no corresponde al concepto. Los permisos sin marcas asociadas se conservan con el estado devuelto por SQL.
- La ventana de colación y la prioridad del permiso se aplican en SQL mediante las constantes configuradas. La página no vuelve a clasificar las marcas.

### Ejemplo comprobado con datos ficticios

Turno de 08:00 a 17:00, entrada a las 08:10 y salida definitiva a las 16:50.

| Concepto | Autorización | Salida | Regreso | Antes | Después | Exceso |
| --- | --- | --- | --- | ---: | ---: | ---: |
| Compensatorio | 10:00–12:00 | 09:45 | 12:20 | 15 min | 20 min | 35 min |
| Colación | 60 min | 13:00 | 14:15 | — | — | 15 min |

El atraso consolidado del día fue **1 h 10 min**. Incluye 10 minutos de atraso de entrada, 35 de exceso de permiso, 15 de atraso de colación y 10 de salida anticipada. Las filas de auditoría explican 50 de esos minutos. Ya están incluidos en el total diario.

## Inventario de objetos modificados

Las rutas corresponden a la copia autorizada. Los enlaces abren cada archivo del proyecto.

| Formulario o componente | Archivo | Objetos y cambios |
| --- | --- | --- |
| Gestión de Marcaciones | [GestionMarcaciones.aspx](../contenido/GestionRRHH/GestionMarcaciones.aspx) | Nuevos indicadores `lblExcesoPermiso` y `lblDiasExcesoPermiso`. Se amplían `dgCompensatorios` y `dgCalculoHoras`. Se incorporan `pnlAuditoriaHoras`, `rptResumenAuditoria`, `pnlMovimientosHoras`, `dgAuditoriaHoras`, `filtroAuditoria`, `lblConteoAuditoria`, `lblSinMovimientos` y la función `filtrarAuditoriaHoras`. Se actualizan las ayudas y la referencia al CSS. |
| Gestión de Marcaciones | [GestionMarcaciones.aspx.cs](../contenido/GestionRRHH/GestionMarcaciones.aspx.cs) | `mfCargarCalculoHoras` carga la auditoría con `CargarAuditoriaHoras`. `dgAuditoriaHoras_RowDataBound` y `dgCalculoHoras_RowDataBound` resaltan excesos y revisiones. `limpiaPanelCalc` restablece los resultados. `btnExportarCalcExcel_Click` configura los horarios y `generaPDFLista1` identifica la auditoría por trabajador. |
| Reporte de marcaciones por trabajador | [RepMarcaTrabajadores.aspx.cs](../contenido/Reportes/RepMarcaTrabajadores.aspx.cs) | `generaPDFLista` agrega el título de auditoría con nombre y RUT para cada trabajador en el PDF masivo. |
| Presentación compartida | [ReporteHoras.cs](../App_Code/ReporteHoras.cs) | `IncluyeAuditoria`, `TablaInforme`, `ResumenAuditoria`, `Auditoria`, `Intermedios` y `Duracion` preparan los datos. Se ajustan `TramosPermiso`, `CompensatoriosPorFecha`, `HorasCompensatorias`, `AgregarResumenPdf`, `AgregarTablaPdf`, `ConfigurarPdf` y `PrepararTabla`. Incluye títulos, anchos, márgenes y la separación por trabajador. |
| Exportador Excel | [ClassExcelExportar.cs](../App_Code/ClassExcelExportar.cs) | `ExportarCalculoHoras` y `ExportarLibro` incorporan el tercer resultado en la hoja **Auditoría de movimientos**. Se conservan **Detalle diario** y **Resumen mensual**. |
| Estilos | [EstiloRRHH.css](../css/EstiloRRHH.css) | Se ajusta la distribución del resumen y se añaden estilos para `.auditoria-horas`, `.filtro-movimientos`, la fecha fija, las filas filtradas y las celdas de exceso. |

## Exportaciones y compatibilidad

El PDF individual y el masivo incluyen los excesos diarios y mensuales, los horarios intermedios y la auditoría por persona. El PDF omite la tabla de movimientos vacía. El Excel conserva las fechas, las horas y los minutos como valores numéricos.

Los dos primeros resultados del procedimiento alimentan el detalle y el resumen. El tercero aporta la trazabilidad por movimiento. Si una versión anterior entrega solo dos resultados, se ocultan los controles de auditoría y se mantienen las dos hojas originales de Excel.

## Verificación

| Prueba | Resultado |
| --- | --- |
| Precompilación ASP.NET 4.8 | Compilaron 36 páginas y las clases compartidas. |
| Datos ficticios en SQL Server | 31 jornadas y 43 filas de auditoría. Se usaron tablas y un procedimiento temporales, sin consultar registros de trabajadores. |
| HTML generado por Web Forms | Se verificaron la jornada con seis marcaciones, dos permisos con colación en una jornada de ocho marcas, intervalos coincidentes, solo colaciones, período sin movimientos, limpieza y compatibilidad con dos resultados. |
| Filtros | Prueba de la función JavaScript con los atributos de las 43 filas generadas. Se obtuvieron 26 bloques compensatorios, 8 colaciones y 9 pausas. Los filtros por exceso y revisión devolvieron 18 y 15 movimientos respectivamente. |
| PDF | Se generaron y leyeron el informe individual, el de dos personas, el de solo colaciones y el de período vacío. Se verificaron los títulos, los datos de auditoría y la separación entre trabajadores. |
| Excel | Se comprobaron las tres hojas, los cuatro horarios numéricos, 43 filas de movimientos y los totales. Los 232 minutos de exceso de permiso y los 71 de colación coinciden con los 303 minutos de exceso de auditoría. |

**Estado de entrega.** El código fuente quedó actualizado sin publicar en IIS. Las pruebas fueron locales y aisladas. Queda pendiente la verificación visual en un navegador con una sesión real. Al preparar el despliegue deben incluirse los seis archivos de la tabla, especialmente `App_Code/ReporteHoras.cs`, que figura sin seguimiento en Git.
