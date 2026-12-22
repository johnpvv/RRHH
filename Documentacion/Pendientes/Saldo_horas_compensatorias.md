# Saldo de horas compensatorias

**Estado pendiente.** Propuesta guardada para una etapa posterior. Requiere autorización para implementarse. No hay control de saldo activo ni una fecha de inicio definida.

## Alcance y relación con la asistencia

La [segunda etapa de permisos compensatorios](../Informe_permisos_intermedios_colacion_auditoria.md) ya distingue tiempo autorizado, utilizado, no utilizado, pendiente y excesos. El banco propuesto respondería cuánto tiempo tiene disponible una persona para pedir permisos. Consultar, recalcular o exportar la asistencia debe seguir siendo una operación de lectura.

## Reglas propuestas para validar al retomar

1. Abonar únicamente horas extraordinarias aprobadas y destinadas a compensación. Las marcaciones por sí solas no generan saldo.
2. Configurar un factor para las horas diurnas y conservar el aplicado a cada abono.
3. Configurar por separado el factor para las horas festivas. Los valores y el redondeo están por definir.
4. Permitir repartir el tiempo aprobado entre pago y compensación. La suma de ambos destinos no puede superar los minutos aprobados y un minuto pagado no se abona.
5. Impedir solicitudes que superen el disponible.
6. Reservar al registrar un permiso, incluso futuro. Validar y reservar en una única transacción por trabajador para evitar que dos solicitudes consuman el mismo saldo.
7. Descontar solo los minutos autorizados efectivamente utilizados. Liberar lo no utilizado y convertir la parte utilizada de la reserva en consumo en la misma operación.
8. Mantener reservado lo pendiente de revisión hasta que se resuelva.
9. Tratar el exceso de permiso como atraso según el cálculo de asistencia. No descontarlo del saldo.
10. Arrastrar el saldo entre meses.
11. Definir si los abonos vencen. Si vencen, consumir primero el que expire antes y registrar el vencimiento del remanente.
12. Permitir una carga inicial individual o masiva con fecha de corte, origen y validación de duplicados.
13. Exigir autorización y motivo para ajustes o correcciones. Anular reservas mediante liberación y corregir consumos con movimientos de reverso vinculados al original.
14. Mantener los atrasos de entrada, colación y salida anticipada separados del banco. No compensarlos automáticamente.

## Cálculo a una fecha de corte

Guardar minutos enteros y mostrar horas y minutos. Conservar separados los minutos originales y los convertidos. Una corrección debe afectar el concepto del movimiento original una sola vez.

- **Acumulado** = saldo inicial + abonos aprobados tras aplicar su factor.
- **Utilizado** = consumos confirmados, descontando sus reversos.
- **Vigente** = acumulado − utilizado + ajustes positivos − ajustes negativos − vencimientos. Considerar abonos, ajustes y vencimientos netos de sus reversos.
- **Reservado** = reservas activas pendientes de consumo, liberación o revisión.
- **Disponible** = vigente − reservado.

### Ejemplo de control

| Hecho | Vigente | Reservado | Disponible |
| --- | ---: | ---: | ---: |
| Saldo inicial | 8 h | 0 h | 8 h |
| Abono ya convertido de 2 h | 10 h | 0 h | 10 h |
| Solicitud por 3 h | 10 h | 3 h | 7 h |
| Se confirman 2 h de uso y se libera 1 h sin usar | 8 h | 0 h | 8 h |

Si esa última hora quedara en revisión, el disponible sería 7 h hasta resolverla. Repetir el proceso con las mismas marcas debe producir el mismo saldo.

## Diseño sugerido para una futura implementación

Los nombres son tentativos. Consultar el saldo desde la cartola de movimientos por trabajador y fecha. Evitar mantener una segunda cifra editable.

| Objeto propuesto | Responsabilidad |
| --- | --- |
| `M_HORAS_COMPENSATORIAS_MOV` | Identificar movimiento, trabajador, fecha efectiva, tipo, minutos de origen, factor aplicado, minutos resultantes, permiso, movimiento de origen, motivo, usuario responsable, fecha de creación y estado. |
| `TG_TIPO_MOV_HORAS_COMPENSATORIAS` | Catalogar saldo inicial, abono diurno, abono festivo, reserva, liberación, consumo, ajuste positivo, ajuste negativo, vencimiento y reverso. |
| Registro de autorizaciones | Vincular período y jornada de origen con minutos calculados, aprobados, pagados y destinados a compensación, junto con el responsable. |
| `M_CONSTANTES` | Evaluar los códigos `FACT_HE_DIA` y `FACT_HE_FES` cuando se definan los factores y su vigencia. |
| `GestionHorasCompensatorias.aspx` | Consultar cartola, saldo inicial, horas generadas, pagadas, abonadas, utilizadas, reservadas y disponibles. |
| `GestionPermisos.aspx` | Consultar disponibilidad y reservar, modificar o liberar minutos de permisos por horas. |
| `GestionMarcaciones.aspx` y `RepMarcaTrabajadores.aspx` | Permitir la consulta y la conciliación con la asistencia sin registrar movimientos al visualizar o exportar. |

### Controles necesarios

- Identificar al trabajador por `IDUSUARIO` y vincular el permiso por `IDPERMISO`. Distinguir al trabajador del usuario que registra la operación.
- Usar una clave de origen única para cada operación. Conciliar los cambios posteriores mediante diferencias auditables y respetar los períodos cerrados.
- La auditoría de `PU_CALCULAR_HORAS_TRABAJADOR` puede agrupar permisos coincidentes en una sola fila con varios `IDS_PERMISOS`. Distribuir una sola vez los minutos por tramo y permiso. Si el reparto no se puede determinar, dejarlo en revisión.
- Comprobar solicitudes simultáneas, anulación antes y después del consumo, utilización parcial, exceso, recálculo, cambio de mes, permisos superpuestos y vencimientos.

## Orden para retomar la implementación

1. Definir estructura, saldo inicial y cartola.
2. Incorporar autorización y distribución de horas extraordinarias.
3. Integrar disponibilidad y reservas en Gestión de Permisos.
4. Conciliar reservas con el uso efectivo informado por asistencia.
5. Incorporar ajustes, reversos, vencimientos si corresponden y cierres.
6. Preparar informes individuales y masivos en PDF y Excel.

**Decisiones pendientes de RR. HH.** Confirmar quién autoriza, fecha de corte y fuente del saldo inicial, factores, redondeos, vencimientos y tratamiento de correcciones en meses cerrados. Revisar primero la calidad de las horas extra calculadas ante marcas incompletas.
