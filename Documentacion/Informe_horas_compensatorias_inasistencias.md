# Horas compensatorias e inasistencias proporcionales

**Informe de cambios del proyecto web de RR. HH. Lo Espejo**

Carpeta de trabajo `FuenteJV - copia (2)`. La entrega comprende cinco archivos web modificados y este informe. El cálculo sigue a cargo de `dbo.PU_CALCULAR_HORAS_TRABAJADOR`. Se conservaron la definición del procedimiento, los scripts SQL, los datos de asistencia y `Web.config`.

## Consulta en el sistema

En **Gestión de Marcaciones**, seleccione al trabajador y abra **Calcular Horas**. Elija el período y ejecute el cálculo. Cuando el período tiene registros compensatorios, se muestra **Horas compensatorias** debajo de la tabla general de permisos.

El panel resume la cantidad de permisos, las horas autorizadas, las utilizadas, las que quedaron sin utilizar, las pendientes y la cantidad de fechas por revisar. La tabla separa los intervalos **Al inicio** y **Al término** del horario que corresponde trabajar. Una fecha con varios permisos ocupa una sola fila. La columna de cantidad indica los registros de esa fecha.

Las **horas utilizadas** ya forman parte del total de horas justificadas. Sumarlas nuevamente duplicaría el abono. Las horas pendientes corresponden al tiempo cuya utilización queda por confirmar. Los estados de revisión se resaltan en amarillo. Un permiso intermedio puede aparecer para revisión sin horas abonadas en esta etapa.

### Ejemplos verificados con datos ficticios

| Permiso al inicio | Permiso al término | Horario exigible | Horas utilizadas | Inasistencia en días | Horas de inasistencia |
| --- | --- | --- | ---: | ---: | ---: |
| 07:30–09:30 | — | 09:30–15:30 | 2 h | 0,7500 | 6 h |
| — | 15:00–17:00 | 08:00–15:00 | 2 h | 0,7778 | 7 h |
| 08:00–09:00 | 15:00–17:00 | 09:00–15:00 | 3 h | 0,0000 | 0 h |

En los dos primeros ejemplos faltan marcaciones. En el tercero hay asistencia registrada y los eventuales atrasos se contabilizan por separado. La tabla general muestra ambos intervalos separados por una barra para distinguirlos del tramo de trabajo.

**Precisión de las fracciones.** El resumen y el detalle diario muestran dos decimales. Al situar el puntero sobre el valor de inasistencia se ven cuatro decimales. La tabla de compensatorios también presenta cuatro decimales directamente. Por ejemplo, siete horas de inasistencia en un turno de nueve se muestran como 0,78 días en el resumen de esa jornada y como 0,7778 en el desglose. El acumulado mensual proviene de SQL y evita sumar los valores redondeados de la pantalla.

## Inventario de objetos modificados

| Formulario o componente | Archivo | Objetos y cambios |
| --- | --- | --- |
| Gestión de Marcaciones | [GestionMarcaciones.aspx](../contenido/GestionRRHH/GestionMarcaciones.aspx) | Se agregaron `pnlCompensatorios`, `dgCompensatorios` y los indicadores `lblCantCompensatorios`, `lblCompAutorizadas`, `lblCompUtilizadas`, `lblCompSinUtilizar`, `lblCompPendientes` y `lblCompRevisar`. Se actualizaron la presentación del horario en `dgPermisosHoras`, la fracción de inasistencia en `dgCalculoHoras`, el mensaje de período vacío y la referencia al CSS. |
| Gestión de Marcaciones | [GestionMarcaciones.aspx.cs](../contenido/GestionRRHH/GestionMarcaciones.aspx.cs) | `mfCargarCalculoHoras` muestra la precisión del total mensual. `CargarPermisosHoras` llama al nuevo método `CargarCompensatorios`. `dgPermisosHoras_RowDataBound` resalta revisiones en ambas tablas y `limpiaPanelCalc` limpia los resultados anteriores. `btnExportarCalcExcel_Click` configura los cuatro horarios para Excel. `generaPDFLista1` identifica la sección de cada trabajador. |
| Reporte de marcaciones por trabajador | [RepMarcaTrabajadores.aspx.cs](../contenido/Reportes/RepMarcaTrabajadores.aspx.cs) | `generaPDFLista` incorpora el título de la sección de horas compensatorias con el nombre y RUT del trabajador. Se mantuvo el diseño de `RepMarcaTrabajadores.aspx`. |
| Presentación compartida | [ReporteHoras.cs](../App_Code/ReporteHoras.cs) | Se agregaron `DiasExactos`, `TramosPermiso`, `HorasCompensatorias` y `CompensatoriosPorFecha`. Se ajustaron `PermisosPorFecha`, `AgregarResumenPdf`, `ConfigurarPdf` y los títulos. El PDF individual y el masivo usan la misma tabla y muestran los totales de horas por trabajador. |
| Estilos | [EstiloRRHH.css](../css/EstiloRRHH.css) | Se ajustaron los espacios, los indicadores y el ancho de las columnas en `.compensatorios-horas` y `.tramos-permiso`. |

## Datos y exportaciones

- **Intervalos.** Excel conserva como horas numéricas `INICIO_COMPENSATORIO_ENTRADA`, `FIN_COMPENSATORIO_ENTRADA`, `INICIO_COMPENSATORIO_SALIDA` y `FIN_COMPENSATORIO_SALIDA`. El horario exigible se obtiene de `HORA_ENTRADA_EXIGIBLE` y `HORA_SALIDA_EXIGIBLE`.
- **Duraciones.** La pantalla y los PDF formatean los minutos autorizados, utilizados, no utilizados y pendientes que devuelve SQL. Los acumulados pueden superar 24 horas. La tabla muestra `ESTADO_COMPENSATORIO` y las columnas `INASISTENCIA` y `HORAS_INASISTENCIA_TEXTO` del día.
- **Salidas.** El PDF individual y el masivo incluyen la sección al existir registros compensatorios. El Excel conserva las hojas **Detalle diario** y **Resumen mensual**, sus fracciones numéricas y los totales del procedimiento.

## Verificación y publicación

| Prueba | Resultado |
| --- | --- |
| Precompilación de ASP.NET 4.8 | Correcta para las 36 páginas y las clases de `App_Code`. |
| HTML generado por Web Forms | Se verificaron los dos extremos, la utilización parcial, el estado pendiente, la inasistencia proporcional, el mes vacío y la limpieza del panel. |
| Muestra de 31 jornadas ficticias | Los 38 permisos en 30 fechas sumaron 67 h 30 min autorizadas. El desglose dio 50 h 15 min utilizadas, 6 h 15 min sin utilizar y 11 h pendientes. Hubo 12 fechas por revisar. |
| PDF individual y masivo | Se generaron y leyeron archivos de uno y dos trabajadores. Se verificaron el orden por persona, los intervalos separados, las fracciones y los totales. |
| Excel | Se verificaron 31 filas de detalle y una de resumen, además de los encabezados. Los cuatro horarios son numéricos y la fracción 0,7778 se conserva. |
| Compatibilidad | Se probaron una respuesta anterior sin los campos de compensatorios y permisos completos y administrativos de medio día. El panel nuevo se oculta cuando no corresponde. |

Las pruebas se ejecutaron con datos ficticios y salidas locales. Queda pendiente la comprobación visual en un navegador con una sesión del sitio publicado en IIS.

La actualización se entrega en el código fuente, sin publicar. Incluir los cinco archivos del inventario en el despliegue. **`App_Code/ReporteHoras.cs` figura sin seguimiento en Git** y es necesario para compilar los formularios.
