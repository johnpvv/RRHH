# Revisión del cálculo de horas extraordinarias

**Etapa de análisis.** No se modificaron el procedimiento, los formularios ni los datos de asistencia. La [propuesta de saldo de horas compensatorias](Pendientes/Saldo_horas_compensatorias.md) queda aplazada.

## Punto de partida

Se revisaron los diez tipos activos de `TG_TIPO_PERMISO` y las condiciones de [PU_CALCULAR_HORAS_TRABAJADOR](../SQL/calculo%20horas.sql). Ocho tipos tienen duración por día, el administrativo admite jornada completa o media y el compensatorio se registra por horas. Esta revisión del catálogo confirma la cobertura por modalidad. No acredita que se haya probado cada tipo con datos reales.

## Pruebas del cálculo actual

Se comparó el código local con la definición instalada en SQL Server. Se ejecutó una copia temporal con datos ficticios de enero de 2027. El turno ordinario se fijó de 08:00 a 17:00. El día 28 se configuró como feriado sin jornada exigible.

| Día | Entrada | Última salida | Condición | Trabajo calculado | Extra calculada | Propuesta |
| --- | --- | --- | --- | ---: | ---: | --- |
| 04 | 08:00 | 17:30 | Ordinaria | 570 min | 30 min | Mantener 30 min |
| 05 | Sin marca | 17:30 | Falta entrada | 0 min | 30 min | Dejar en revisión y computar 0 min hasta aclarar |
| 06 | 07:30 | 17:00 | Entrada anticipada | 570 min | 0 min | Mantener 0 min |
| 07 | 08:00 | 16:30 | Permiso de 16:00 a 17:00 | 510 min | 0 min | Mantener como referencia las 17:00 |
| 08 | 08:00 | 17:00:59 | Menos de un minuto extra | 540 min | 0 min | Mantener 0 min |
| 11 | 08:00 | 17:01 | Un minuto extra | 541 min | 1 min | Mantener 1 min |
| 12 | 17:20 | 17:30 | Entrada posterior al turno | 10 min | 30 min | Limitar a 10 min de presencia registrada |
| 28 | 09:00 | 10:00 | Feriado sin jornada exigible | 60 min | 60 min festivos | Mantener 60 min festivos |

## Causa y propuesta

En días con jornada exigible, el bloque que genera `MINUTOS_EXTRAS` toma la diferencia entre el término original del turno y la última salida posterior. No exige entrada ni limita el inicio del cómputo cuando la persona entró después del término del turno.

1. Exigir entrada y salida válidas para reconocer horas extra. Ante marcas incompletas o incoherentes, señalar revisión y excluir el tiempo dudoso de los totales.
2. Contar minutos completos de presencia posterior al fin original del turno. En una jornada con un único par válido, empezar en la hora más tardía entre entrada y fin de turno. Evitar que un permiso de término adelante el inicio de las horas extra.
3. En jornadas con salidas y reingresos posteriores al turno, sumar solo los intervalos válidos trabajados sin duplicar minutos. Revisar las secuencias ambiguas antes de acreditarlas.
4. Conservar la clasificación diurna y festiva actual y la regla de última salida para salida anticipada. Mantener aparte los atrasos, los permisos, la colación y el eventual destino de las horas.
5. Antes de implementar, confirmar el criterio para marcas incompletas y reingresos. Después, validar los ocho casos, los intervalos separados, los turnos que cruzan medianoche y la coincidencia del detalle con los totales mensuales y las exportaciones.

**Alcance pendiente de autorización.** La propuesta se limita al cálculo de asistencia. No implica aprobar horas para pago, generar saldo ni descontar permisos.
