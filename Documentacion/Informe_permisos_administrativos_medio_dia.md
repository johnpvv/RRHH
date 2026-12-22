# Permisos administrativos de medio día y horas de inasistencia

**Informe de cambios del proyecto web · RR. HH. Lo Espejo**

Carpeta de trabajo `FuenteJV - copia (2)`. Esta entrega modifica seis archivos web y agrega este informe. Las reglas de asistencia siguen en `dbo.PU_CALCULAR_HORAS_TRABAJADOR`. No se modificaron SQL Server, los scripts de la base de datos ni `Web.config`.

## Dónde ver los resultados

En **Gestión de Marcaciones**, seleccione al trabajador, abra **Calcular Horas**, elija el período y ejecute el cálculo.

- **Resumen del período**. Los días y las horas de inasistencia se muestran por separado. Los días admiten dos decimales, por ejemplo 0,50.
- **Permisos del período**. Se distinguen las jornadas completas, los medios días, los días y horas justificados y las fechas por revisar. Cada fila incluye la fecha, el tipo de permiso, la cantidad, la jornada, el turno original, el horario del permiso, el horario exigible, las horas justificadas, las horas de inasistencia y el estado.
- **Detalle diario**. Se puede comparar el turno asignado con el horario exigible y las marcas reales. Al desplazarse horizontalmente, la fecha queda fija. La cantidad de días con colación o salida por revisar aparece sobre esta tabla.

El **horario exigible** es el tramo que corresponde trabajar. La pantalla y los PDF muestran un guion cuando no se exige jornada, cuando un permiso completo cubre el día sin marcas o cuando el intervalo no está disponible. Los casos pendientes se identifican con el motivo de revisión y se destacan en amarillo.

## Ejemplos de lectura

Ejemplos con turno de 08:00 a 17:00 y sin marcaciones.

| Jornada del permiso | Horario del permiso | Horario exigible | Horas justificadas | Inasistencia en días | Horas de inasistencia |
| --- | --- | --- | ---: | ---: | ---: |
| Mañana | 08:00–12:30 | 12:30–17:00 | 4 h 30 min | 0,50 | 4 h 30 min |
| Tarde | 12:30–17:00 | 08:00–12:30 | 4 h 30 min | 0,50 | 4 h 30 min |
| Completa por dos mitades complementarias | 08:00–17:00 | — | 9 h | 0,00 | 0 h |

El estado **Justificado** describe el permiso. La otra mitad de la jornada puede registrar inasistencia. El indicador **Medios días** cuenta fechas con un permiso de media jornada. Dos mitades complementarias de una misma fecha se muestran como una jornada completa con cantidad 2.

Cuando una persona tiene permiso de mañana hasta las 12:30 y trabaja de 11:30 a 17:00, el procedimiento reconoce 5 h 30 min trabajadas y 3 h 30 min justificadas. La fila indica **Revisar superposición**.

## Inventario de objetos modificados

| Formulario o componente | Archivo | Objetos y cambios |
| --- | --- | --- |
| Gestión de Marcaciones | [GestionMarcaciones.aspx](../contenido/GestionRRHH/GestionMarcaciones.aspx) | Se incorporaron `lblHorasInasistencia` y `lblMediosDiasPermiso`. Se actualizaron `lblInasistencias`, `pnlPermisosHoras`, `dgPermisosHoras`, `dgCalculoHoras`, los textos de ayuda y la versión del CSS. Se reubicó `lblRevisarColacion`. |
| Gestión de Marcaciones | [GestionMarcaciones.aspx.cs](../contenido/GestionRRHH/GestionMarcaciones.aspx.cs) | `mfCargarCalculoHoras`, `CargarPermisosHoras` y `limpiaPanelCalc` cargan y restablecen horarios e indicadores. `btnExportarCalcExcel_Click` configura las cuatro horas de permiso y exigibilidad. `btnExportarPDFHoras_Click` y `generaPDFLista1` actualizan los títulos de los permisos. |
| Reporte de marcaciones por trabajador | [RepMarcaTrabajadores.aspx.cs](../contenido/Reportes/RepMarcaTrabajadores.aspx.cs) | `generaPDFLista` identifica la sección de permisos de cada trabajador en el PDF masivo. El formulario `RepMarcaTrabajadores.aspx` conserva su diseño. |
| Presentación común | [ReporteHoras.cs](../App_Code/ReporteHoras.cs) | `Dias`, `Hora`, `Horario` y `PrepararDetalle` dan formato a las fracciones y los intervalos. `PermisosPorFecha` incluye registros con `CANT_PERMISOS > 0`, incluso si falta validar su horario. `AgregarResumenPdf`, `ConfigurarPdf` y `PrepararTabla` incorporan las columnas, títulos, anchos y aclaraciones de los informes. |
| Exportador PDF compartido | [ClassPDF.cs](../App_Code/ClassPDF.cs) | Se incorporó `RellenoCelda` al constructor y a `AgregarTabla`. Los informes de horas utilizan 2 puntos de espacio interno para evitar cortes de horario. Los demás informes conservan el valor anterior de 4 puntos. |
| Estilos | [EstiloRRHH.css](../css/EstiloRRHH.css) | Se ajustó la presentación de `.tabla-permisos-horas`, `.horario-exigible`, `.revision-horas` y la primera columna fija de `.detalle-horas`. |

## Origen de los datos y exportaciones

La web usa los dos resultados del procedimiento y conserva los minutos determinados por SQL. En el detalle usa `JORNADA_PERMISO`, `HORA_INICIO_PERMISO`, `HORA_FIN_PERMISO`, `HORA_ENTRADA_EXIGIBLE`, `HORA_SALIDA_EXIGIBLE`, `INASISTENCIA` y `HORAS_INASISTENCIA_TEXTO`. En el resumen lee `TOTAL_DIAS_PERMISO_MEDIO`, `TOTAL_INASISTENCIAS` y `TOTAL_HORAS_INASISTENCIA_TEXTO`, además de los totales anteriores.

- Los PDF individual y masivo incluyen el detalle de permisos por trabajador y los totales del período.
- El Excel conserva las hojas **Detalle diario** y **Resumen mensual**. Las cuatro horas de inicio y fin se exportan como valores horarios de Excel, con los campos originales de SQL. Las fracciones de día son numéricas.

## Pruebas y entrega

| Verificación | Resultado |
| --- | --- |
| Compilación ASP.NET 4.8 | Se precompilaron correctamente 36 páginas y las clases compartidas. |
| Datos ficticios | Se probaron 31 jornadas con tablas temporales. La muestra incluyó medias jornadas, superposiciones, duplicados, permisos complementarios y días sin marcas. |
| HTML generado por Web Forms | Se comprobaron ambos horarios exigibles, 0,50 días y 4 h 30 min de inasistencia en cada ejemplo sin marcas. El resumen mostró 22 medios días, 3 jornadas completas, 9 fechas por revisar y 49 h 30 min de inasistencia. |
| Otros estados del formulario | Se verificaron el mes sin permisos, la limpieza del panel y una respuesta sin las columnas nuevas. |
| Exportaciones | Se generaron y leyeron un PDF individual y otro de dos trabajadores. Se comprobaron la separación por persona, las horas y los estados. En Excel se verificaron las dos hojas, los horarios numéricos y la media inasistencia. |

La actualización quedó en el código fuente. Las pruebas se realizaron en un entorno local aislado, sin publicar en IIS ni utilizar sesiones reales de trabajadores. Queda pendiente la comprobación visual en el navegador del sitio publicado.

Al publicar, incluir los seis archivos del inventario. **`App_Code/ReporteHoras.cs` figura sin seguimiento en Git** y se necesita para compilar ambos formularios. Este informe amplía el [informe anterior de jornadas completas](Informe_permisos_jornada_completa.md).
