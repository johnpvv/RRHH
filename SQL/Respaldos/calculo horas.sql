CREATE OR ALTER PROCEDURE [dbo].[PU_CALCULAR_HORAS_TRABAJADOR]
    @RUT VARCHAR(20),
    @MES INT,
    @ANIO INT
AS
BEGIN
/*******************************************************************************
NOMBRE: pu_calcular_horas_trabajador
CREADOR: [John Vaccarella V.]
FECHA CREACIÓN: 06/11/2026
DESCRIPCIÓN:
Calcula las horas trabajadas, atrasos, horas extras e inasistencias
de un trabajador para un mes y año determinado.
Devuelve detalle diario y resumen mensual sin persistir los resultados.
Se suman atraso de entrada, exceso de colación, salida anticipada y exceso de permiso. Solo la entrada tiene tolerancia.
Los permisos vigentes de jornada completa justifican el turno en un acumulador separado.
El administrativo de medio día ajusta el horario exigible y abona solo minutos sin trabajar.
Los permisos intermedios tienen prioridad sobre la colación. Se devuelve un tercer detalle de auditoría.
*/
    SET NOCOUNT ON;

    BEGIN TRY

        ------------------------------------------------------------
        -- 1. Validar parámetros
        ------------------------------------------------------------
        IF @RUT IS NULL OR LTRIM(RTRIM(@RUT)) = ''
        BEGIN
            RAISERROR('Debe ingresar el RUT del trabajador.', 16, 1);
            RETURN;
        END;

        IF @MES NOT BETWEEN 1 AND 12 OR @ANIO < 2000
        BEGIN
            RAISERROR('El mes o año ingresado no es válido.', 16, 1);
            RETURN;
        END;

        DECLARE @FECHA_INI DATE = DATEFROMPARTS(@ANIO, @MES, 1);
        DECLARE @FECHA_FIN DATE = EOMONTH(@FECHA_INI);
        DECLARE @MINUTOS_TOLERANCIA_ATRASO INT = 5;
        DECLARE @MINUTOS_MAX_COLACION INT = 60;
        -- DESCRIPCION admite la hora entera (12) o la hora de reloj (12:00).
        DECLARE @INICIO_COLACION time, @FIN_COLACION time;
        ;WITH CONFIG AS
        (
            SELECT CODIGO, CASE WHEN TRY_CONVERT(int, V.HORA) BETWEEN 0 AND 23
                                THEN DATEADD(HOUR, TRY_CONVERT(int,V.HORA), CAST('00:00' AS time))
                                ELSE TRY_CONVERT(time,V.HORA) END AS HORA
            FROM dbo.M_CONSTANTES
            CROSS APPLY (VALUES (NULLIF(LTRIM(RTRIM(CONVERT(varchar(50),DESCRIPCION))),''))) V(HORA)
            WHERE CODIGO IN ('HINI_COLA','HFIN_COLA') AND ESTADO = 1
        )
        SELECT @INICIO_COLACION = CASE WHEN COUNT(CASE WHEN CODIGO = 'HINI_COLA' THEN 1 END) = 1
                                     THEN MAX(CASE WHEN CODIGO = 'HINI_COLA' THEN HORA END) END,
               @FIN_COLACION = CASE WHEN COUNT(CASE WHEN CODIGO = 'HFIN_COLA' THEN 1 END) = 1
                                     THEN MAX(CASE WHEN CODIGO = 'HFIN_COLA' THEN HORA END) END
        FROM CONFIG;
        -- Si falta la configuración o es ambigua, se revisa la pausa sin cobrar atraso.

        ------------------------------------------------------------
        -- 2. Identificar trabajador
        ------------------------------------------------------------
        DECLARE @IDUSUARIO INT;
        DECLARE @IDTURNOS INT;
        DECLARE @TIPO_TURNO INT;
        DECLARE @FERIADOS INT;

        SELECT @IDUSUARIO = U.IDUSUARIO
        FROM dbo.M_USUARIOS U
        WHERE LTRIM(RTRIM(U.RUT)) = LTRIM(RTRIM(@RUT));

        IF @IDUSUARIO IS NULL
        BEGIN
            RAISERROR('No se encontró un trabajador con el RUT indicado.', 16, 1);
            RETURN;
        END;

        ------------------------------------------------------------
        -- 3. Obtener turno vigente
        ------------------------------------------------------------
        IF (
            SELECT COUNT(*)
            FROM dbo.M_TURNO_USUARIOS
            WHERE IDUSUARIO = @IDUSUARIO
              AND ISNULL(IDESTADO, 1) <> 3
        ) = 0
        BEGIN
            RAISERROR('El trabajador no tiene un turno vigente asignado.', 16, 1);
            RETURN;
        END;

        IF (
            SELECT COUNT(*)
            FROM dbo.M_TURNO_USUARIOS
            WHERE IDUSUARIO = @IDUSUARIO
              AND ISNULL(IDESTADO, 1) <> 3
        ) > 1
        BEGIN
            RAISERROR('El trabajador tiene más de un turno vigente. Debe revisar sus asignaciones.', 16, 1);
            RETURN;
        END;

        SELECT
            @IDTURNOS = T.IDTURNOS,
            @TIPO_TURNO = T.TIPO_TURNO,
            @FERIADOS = T.FERIADOS
        FROM dbo.M_TURNO_USUARIOS TU
        INNER JOIN dbo.M_TURNOS T
            ON T.IDTURNOS = TU.IDTURNOS
        WHERE TU.IDUSUARIO = @IDUSUARIO
          AND ISNULL(TU.IDESTADO, 1) <> 3;

        IF @IDTURNOS IS NULL
        BEGIN
            RAISERROR('No fue posible identificar el turno del trabajador.', 16, 1);
            RETURN;
        END;

        ------------------------------------------------------------
        -- 4. Validar relaciones con relojes
        ------------------------------------------------------------
        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.M_USR_RELOJ
            WHERE IDUSUARIO = @IDUSUARIO
              AND ISNULL(IDESTADO, 1) <> 3
        )
        BEGIN
            RAISERROR('El trabajador no tiene relaciones vigentes con relojes. No es posible calcular sus horas.', 16, 1);
            RETURN;
        END;

        ------------------------------------------------------------
        -- 5. Generar calendario del mes
        ------------------------------------------------------------
        ;WITH CALENDARIO AS
        (
            SELECT @FECHA_INI AS FECHA

            UNION ALL

            SELECT DATEADD(DAY, 1, FECHA)
            FROM CALENDARIO
            WHERE FECHA < @FECHA_FIN
        )
        SELECT FECHA
        INTO #CALENDARIO
        FROM CALENDARIO
        OPTION (MAXRECURSION 31);

        ------------------------------------------------------------
        -- 6. Obtener jornada programada por día
        ------------------------------------------------------------
        SELECT
            C.FECHA,
            CASE
                WHEN EXISTS
                (
                    SELECT 1
                    FROM dbo.M_FERIADOS F
                    WHERE CAST(F.FERIADO AS DATE) = C.FECHA
                )
                THEN 1 ELSE 0
            END AS ES_FERIADO,

            TD.IDTURNODIA,
            H.IDHORA,

            H.HORA_INI,
            H.HORA_FIN,

            CASE
                WHEN TD.IDTURNODIA IS NOT NULL THEN 'SI' --1
                ELSE 'NO' -- 0
            END AS TIENE_TURNO,

            CASE
                WHEN EXISTS
                (
                    SELECT 1
                    FROM dbo.M_FERIADOS F
                    WHERE CAST(F.FERIADO AS DATE) = C.FECHA
                )
                AND ISNULL(@FERIADOS, 1) = 0
                THEN 0

                WHEN TD.IDTURNODIA IS NOT NULL THEN 1
                ELSE 0
            END AS EXIGE_JORNADA

        INTO #JORNADAS

        FROM #CALENDARIO C

        OUTER APPLY
        (
            SELECT TOP 1
                TD.IDTURNODIA,
                TD.IDHORA
            FROM dbo.M_TURNO_DIA TD
            WHERE TD.IDTURNOS = @IDTURNOS
              AND ISNULL(TD.IDESTADO, 1) <> 3
              AND
              (
                  (
                      @TIPO_TURNO = 0
                      AND TD.FECHA IS NULL
                      AND TD.IDDIA =
                          (DATEDIFF(DAY, '19000101', C.FECHA) % 7) + 1
                  )
                  OR
                  (
                      @TIPO_TURNO = 1
                      AND CAST(TD.FECHA AS DATE) = C.FECHA
                  )
              )
            ORDER BY TD.IDTURNODIA
        ) TD

        LEFT JOIN dbo.TG_HORAS H ON H.IDHORA = TD.IDHORA;

        ------------------------------------------------------------
        -- 7. Conservar el orden y detectar secuencias incompletas o simultáneas.
        -- La primera entrada y la última salida siguen siendo independientes.
        SELECT CONVERT(date,M.F_H_MARCA) AS FECHA, M.TIPO_MARCA, M.F_H_MARCA,
               ROW_NUMBER() OVER (PARTITION BY CONVERT(date,M.F_H_MARCA)
                                  ORDER BY M.F_H_MARCA,M.IDMARCACION) AS POS,
               LEAD(M.F_H_MARCA) OVER (PARTITION BY CONVERT(date,M.F_H_MARCA)
                                  ORDER BY M.F_H_MARCA,M.IDMARCACION) AS SIGUIENTE,
               LEAD(M.TIPO_MARCA) OVER (PARTITION BY CONVERT(date,M.F_H_MARCA)
                                  ORDER BY M.F_H_MARCA,M.IDMARCACION) AS TIPO_SIGUIENTE
        INTO #ORDEN
        FROM dbo.M_MARCACIONES M
        WHERE M.F_H_MARCA >= @FECHA_INI AND M.F_H_MARCA < DATEADD(DAY,1,@FECHA_FIN)
          AND ISNULL(M.IDESTADO,1) <> 3
          AND EXISTS (
              SELECT 1 FROM dbo.M_USR_RELOJ UR
              WHERE UR.IDUSUARIO = @IDUSUARIO AND ISNULL(UR.IDESTADO,1) <> 3
                AND UR.IDRELOJ = M.IDRELOJ
                AND CONVERT(varchar(50),UR.IDUSRELOJ) = M.CODIGO_EMP_RELOJ
          );

        SELECT FECHA,
               MIN(CASE WHEN TIPO_MARCA = 0 THEN F_H_MARCA END) AS ENTRADA_REAL,
               MAX(CASE WHEN TIPO_MARCA = 1 THEN F_H_MARCA END) AS SALIDA_REAL,
               CASE WHEN COUNT(*) % 2 = 0
                     AND COUNT(CASE WHEN TIPO_MARCA IS NULL OR TIPO_MARCA <> (POS-1)%2
                                      OR SIGUIENTE = F_H_MARCA THEN 1 END) = 0
                    THEN COUNT(*) ELSE 0 END AS SECUENCIA
        INTO #MARCAS
        FROM #ORDEN GROUP BY FECHA;

        ------------------------------------------------------------
        -- 8. Los permisos enteros se aplican por fecha. Solo el administrativo
        -- de 0,50 días se valida contra los extremos y la mitad del turno.
        -- Las marcas de fechas distintas no se vinculan en este cálculo.
        ------------------------------------------------------------
        ;WITH PERMISOS_CLASIFICADOS AS
        (
            SELECT J.FECHA, P.IDPERMISO, T.DESCRIPCION,
                CASE
                    WHEN P.DIAS >= 1 THEN 'Completa'
                    WHEN CONVERT(date, P.FECHA_INI) <> CONVERT(date, COALESCE(P.FECHA_FIN, P.FECHA_INI))
                         OR H.INICIO IS NULL OR H.FIN IS NULL OR H.INICIO >= H.FIN THEN 'Revisar'
                    WHEN CONVERT(time, P.HINICIO) = H.INICIO
                     AND CONVERT(time, P.HTERMINO) = C.MITAD THEN 'AM'
                    WHEN CONVERT(time, P.HINICIO) = C.MITAD
                     AND CONVERT(time, P.HTERMINO) = H.FIN THEN 'PM'
                    ELSE 'Revisar'
                END AS PARTE,
                C.MITAD
            FROM dbo.M_PERMISOS P
            INNER JOIN dbo.TG_TIPO_PERMISO T ON T.IDTIPOPERMISO = P.IDTIPOPERMISO
            INNER JOIN #JORNADAS J
                ON J.EXIGE_JORNADA = 1
               AND P.FECHA_INI < DATEADD(DAY, 1, J.FECHA)
               AND COALESCE(P.FECHA_FIN, P.FECHA_INI) >= J.FECHA
            CROSS APPLY (VALUES (CONVERT(time, J.HORA_INI), CONVERT(time, J.HORA_FIN))) H(INICIO, FIN)
            CROSS APPLY (VALUES (DATEADD(MILLISECOND,
                DATEDIFF(MILLISECOND, H.INICIO, H.FIN) / 2, H.INICIO))) C(MITAD)
            WHERE P.IDUSUARIO = @IDUSUARIO
              AND P.IDESTADO = 1
              AND ((T.TIPO_DURACION IN (1, 2) AND P.DIAS >= 1 AND P.DIAS = FLOOR(P.DIAS))
                OR (P.IDTIPOPERMISO = 3 AND T.TIPO_DURACION = 2 AND P.DIAS = 0.50))
              AND P.FECHA_INI < DATEADD(DAY, 1, @FECHA_FIN)
              AND COALESCE(P.FECHA_FIN, P.FECHA_INI) >= @FECHA_INI
              AND COALESCE(P.FECHA_FIN, P.FECHA_INI) >= CONVERT(DATE, P.FECHA_INI)
        ),
        PERMISOS_DIA AS
        (
            -- Agrupar por fecha impide que permisos repetidos dupliquen el abono.
            SELECT FECHA, COUNT(*) AS CANT_PERMISOS,
                   STRING_AGG(CONVERT(NVARCHAR(MAX), DESCRIPCION), N', ')
                       WITHIN GROUP (ORDER BY IDPERMISO) AS TIPO_PERMISO,
                   MAX(MITAD) AS MITAD,
                   COUNT(CASE WHEN PARTE = 'Completa' THEN 1 END) AS ENTEROS,
                   COUNT(CASE WHEN PARTE = 'AM' THEN 1 END) AS AM,
                   COUNT(CASE WHEN PARTE = 'PM' THEN 1 END) AS PM,
                   COUNT(CASE WHEN PARTE = 'Revisar' THEN 1 END) AS INVALIDOS
            FROM PERMISOS_CLASIFICADOS
            GROUP BY FECHA
        ),
        HORARIOS AS
        (
            SELECT J.*, ISNULL(P.CANT_PERMISOS, 0) AS CANT_PERMISOS, P.TIPO_PERMISO,
                ISNULL(P.INVALIDOS, 0) AS INVALIDOS, A.JORNADA_PERMISO,
                CASE WHEN A.JORNADA_PERMISO = 'Completa' THEN 1 ELSE 0 END AS PERMISO_DIA_COMPLETO,
                CASE WHEN A.JORNADA_PERMISO IN ('Mañana', 'Tarde') THEN 1 ELSE 0 END AS PERMISO_MEDIO_DIA,
                CASE WHEN P.ENTEROS = 0 AND P.AM = 1 AND P.PM = 1 AND P.INVALIDOS = 0 THEN 0
                     WHEN P.CANT_PERMISOS > 1 THEN 1 ELSE 0 END AS COINCIDENCIA,
                CASE WHEN A.JORNADA_PERMISO = 'Tarde' THEN P.MITAD
                     WHEN A.JORNADA_PERMISO IN ('Mañana', 'Completa') THEN H.INICIO END AS HORA_INICIO_PERMISO,
                CASE WHEN A.JORNADA_PERMISO = 'Mañana' THEN P.MITAD
                     WHEN A.JORNADA_PERMISO IN ('Tarde', 'Completa') THEN H.FIN END AS HORA_FIN_PERMISO,
                CASE WHEN A.JORNADA_PERMISO = 'Mañana' THEN P.MITAD ELSE H.INICIO END AS HORA_ENTRADA_EXIGIBLE,
                CASE WHEN A.JORNADA_PERMISO = 'Tarde' THEN P.MITAD ELSE H.FIN END AS HORA_SALIDA_EXIGIBLE,
                DATEDIFF(MINUTE, H.INICIO, H.FIN)
                  + CASE WHEN H.FIN <= H.INICIO THEN 1440 ELSE 0 END AS MINUTOS_TURNO
            FROM #JORNADAS J
            LEFT JOIN PERMISOS_DIA P ON P.FECHA = J.FECHA
            CROSS APPLY (VALUES (CONVERT(time, J.HORA_INI), CONVERT(time, J.HORA_FIN))) H(INICIO, FIN)
            CROSS APPLY (VALUES (
                CASE WHEN P.ENTEROS > 0 OR (P.AM > 0 AND P.PM > 0) THEN 'Completa'
                     WHEN P.AM > 0 THEN 'Mañana'
                     WHEN P.PM > 0 THEN 'Tarde' END
            )) A(JORNADA_PERMISO)
        )
        SELECT * INTO #HORARIOS FROM HORARIOS;

        ------------------------------------------------------------
        -- Compensatorios. Primero se descuentan permisos de
        -- jornada y administrativos. El saldo de horas no se modifica.
        ------------------------------------------------------------
        ;WITH SOLICITUDES AS
        (
            SELECT J.FECHA, P.IDPERMISO, T.DESCRIPCION,
                   J.HORA_ENTRADA_EXIGIBLE AS DESDE, J.HORA_SALIDA_EXIGIBLE AS HASTA,
                   CASE WHEN H.INICIO < J.HORA_ENTRADA_EXIGIBLE THEN J.HORA_ENTRADA_EXIGIBLE
                        ELSE H.INICIO END AS INICIO,
                   CASE WHEN H.FIN > J.HORA_SALIDA_EXIGIBLE THEN J.HORA_SALIDA_EXIGIBLE
                        ELSE H.FIN END AS FIN,
                   CASE WHEN J.EXIGE_JORNADA = 0 THEN 'Revisar sin jornada'
                        WHEN J.PERMISO_DIA_COMPLETO = 1 THEN 'Revisar coincidencia'
                        WHEN J.HORA_INI IS NULL OR J.HORA_FIN IS NULL
                          OR J.HORA_ENTRADA_EXIGIBLE >= J.HORA_SALIDA_EXIGIBLE
                          OR H.INICIO IS NULL OR H.FIN IS NULL OR H.INICIO >= H.FIN
                          OR H.INICIO < CONVERT(time,J.HORA_INI) OR H.FIN > CONVERT(time,J.HORA_FIN)
                          OR CONVERT(date,P.FECHA_INI) <> CONVERT(date,COALESCE(P.FECHA_FIN,P.FECHA_INI))
                          THEN 'Revisar horario'
                        WHEN H.FIN <= J.HORA_ENTRADA_EXIGIBLE OR H.INICIO >= J.HORA_SALIDA_EXIGIBLE
                          THEN 'Revisar coincidencia' END AS ERROR_PERMISO,
                   CASE WHEN H.INICIO < J.HORA_ENTRADA_EXIGIBLE OR H.FIN > J.HORA_SALIDA_EXIGIBLE
                        THEN 1 ELSE 0 END AS CRUCE_ADMIN
            FROM #HORARIOS J
            INNER JOIN dbo.M_PERMISOS P ON P.IDUSUARIO = @IDUSUARIO AND P.IDESTADO = 1
                AND P.IDTIPOPERMISO = 14
                AND P.FECHA_INI < DATEADD(DAY,1,J.FECHA)
                AND COALESCE(P.FECHA_FIN,P.FECHA_INI) >= J.FECHA
            INNER JOIN dbo.TG_TIPO_PERMISO T ON T.IDTIPOPERMISO = P.IDTIPOPERMISO AND T.TIPO_DURACION = 3
            CROSS APPLY (VALUES (CONVERT(time,P.HINICIO),CONVERT(time,P.HTERMINO))) H(INICIO,FIN)
        )
        SELECT * INTO #SOLICITUDES FROM SOLICITUDES;

        ;WITH ORDENADOS AS
        (
            -- El máximo acumulado también resuelve intervalos anidados.
            SELECT *, MAX(FIN) OVER (PARTITION BY FECHA ORDER BY INICIO, IDPERMISO
                       ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING) AS FIN_PREVIO
            FROM #SOLICITUDES WHERE ERROR_PERMISO IS NULL
        ),
        GRUPOS AS
        (
            SELECT *, SUM(CASE WHEN FIN_PREVIO >= INICIO THEN 0 ELSE 1 END)
                OVER (PARTITION BY FECHA ORDER BY INICIO, IDPERMISO ROWS UNBOUNDED PRECEDING) AS GRUPO
            FROM ORDENADOS
        ),
        BLOQUES AS
        (
            SELECT FECHA, DESDE, HASTA, GRUPO, MIN(INICIO) AS INICIO, MAX(FIN) AS FIN,
                   COUNT(*) AS CANTIDAD,
                   STRING_AGG(CONVERT(varchar(max),IDPERMISO),',') WITHIN GROUP (ORDER BY IDPERMISO) AS IDS,
                   MAX(CASE WHEN FIN_PREVIO > INICIO THEN 1 ELSE CRUCE_ADMIN END) AS CRUCE
            FROM GRUPOS
            GROUP BY FECHA, DESDE, HASTA, GRUPO
        )
        SELECT * INTO #BLOQUES FROM BLOQUES;

        ;WITH EXTREMOS AS
        (
            -- Solo se aplican bloques contiguos a un extremo exigible.
            -- Un bloque que cubre todo el turno se cuenta una sola vez.
            SELECT FECHA, MAX(CASE WHEN INICIO = DESDE THEN FIN END) AS FIN_INICIAL,
                   MIN(CASE WHEN FIN = HASTA AND INICIO > DESDE THEN INICIO END) AS INICIO_FINAL,
                   SUM(CASE WHEN INICIO = DESDE OR FIN = HASTA THEN DATEDIFF(MINUTE,INICIO,FIN)
                            ELSE 0 END) AS AUTORIZADOS,

                   MAX(CRUCE) AS CRUCE
            FROM #BLOQUES GROUP BY FECHA
        ),
        COMPENSATORIOS AS
        (
            SELECT S.FECHA, S.CANTIDAD, S.TIPO, E.FIN_INICIAL, E.INICIO_FINAL,
                   ISNULL(E.AUTORIZADOS,0) AS AUTORIZADOS,
                   COALESCE(S.ERROR_PERMISO,
                       CASE WHEN E.CRUCE = 1 THEN 'Revisar coincidencia' END) AS REVISION
            FROM (SELECT FECHA, COUNT(*) AS CANTIDAD, MAX(DESCRIPCION) AS TIPO,
                         MAX(ERROR_PERMISO) AS ERROR_PERMISO FROM #SOLICITUDES GROUP BY FECHA) S
            LEFT JOIN EXTREMOS E ON E.FECHA = S.FECHA
        )
        SELECT * INTO #COMPENSATORIOS FROM COMPENSATORIOS;

        -- 8.1. Emparejar cada salida interior con el regreso inmediato.
        -- El solapamiento debe ser positivo. Tocar un extremo no basta.
        SELECT O.FECHA, O.POS, O.F_H_MARCA AS SALIDA, O.SIGUIENTE AS REGRESO,
               M.SECUENCIA, J.EXIGE_JORNADA, J.PERMISO_MEDIO_DIA,
               CASE WHEN J.PERMISO_DIA_COMPLETO = 1 OR C.FIN_INICIAL = J.HORA_SALIDA_EXIGIBLE
                      OR CONVERT(time,O.F_H_MARCA) < COALESCE(C.FIN_INICIAL,J.HORA_ENTRADA_EXIGIBLE)
                      OR CONVERT(time,O.SIGUIENTE) > COALESCE(C.INICIO_FINAL,J.HORA_SALIDA_EXIGIBLE)
                    THEN 1 ELSE 0 END AS FUERA_JORNADA
        INTO #PAUSAS
        FROM #ORDEN O
        JOIN #MARCAS M ON M.FECHA = O.FECHA
        JOIN #HORARIOS J ON J.FECHA = O.FECHA
        LEFT JOIN #COMPENSATORIOS C ON C.FECHA = O.FECHA
        WHERE O.TIPO_MARCA = 1 AND O.TIPO_SIGUIENTE = 0;

        SELECT P.FECHA, P.POS, B.GRUPO,
               COUNT(*) OVER (PARTITION BY P.FECHA,P.POS) AS BLOQUES,
               COUNT(*) OVER (PARTITION BY B.FECHA,B.GRUPO) AS PAUSAS
        INTO #VINCULOS
        FROM #PAUSAS P JOIN #BLOQUES B ON B.FECHA = P.FECHA
          AND B.INICIO > B.DESDE AND B.FIN < B.HASTA
          AND CONVERT(time,P.SALIDA) < B.FIN AND CONVERT(time,P.REGRESO) > B.INICIO;

        -- 8.2. Una fila por autorización consolidada, incluso sin marcas.
        -- Los vínculos ambiguos se informan sin duplicar la autorización.
        ;WITH PERMISOS AS
        (
            SELECT B.FECHA, P.POS, B.IDS, B.CANTIDAD, B.INICIO, B.FIN,
                   P.SALIDA, P.REGRESO, B.CRUCE,
                   CASE WHEN M.FECHA IS NULL THEN 'Sin marcas'
                        WHEN M.SECUENCIA = 0 THEN 'Revisar secuencia'
                        WHEN P.POS IS NULL AND EXISTS (
                            SELECT 1 FROM #VINCULOS V2 WHERE V2.FECHA = B.FECHA AND V2.GRUPO = B.GRUPO
                        ) THEN 'Revisar coincidencia'
                        WHEN P.POS IS NULL AND CONVERT(time,M.SALIDA_REAL) BETWEEN B.INICIO AND B.FIN
                            THEN 'Revisar marcas'
                        WHEN P.POS IS NULL THEN 'Revisar utilización'
                        WHEN P.FUERA_JORNADA = 1 THEN 'Revisar horario'
                        ELSE 'Evaluable' END AS ESTADO
            FROM #BLOQUES B
            LEFT JOIN #MARCAS M ON M.FECHA = B.FECHA
            LEFT JOIN #VINCULOS V ON V.FECHA = B.FECHA AND V.GRUPO = B.GRUPO
                AND V.BLOQUES = 1 AND V.PAUSAS = 1
            LEFT JOIN #PAUSAS P ON P.FECHA = V.FECHA AND P.POS = V.POS
            WHERE B.INICIO > B.DESDE AND B.FIN < B.HASTA
        ),
        OTRAS AS
        (
            SELECT P.*,
                CASE WHEN P.SECUENCIA = 0 THEN 'Revisar secuencia'
                     WHEN EXISTS (SELECT 1 FROM #VINCULOS V WHERE V.FECHA = P.FECHA AND V.POS = P.POS)
                        THEN 'Revisar coincidencia'
                     WHEN P.EXIGE_JORNADA = 0 OR P.PERMISO_MEDIO_DIA = 1 THEN 'No aplica'
                     WHEN P.FUERA_JORNADA = 1 THEN 'Revisar horario'
                     WHEN CONVERT(time,P.SALIDA) >= @INICIO_COLACION
                      AND CONVERT(time,P.SALIDA) < @FIN_COLACION THEN 'Candidata'
                     ELSE 'Revisar colación' END AS ESTADO
            FROM #PAUSAS P
            WHERE NOT EXISTS (SELECT 1 FROM #VINCULOS V WHERE V.FECHA = P.FECHA AND V.POS = P.POS
                              AND V.BLOQUES = 1 AND V.PAUSAS = 1)
        ),
        MOV AS
        (
            SELECT FECHA, POS, IDS, CANTIDAD, INICIO, FIN, SALIDA, REGRESO, CRUCE,
                   'Compensatorio' AS CONCEPTO, ESTADO
            FROM PERMISOS
            UNION ALL
            SELECT FECHA, POS, NULL, 0, NULL, NULL, SALIDA, REGRESO, 0,
                   CASE WHEN ESTADO = 'Candidata' AND
                          COUNT(CASE WHEN ESTADO = 'Candidata' THEN 1 END) OVER (PARTITION BY FECHA) = 1
                        THEN 'Colación' ELSE 'Pausa' END,
                   CASE WHEN ESTADO = 'Candidata' THEN 'Revisar colación' ELSE ESTADO END
            FROM OTRAS
        )
        SELECT X.FECHA, X.POS, X.CONCEPTO, X.IDS, X.CANTIDAD, X.INICIO, X.FIN, X.SALIDA, X.REGRESO,
               D.DURACION, D.AUTORIZADOS, T.UTILIZADOS, T.ANTES, T.DESPUES,
               CASE WHEN X.CONCEPTO = 'Colación' AND D.DURACION > @MINUTOS_MAX_COLACION
                    THEN D.DURACION - @MINUTOS_MAX_COLACION ELSE 0 END AS EXCESO_COLACION,
               CASE WHEN X.CONCEPTO = 'Colación' THEN
                         CASE WHEN D.DURACION > @MINUTOS_MAX_COLACION THEN 'Atraso' ELSE 'Normal' END
                    WHEN X.ESTADO LIKE 'Revisar%' OR X.CONCEPTO = 'Pausa' THEN X.ESTADO
                    WHEN X.CRUCE = 1 THEN 'Revisar coincidencia'
                    WHEN X.ESTADO = 'Sin marcas' THEN 'Justificado sin marcas'
                    WHEN T.ANTES + T.DESPUES > 0 THEN 'Exceso de permiso'
                    WHEN T.UTILIZADOS < D.AUTORIZADOS THEN 'Uso parcial'
                    ELSE 'Justificado' END AS ESTADO,
               CASE WHEN X.CONCEPTO = 'Compensatorio' AND X.ESTADO LIKE 'Revisar%' THEN D.AUTORIZADOS ELSE 0 END AS PENDIENTES,
               CASE WHEN X.ESTADO = 'Evaluable' THEN D.DURACION ELSE 0 END AS AUSENCIA
        INTO #MOVIMIENTOS
        FROM MOV X
        CROSS APPLY (VALUES (CONVERT(time,X.SALIDA),CONVERT(time,X.REGRESO))) R(SALE,VUELVE)
        CROSS APPLY (VALUES (
            CONVERT(int,DATEDIFF_BIG(NANOSECOND,X.SALIDA,X.REGRESO)/CAST(60000000000 AS bigint)),
            CASE WHEN X.CONCEPTO = 'Colación' THEN @MINUTOS_MAX_COLACION
                 WHEN X.CONCEPTO = 'Compensatorio' THEN DATEDIFF(MINUTE,X.INICIO,X.FIN) ELSE 0 END
        )) D(DURACION,AUTORIZADOS)
        CROSS APPLY (VALUES (
            CASE WHEN X.CONCEPTO = 'Colación' THEN
                       CASE WHEN D.DURACION > @MINUTOS_MAX_COLACION THEN @MINUTOS_MAX_COLACION ELSE D.DURACION END
                 WHEN X.ESTADO = 'Sin marcas' THEN D.AUTORIZADOS
                 WHEN X.ESTADO = 'Evaluable' THEN CONVERT(int,DATEDIFF_BIG(NANOSECOND,
                      CASE WHEN R.SALE > X.INICIO THEN R.SALE ELSE X.INICIO END,
                      CASE WHEN R.VUELVE < X.FIN THEN R.VUELVE ELSE X.FIN END)/CAST(60000000000 AS bigint))
                 ELSE 0 END,
            CASE WHEN X.ESTADO = 'Evaluable' AND R.SALE < X.INICIO
                 THEN CONVERT(int,DATEDIFF_BIG(NANOSECOND,R.SALE,X.INICIO)/CAST(60000000000 AS bigint)) ELSE 0 END,
            CASE WHEN X.ESTADO = 'Evaluable' AND R.VUELVE > X.FIN
                 THEN CONVERT(int,DATEDIFF_BIG(NANOSECOND,X.FIN,R.VUELVE)/CAST(60000000000 AS bigint)) ELSE 0 END
        )) T(UTILIZADOS,ANTES,DESPUES);

        -- 8.3. Agregar antes de unir al calendario: una fila por fecha.
        ;WITH MOV_DIA AS
        (
            SELECT FECHA, SUM(CANTIDAD) AS CANTIDAD, SUM(AUSENCIA) AS AUSENCIA,
                   SUM(ANTES) AS ANTES, SUM(DESPUES) AS DESPUES,
                   SUM(CASE WHEN CONCEPTO = 'Compensatorio' THEN AUTORIZADOS ELSE 0 END) AS AUTORIZADOS,
                   SUM(CASE WHEN CONCEPTO = 'Compensatorio' THEN UTILIZADOS ELSE 0 END) AS UTILIZADOS,
                   SUM(PENDIENTES) AS PENDIENTES,
                   MAX(CASE WHEN CONCEPTO = 'Compensatorio' AND ESTADO LIKE 'Revisar%' THEN ESTADO END) AS REVISION,
                   MAX(CASE WHEN CONCEPTO = 'Pausa' AND ESTADO LIKE 'Revisar%' THEN 1 ELSE 0 END) AS REVISAR_PAUSA,
                   MAX(CASE WHEN CONCEPTO = 'Colación' THEN SALIDA END) AS SALIDA_COLACION,
                   MAX(CASE WHEN CONCEPTO = 'Colación' THEN REGRESO END) AS REGRESO_COLACION,
                   MAX(CASE WHEN CONCEPTO = 'Colación' THEN DURACION END) AS MINUTOS_COLACION,
                   SUM(EXCESO_COLACION) AS ATRASO_COLACION,
                   CASE WHEN COUNT(INICIO) = 1 THEN MIN(INICIO) END AS INICIO,
                   CASE WHEN COUNT(FIN) = 1 THEN MAX(FIN) END AS FIN
            FROM #MOVIMIENTOS GROUP BY FECHA
        )
        SELECT
            J.FECHA, J.ES_FERIADO, J.TIENE_TURNO, J.EXIGE_JORNADA,
            J.CANT_PERMISOS + ISNULL(C.CANTIDAD,0) AS CANT_PERMISOS,
            CASE WHEN C.FECHA IS NULL THEN J.TIPO_PERMISO
                 ELSE CONCAT_WS(N', ', J.TIPO_PERMISO,C.TIPO) END AS TIPO_PERMISO,
            D.COMPLETA AS PERMISO_DIA_COMPLETO,
            CASE WHEN D.COMPLETA = 1 THEN 0 ELSE J.PERMISO_MEDIO_DIA END AS PERMISO_MEDIO_DIA,
            CASE WHEN D.COMPLETA = 1 THEN 'Completa'
                 WHEN Z.CANTIDAD > 0 AND (C.AUTORIZADOS > 0 OR J.PERMISO_MEDIO_DIA = 1) THEN 'Mixto'
                 WHEN Z.CANTIDAD > 0 THEN 'Intermedio'
                 WHEN C.AUTORIZADOS > 0 AND A.DESDE > CONVERT(time,J.HORA_INI)
                      AND A.HASTA < CONVERT(time,J.HORA_FIN) THEN 'Ambos extremos'
                 WHEN C.FIN_INICIAL IS NOT NULL THEN 'Inicio'
                 WHEN C.INICIO_FINAL IS NOT NULL THEN 'Término'
                 ELSE J.JORNADA_PERMISO END AS JORNADA_PERMISO,
            -- No inventar un intervalo continuo cuando se autorizaron dos extremos.
            CASE WHEN D.COMPLETA = 1 THEN CONVERT(time,J.HORA_INI)
                 WHEN Z.CANTIDAD > 0 THEN CASE WHEN C.AUTORIZADOS = 0 AND J.PERMISO_MEDIO_DIA = 0 THEN Z.INICIO END
                 WHEN C.AUTORIZADOS > 0 THEN
                    CASE WHEN A.HASTA = CONVERT(time,J.HORA_FIN) THEN CONVERT(time,J.HORA_INI)
                         WHEN A.DESDE = CONVERT(time,J.HORA_INI) THEN A.HASTA END
                 ELSE J.HORA_INICIO_PERMISO END AS HORA_INICIO_PERMISO,
            CASE WHEN D.COMPLETA = 1 THEN CONVERT(time,J.HORA_FIN)
                 WHEN Z.CANTIDAD > 0 THEN CASE WHEN C.AUTORIZADOS = 0 AND J.PERMISO_MEDIO_DIA = 0 THEN Z.FIN END
                 WHEN C.AUTORIZADOS > 0 THEN
                    CASE WHEN A.HASTA = CONVERT(time,J.HORA_FIN) THEN A.DESDE
                         WHEN A.DESDE = CONVERT(time,J.HORA_INI) THEN CONVERT(time,J.HORA_FIN) END
                 ELSE J.HORA_FIN_PERMISO END AS HORA_FIN_PERMISO,
            A.DESDE AS HORA_ENTRADA_EXIGIBLE, A.HASTA AS HORA_SALIDA_EXIGIBLE,
            CASE WHEN C.FECHA IS NOT NULL THEN 1 ELSE 0 END AS PERMISO_COMPENSATORIO,
            ISNULL(C.CANTIDAD,0) AS CANT_PERMISOS_COMPENSATORIOS,
            Q.AUTORIZADOS AS MINUTOS_COMPENSATORIOS_AUTORIZADOS,
            Q.UTILIZADOS AS MINUTOS_COMPENSATORIOS_UTILIZADOS,
            Q.AUTORIZADOS - Q.UTILIZADOS - Q.PENDIENTES AS MINUTOS_COMPENSATORIOS_NO_UTILIZADOS,
            Q.PENDIENTES AS MINUTOS_COMPENSATORIOS_PENDIENTES,
            CASE WHEN C.FIN_INICIAL IS NOT NULL THEN J.HORA_ENTRADA_EXIGIBLE END AS INICIO_COMPENSATORIO_ENTRADA,
            C.FIN_INICIAL AS FIN_COMPENSATORIO_ENTRADA, C.INICIO_FINAL AS INICIO_COMPENSATORIO_SALIDA,
            CASE WHEN C.INICIO_FINAL IS NOT NULL THEN J.HORA_SALIDA_EXIGIBLE END AS FIN_COMPENSATORIO_SALIDA,
            E.ESTADO AS ESTADO_COMPENSATORIO, J.MINUTOS_TURNO,
            CASE WHEN J.CANT_PERMISOS = 0 AND C.FECHA IS NULL THEN 'Sin permiso completo'
                 WHEN D.COMPLETA = 1 AND M.FECHA IS NOT NULL THEN 'Revisar marcas'
                 WHEN C.REVISION IS NOT NULL THEN C.REVISION
                 WHEN J.MINUTOS_TURNO IS NULL OR J.INVALIDOS > 0 THEN 'Revisar horario'
                 WHEN J.COINCIDENCIA = 1 THEN 'Revisar coincidencia'
                 WHEN A.MARCAS_INCOMPLETAS = 1 THEN 'Revisar marcas'
                 WHEN S.SUPERPUESTOS > 0 THEN 'Revisar superposición'
                 WHEN C.FECHA IS NOT NULL THEN E.ESTADO
                 ELSE 'Justificado' END AS ESTADO_PERMISO,
            CASE WHEN D.COMPLETA = 1 THEN CASE WHEN M.FECHA IS NULL THEN ISNULL(J.MINUTOS_TURNO,0) ELSE 0 END
                 ELSE Q.UTILIZADOS + CASE WHEN J.PERMISO_MEDIO_DIA = 1
                    THEN DATEDIFF(MINUTE,J.HORA_INICIO_PERMISO,J.HORA_FIN_PERMISO) - S.SUPERPUESTOS
                    ELSE 0 END END AS MINUTOS_PERMISO,
            J.HORA_INI AS HORA_ENTRADA_TURNO,
            J.HORA_FIN AS HORA_SALIDA_TURNO,
            M.ENTRADA_REAL,
            M.SALIDA_REAL,
            ISNULL(Z.CANTIDAD,0) AS CANT_PERMISOS_INTERMEDIOS,
            ISNULL(Z.AUSENCIA,0) AS MINUTOS_AUSENCIA_INTERMEDIA,
            ISNULL(Z.ANTES,0) AS MINUTOS_EXCESO_SALIDA_PERMISO,
            ISNULL(Z.DESPUES,0) AS MINUTOS_EXCESO_REGRESO_PERMISO,
            ISNULL(Z.ANTES + Z.DESPUES,0) AS MINUTOS_EXCESO_PERMISO,
            CASE WHEN M.SECUENCIA IS NULL THEN 'Sin marcas'
                 WHEN M.SECUENCIA = 0 THEN 'Revisar secuencia' ELSE 'Normal' END AS ESTADO_SECUENCIA_MARCAS,
            CASE WHEN ISNULL(Z.CANTIDAD,0) = 0 THEN 'Sin permiso intermedio'
                 WHEN Z.REVISION IS NOT NULL THEN Z.REVISION
                 WHEN Z.ANTES + Z.DESPUES > 0 THEN 'Exceso de permiso'
                 WHEN Z.UTILIZADOS < Z.AUTORIZADOS THEN 'Uso parcial'
                 ELSE 'Justificado' END AS ESTADO_PERMISO_INTERMEDIO,
            Z.SALIDA_COLACION, Z.REGRESO_COLACION, Z.MINUTOS_COLACION,
            ISNULL(Z.ATRASO_COLACION,0) AS MINUTOS_ATRASO_COLACION,
            CASE WHEN J.PERMISO_MEDIO_DIA = 1 THEN 'No aplica'
                 WHEN M.SECUENCIA IS NULL THEN 'Sin marcas'
                 WHEN M.SECUENCIA = 0 THEN 'Revisar'
                 WHEN J.EXIGE_JORNADA = 0 THEN 'No aplica'
                 WHEN Z.ATRASO_COLACION > 0 THEN 'Atraso'
                 WHEN Z.REVISAR_PAUSA = 1 THEN 'Revisar'
                 WHEN Z.SALIDA_COLACION IS NULL THEN 'Presunta'
                 ELSE 'Normal' END AS ESTADO_COLACION,

            CASE
                WHEN M.ENTRADA_REAL IS NOT NULL
                 AND M.SALIDA_REAL IS NOT NULL
                THEN DATEDIFF(MINUTE, M.ENTRADA_REAL,
                    CASE
                        WHEN M.SALIDA_REAL < M.ENTRADA_REAL
                        THEN DATEADD(DAY, 1, M.SALIDA_REAL)
                        ELSE M.SALIDA_REAL
                    END)
                ELSE 0
            END - ISNULL(Z.AUSENCIA,0) AS MINUTOS_TRABAJADOS,


            -- Conservar los cinco minutos de tolerancia sobre la entrada exigible.
            CASE WHEN J.EXIGE_JORNADA = 1
                   AND DATEDIFF(MINUTE, A.DESDE, R.ENTRADA) > @MINUTOS_TOLERANCIA_ATRASO
                 THEN DATEDIFF(MINUTE, A.DESDE,
                    CASE WHEN A.HASTA < CONVERT(time,J.HORA_FIN) AND R.ENTRADA > A.HASTA
                         THEN A.HASTA ELSE R.ENTRADA END)
                 ELSE 0 END AS MINUTOS_ATRASO,

            -- Usar la última salida válida del día, independientemente de la secuencia de colación.
            -- El cálculo diario no vincula marcas de fechas distintas.
            CASE WHEN V.ESTADO_SALIDA = 'Evaluable'
                       AND R.SALIDA < A.HASTA
                 THEN CONVERT(INT, DATEDIFF_BIG(NANOSECOND,
                         CASE WHEN A.DESDE > CONVERT(time,J.HORA_INI) AND R.SALIDA < A.DESDE
                              THEN A.DESDE ELSE R.SALIDA END,
                         A.HASTA) / CAST(60000000000 AS BIGINT))
                 ELSE 0 END AS MINUTOS_SALIDA_ANTICIPADA,
            V.ESTADO_SALIDA,

            -- Sumar las proporciones sin redondear cada día a centésimas.
            CAST(CASE WHEN F.SIN_ASISTENCIA = 0 THEN 0
                      WHEN Q.AUTORIZADOS > 0 THEN I.AUSENCIA * 1.0 / NULLIF(J.MINUTOS_TURNO,0)
                      WHEN J.PERMISO_MEDIO_DIA = 1 THEN 0.50 ELSE 1 END AS DECIMAL(16,10)) AS FRACCION_AUSENCIA,
            I.AUSENCIA AS MINUTOS_INASISTENCIA,

            CASE
                WHEN M.ENTRADA_REAL IS NOT NULL
                 AND M.SALIDA_REAL IS NOT NULL
                 AND J.EXIGE_JORNADA = 0
                THEN DATEDIFF
                (
                    MINUTE,
                    M.ENTRADA_REAL,
                    CASE
                        WHEN M.SALIDA_REAL < M.ENTRADA_REAL
                        THEN DATEADD(DAY, 1, M.SALIDA_REAL)
                        ELSE M.SALIDA_REAL
                    END
                )

                WHEN M.SALIDA_REAL IS NOT NULL
                 AND J.EXIGE_JORNADA = 1
                 AND J.HORA_FIN IS NOT NULL
                THEN
                    CASE
                        WHEN CAST(M.SALIDA_REAL AS TIME) > CAST(J.HORA_FIN AS TIME)
                        THEN DATEDIFF
                        (
                            MINUTE,
                            CAST(J.HORA_FIN AS TIME),
                            CAST(M.SALIDA_REAL AS TIME)
                        )
                        ELSE 0
                    END

                ELSE 0
            END AS MINUTOS_EXTRAS
        INTO #RESULTADO_BASE
        FROM #HORARIOS J
        LEFT JOIN #COMPENSATORIOS C ON C.FECHA = J.FECHA
        LEFT JOIN MOV_DIA Z ON Z.FECHA = J.FECHA
        LEFT JOIN #MARCAS M ON M.FECHA = J.FECHA
        -- Intersección entre permiso y presencia, en la misma base de minutos
        -- que MINUTOS_TRABAJADOS. Las extras mantienen el fin del turno original.
        CROSS APPLY (VALUES (CONVERT(time, M.ENTRADA_REAL), CONVERT(time, M.SALIDA_REAL))) R(ENTRADA, SALIDA)
        CROSS APPLY (VALUES (
            CASE WHEN J.PERMISO_MEDIO_DIA = 1 AND R.ENTRADA < R.SALIDA
                      AND R.ENTRADA < J.HORA_FIN_PERMISO AND R.SALIDA > J.HORA_INICIO_PERMISO
                 THEN DATEDIFF(MINUTE,
                    CASE WHEN R.ENTRADA > J.HORA_INICIO_PERMISO THEN R.ENTRADA ELSE J.HORA_INICIO_PERMISO END,
                    CASE WHEN R.SALIDA < J.HORA_FIN_PERMISO THEN R.SALIDA ELSE J.HORA_FIN_PERMISO END)
                 ELSE 0 END
        )) S(SUPERPUESTOS)
        CROSS APPLY (VALUES (
            CASE WHEN J.PERMISO_DIA_COMPLETO = 1 OR C.FIN_INICIAL = J.HORA_SALIDA_EXIGIBLE
                 THEN 1 ELSE 0 END
        )) D(COMPLETA)
        CROSS APPLY (VALUES (
            CASE WHEN D.COMPLETA = 1 THEN CONVERT(time,J.HORA_INI)
                 ELSE COALESCE(C.FIN_INICIAL, J.HORA_ENTRADA_EXIGIBLE) END,
            CASE WHEN D.COMPLETA = 1 THEN CONVERT(time,J.HORA_FIN)
                 ELSE COALESCE(C.INICIO_FINAL, J.HORA_SALIDA_EXIGIBLE) END,
            CASE WHEN M.FECHA IS NOT NULL AND (R.ENTRADA IS NULL OR R.SALIDA IS NULL OR R.ENTRADA >= R.SALIDA)
                 THEN 1 ELSE 0 END
        )) A(DESDE,HASTA,MARCAS_INCOMPLETAS)
        -- El tramo inicial se usa hasta la primera entrada. El final, desde
        -- la última salida. Con un par incompleto se deja el abono pendiente.
        CROSS APPLY (VALUES (
            CASE WHEN M.FECHA IS NULL THEN ISNULL(C.AUTORIZADOS,0)
                 WHEN D.COMPLETA = 1 OR A.MARCAS_INCOMPLETAS = 1 THEN 0
                 ELSE
                   CASE WHEN C.FIN_INICIAL IS NOT NULL AND R.ENTRADA > J.HORA_ENTRADA_EXIGIBLE
                        THEN DATEDIFF(MINUTE,J.HORA_ENTRADA_EXIGIBLE,
                            CASE WHEN R.ENTRADA < C.FIN_INICIAL THEN R.ENTRADA ELSE C.FIN_INICIAL END)
                        ELSE 0 END
                   + CASE WHEN C.INICIO_FINAL IS NOT NULL AND R.SALIDA < J.HORA_SALIDA_EXIGIBLE
                        THEN DATEDIFF(MINUTE,
                            CASE WHEN R.SALIDA > C.INICIO_FINAL THEN R.SALIDA ELSE C.INICIO_FINAL END,
                            J.HORA_SALIDA_EXIGIBLE)
                        ELSE 0 END
            END,
            -- Si ambas marcas quedan de un solo lado del horario exigible,
            -- no atribuir a trabajo minutos que esa pareja no acredita.
            CASE WHEN M.FECHA IS NULL THEN 0
                 WHEN D.COMPLETA = 1 OR A.MARCAS_INCOMPLETAS = 1 THEN ISNULL(C.AUTORIZADOS,0)
                 WHEN R.SALIDA < C.FIN_INICIAL THEN DATEDIFF(MINUTE,
                      CASE WHEN R.SALIDA < J.HORA_ENTRADA_EXIGIBLE THEN J.HORA_ENTRADA_EXIGIBLE ELSE R.SALIDA END,
                      C.FIN_INICIAL)
                 WHEN R.ENTRADA > C.INICIO_FINAL THEN DATEDIFF(MINUTE,C.INICIO_FINAL,
                      CASE WHEN R.ENTRADA > J.HORA_SALIDA_EXIGIBLE THEN J.HORA_SALIDA_EXIGIBLE ELSE R.ENTRADA END)
                 ELSE 0 END
        )) U(UTILIZADOS,PENDIENTES)
        CROSS APPLY (VALUES (
            ISNULL(C.AUTORIZADOS,0) + ISNULL(Z.AUTORIZADOS,0),
            U.UTILIZADOS + ISNULL(Z.UTILIZADOS,0), U.PENDIENTES + ISNULL(Z.PENDIENTES,0)
        )) Q(AUTORIZADOS,UTILIZADOS,PENDIENTES)
        CROSS APPLY (VALUES (
            CASE WHEN C.FECHA IS NULL THEN 'Sin compensatorio'
                 WHEN C.REVISION IS NOT NULL THEN C.REVISION
                 WHEN U.PENDIENTES > 0 THEN 'Revisar marcas'
                 WHEN Z.REVISION IS NOT NULL THEN Z.REVISION
                 WHEN Z.ANTES + Z.DESPUES > 0 THEN 'Exceso de permiso'
                 WHEN Q.UTILIZADOS = 0 THEN 'No utilizado'
                 WHEN Q.UTILIZADOS < Q.AUTORIZADOS THEN 'Uso parcial'
                 ELSE 'Justificado' END
        )) E(ESTADO)
        CROSS APPLY (VALUES (
            CASE WHEN J.EXIGE_JORNADA = 1 AND M.ENTRADA_REAL IS NULL AND M.SALIDA_REAL IS NULL
                   AND D.COMPLETA = 0 THEN 1 ELSE 0 END
        )) F(SIN_ASISTENCIA)
        CROSS APPLY (VALUES (
            CASE WHEN F.SIN_ASISTENCIA = 0 THEN 0
                 WHEN J.PERMISO_MEDIO_DIA = 1 OR Q.AUTORIZADOS > 0
                 THEN DATEDIFF(MINUTE,A.DESDE,A.HASTA) - ISNULL(Z.UTILIZADOS,0)
                 ELSE ISNULL(J.MINUTOS_TURNO,0) END
        )) I(AUSENCIA)
        CROSS APPLY (VALUES (
            CASE WHEN J.EXIGE_JORNADA = 0 OR (D.COMPLETA = 1 AND M.FECHA IS NULL) THEN 'No aplica'
                 WHEN J.HORA_INI IS NULL OR J.HORA_FIN IS NULL OR A.DESDE >= A.HASTA THEN 'Revisar'
                 WHEN M.FECHA IS NULL THEN 'Sin marcas'
                 WHEN M.SALIDA_REAL IS NULL THEN 'Revisar'
                 ELSE 'Evaluable' END
        )) V(ESTADO_SALIDA);


		------------------------------------------------------------
		-- 9. Resultado diario con clasificación de horas extras
		------------------------------------------------------------
		SELECT
			@IDUSUARIO AS IDUSUARIO,
			@RUT AS RUT,
			@IDTURNOS AS IDTURNOS,
			B.FECHA,

			CASE (DATEDIFF(DAY, '19000101', B.FECHA) % 7) + 1
				WHEN 1 THEN 'Lunes'
				WHEN 2 THEN 'Martes'
				WHEN 3 THEN 'Miércoles'
				WHEN 4 THEN 'Jueves'
				WHEN 5 THEN 'Viernes'
				WHEN 6 THEN 'Sábado'
				WHEN 7 THEN 'Domingo'
			END AS DIA,

			B.ES_FERIADO,
			B.TIENE_TURNO,
			B.EXIGE_JORNADA,

			B.HORA_ENTRADA_TURNO,
			B.HORA_SALIDA_TURNO,
			B.ENTRADA_REAL,
			B.SALIDA_REAL,

			-- Minutos trabajados
			B.MINUTOS_TRABAJADOS,

			-- Horas trabajadas en formato H y M
			CAST(B.MINUTOS_TRABAJADOS / 60 AS VARCHAR(10))
				+ 'H ' +
			RIGHT('0' + CAST(B.MINUTOS_TRABAJADOS % 60 AS VARCHAR(2)), 2)
				+ 'M' AS HORAS_TRABAJADAS_TEXTO,

			-- Atrasos
			B.MINUTOS_ATRASO,

			CAST(B.MINUTOS_ATRASO / 60 AS VARCHAR(10))
				+ 'H ' +
			RIGHT('0' + CAST(B.MINUTOS_ATRASO % 60 AS VARCHAR(2)), 2)
				+ 'M' AS HORAS_ATRASO_TEXTO,

			-- Extras totales
			B.MINUTOS_EXTRAS,

			CAST(B.MINUTOS_EXTRAS / 60 AS VARCHAR(10))
				+ 'H ' +
			RIGHT('0' + CAST(B.MINUTOS_EXTRAS % 60 AS VARCHAR(2)), 2)
				+ 'M' AS HORAS_EXTRAS_TEXTO,

			-- Extras diurnas:
			-- Lunes a viernes, incluyendo días hábiles sin turno.
			-- Los feriados con FERIADOS = 0 se clasifican como festivos.
			CASE
				WHEN (DATEDIFF(DAY, '19000101', B.FECHA) % 7) + 1
						BETWEEN 1 AND 5
				 AND NOT (B.ES_FERIADO = 1 AND ISNULL(@FERIADOS, 1) = 0)
				THEN B.MINUTOS_EXTRAS
				ELSE 0
			END AS MINUTOS_EXTRAS_DIURNAS,

			CAST(
				CASE
					WHEN (DATEDIFF(DAY, '19000101', B.FECHA) % 7) + 1
							BETWEEN 1 AND 5
					 AND NOT (B.ES_FERIADO = 1 AND ISNULL(@FERIADOS, 1) = 0)
					THEN B.MINUTOS_EXTRAS
					ELSE 0
				END / 60 AS VARCHAR(10)
			)
			+ 'H ' +
			RIGHT('0' + CAST(
				CASE
					WHEN (DATEDIFF(DAY, '19000101', B.FECHA) % 7) + 1
							BETWEEN 1 AND 5
					 AND NOT (B.ES_FERIADO = 1 AND ISNULL(@FERIADOS, 1) = 0)
					THEN B.MINUTOS_EXTRAS
					ELSE 0
				END % 60 AS VARCHAR(2)), 2)
			+ 'M' AS HORAS_EXTRAS_DIURNAS_TEXTO,

			-- Extras festivas:
			-- Sábados, domingos y feriados no considerados laborables.
			CASE
				WHEN (DATEDIFF(DAY, '19000101', B.FECHA) % 7) + 1
						IN (6, 7)
				  OR (B.ES_FERIADO = 1 AND ISNULL(@FERIADOS, 1) = 0)
				THEN B.MINUTOS_EXTRAS
				ELSE 0
			END AS MINUTOS_EXTRAS_FESTIVAS,

			CAST(
				CASE
					WHEN (DATEDIFF(DAY, '19000101', B.FECHA) % 7) + 1
							IN (6, 7)
					  OR (B.ES_FERIADO = 1 AND ISNULL(@FERIADOS, 1) = 0)
					THEN B.MINUTOS_EXTRAS
					ELSE 0
				END / 60 AS VARCHAR(10)
			)
			+ 'H ' +
			RIGHT('0' + CAST(
				CASE
					WHEN (DATEDIFF(DAY, '19000101', B.FECHA) % 7) + 1
							IN (6, 7)
					  OR (B.ES_FERIADO = 1 AND ISNULL(@FERIADOS, 1) = 0)
					THEN B.MINUTOS_EXTRAS
					ELSE 0
				END % 60 AS VARCHAR(2)), 2)
			+ 'M' AS HORAS_EXTRAS_FESTIVAS_TEXTO,

            CAST(B.FRACCION_AUSENCIA AS DECIMAL(6,4)) AS INASISTENCIA,
            B.SALIDA_COLACION, B.REGRESO_COLACION, B.MINUTOS_COLACION,
            CAST(B.MINUTOS_COLACION / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(B.MINUTOS_COLACION % 60 AS VARCHAR(2)), 2) + 'M' AS HORAS_COLACION_TEXTO,
            B.ESTADO_COLACION, B.MINUTOS_ATRASO_COLACION,
            CAST(B.MINUTOS_ATRASO_COLACION / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(B.MINUTOS_ATRASO_COLACION % 60 AS VARCHAR(2)), 2) + 'M' AS HORAS_ATRASO_COLACION_TEXTO,
            A.TOTAL AS MINUTOS_ATRASO_TOTAL,
            CAST(A.TOTAL / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(A.TOTAL % 60 AS VARCHAR(2)), 2) + 'M' AS HORAS_ATRASO_TOTAL_TEXTO,
            B.MINUTOS_SALIDA_ANTICIPADA,
            CAST(B.MINUTOS_SALIDA_ANTICIPADA / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(B.MINUTOS_SALIDA_ANTICIPADA % 60 AS VARCHAR(2)), 2) + 'M' AS HORAS_SALIDA_ANTICIPADA_TEXTO,
            CASE WHEN B.ESTADO_SALIDA <> 'Evaluable' THEN B.ESTADO_SALIDA
                 WHEN B.MINUTOS_SALIDA_ANTICIPADA > 0 THEN 'Anticipada'
                 ELSE 'Normal' END AS ESTADO_SALIDA,
            CASE WHEN B.CANT_PERMISOS > 0 THEN 'SI' ELSE 'NO' END AS TIENE_PERMISO,
            B.TIPO_PERMISO, B.CANT_PERMISOS,
            B.PERMISO_DIA_COMPLETO,
            B.ESTADO_PERMISO, B.MINUTOS_PERMISO,
            CAST(B.MINUTOS_PERMISO / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(B.MINUTOS_PERMISO % 60 AS VARCHAR(2)), 2) + 'M' AS HORAS_PERMISO_TEXTO,
            B.PERMISO_MEDIO_DIA, B.JORNADA_PERMISO,
            B.HORA_INICIO_PERMISO, B.HORA_FIN_PERMISO,
            B.HORA_ENTRADA_EXIGIBLE, B.HORA_SALIDA_EXIGIBLE,
            B.MINUTOS_INASISTENCIA,
            CAST(B.MINUTOS_INASISTENCIA / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(B.MINUTOS_INASISTENCIA % 60 AS VARCHAR(2)), 2) + 'M' AS HORAS_INASISTENCIA_TEXTO,
            B.PERMISO_COMPENSATORIO, B.CANT_PERMISOS_COMPENSATORIOS, B.ESTADO_COMPENSATORIO,
            B.INICIO_COMPENSATORIO_ENTRADA, B.FIN_COMPENSATORIO_ENTRADA,
            B.INICIO_COMPENSATORIO_SALIDA, B.FIN_COMPENSATORIO_SALIDA,
            B.MINUTOS_COMPENSATORIOS_AUTORIZADOS, B.MINUTOS_COMPENSATORIOS_UTILIZADOS,
            B.MINUTOS_COMPENSATORIOS_NO_UTILIZADOS, B.MINUTOS_COMPENSATORIOS_PENDIENTES,
            CAST(B.MINUTOS_COMPENSATORIOS_UTILIZADOS / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(B.MINUTOS_COMPENSATORIOS_UTILIZADOS % 60 AS VARCHAR(2)), 2) + 'M' AS HORAS_COMPENSATORIAS_UTILIZADAS_TEXTO,
            B.CANT_PERMISOS_INTERMEDIOS, B.MINUTOS_AUSENCIA_INTERMEDIA,
            B.MINUTOS_EXCESO_SALIDA_PERMISO, B.MINUTOS_EXCESO_REGRESO_PERMISO, B.MINUTOS_EXCESO_PERMISO,
            CAST(B.MINUTOS_EXCESO_PERMISO / 60 AS varchar(10)) + 'H ' +
            RIGHT('0' + CAST(B.MINUTOS_EXCESO_PERMISO % 60 AS varchar(2)),2) + 'M' AS HORAS_EXCESO_PERMISO_TEXTO,
            B.ESTADO_PERMISO_INTERMEDIO, B.ESTADO_SECUENCIA_MARCAS
        INTO #RESULTADO
        FROM #RESULTADO_BASE B
        CROSS APPLY (VALUES (
            B.MINUTOS_ATRASO + B.MINUTOS_ATRASO_COLACION + B.MINUTOS_SALIDA_ANTICIPADA + B.MINUTOS_EXCESO_PERMISO
        )) A(TOTAL);

		-- Primer resultado: detalle diario
		SELECT *
		FROM #RESULTADO
		ORDER BY FECHA;



		------------------------------------------------------------
		-- 10. Resumen mensual
		------------------------------------------------------------
		SELECT
			@IDUSUARIO AS IDUSUARIO,
			@RUT AS RUT,
			@ANIO AS ANIO,
			@MES AS MES,
			-- Días trabajados
			COUNT(DISTINCT CASE
				WHEN MINUTOS_TRABAJADOS > 0 THEN FECHA
			END) AS TOTAL_DIAS_TRABAJADOS,
			-- Horas trabajadas
			SUM(MINUTOS_TRABAJADOS) AS TOTAL_MINUTOS_TRABAJADOS,
			CAST(SUM(MINUTOS_TRABAJADOS) / 60.0 AS DECIMAL(10,2))
				AS TOTAL_HORAS_TRABAJADAS,
			CAST(SUM(MINUTOS_TRABAJADOS) / 60 AS VARCHAR(10))
				+ 'H ' +
			RIGHT('0' + CAST(SUM(MINUTOS_TRABAJADOS) % 60 AS VARCHAR(2)), 2)
				+ 'M' AS TOTAL_HORAS_TRABAJADAS_TEXTO,
			-- Atrasos
			SUM(MINUTOS_ATRASO) AS TOTAL_MINUTOS_ATRASO,
			CAST(SUM(MINUTOS_ATRASO) / 60 AS VARCHAR(10))
				+ 'H ' +
			RIGHT('0' + CAST(SUM(MINUTOS_ATRASO) % 60 AS VARCHAR(2)), 2)
				+ 'M' AS TOTAL_HORAS_ATRASO_TEXTO,
			-- Horas extras totales
			SUM(MINUTOS_EXTRAS) AS TOTAL_MINUTOS_EXTRAS,
			CAST(SUM(MINUTOS_EXTRAS) / 60 AS VARCHAR(10))
				+ 'H ' +
			RIGHT('0' + CAST(SUM(MINUTOS_EXTRAS) % 60 AS VARCHAR(2)), 2)
				+ 'M' AS TOTAL_HORAS_EXTRAS_TEXTO,
			-- Extras diurnas
			SUM(MINUTOS_EXTRAS_DIURNAS) AS TOTAL_MINUTOS_EXTRAS_DIURNAS,

			CAST(SUM(MINUTOS_EXTRAS_DIURNAS) / 60 AS VARCHAR(10))
				+ 'H ' +
			RIGHT('0' + CAST(SUM(MINUTOS_EXTRAS_DIURNAS) % 60 AS VARCHAR(2)), 2)
				+ 'M' AS TOTAL_HORAS_EXTRAS_DIURNAS_TEXTO,
			-- Extras festivas
			SUM(MINUTOS_EXTRAS_FESTIVAS) AS TOTAL_MINUTOS_EXTRAS_FESTIVAS,
			CAST(SUM(MINUTOS_EXTRAS_FESTIVAS) / 60 AS VARCHAR(10))
				+ 'H ' +
			RIGHT('0' + CAST(SUM(MINUTOS_EXTRAS_FESTIVAS) % 60 AS VARCHAR(2)), 2)
				+ 'M' AS TOTAL_HORAS_EXTRAS_FESTIVAS_TEXTO,
			-- Inasistencias
            (SELECT CAST(SUM(FRACCION_AUSENCIA) AS DECIMAL(8,4)) FROM #RESULTADO_BASE) AS TOTAL_INASISTENCIAS,
            SUM(MINUTOS_ATRASO_COLACION) AS TOTAL_MINUTOS_ATRASO_COLACION,
            CAST(SUM(MINUTOS_ATRASO_COLACION) / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(SUM(MINUTOS_ATRASO_COLACION) % 60 AS VARCHAR(2)), 2) + 'M' AS TOTAL_HORAS_ATRASO_COLACION_TEXTO,
            SUM(MINUTOS_ATRASO_TOTAL) AS TOTAL_MINUTOS_ATRASO_CONSOLIDADO,
            CAST(SUM(MINUTOS_ATRASO_TOTAL) / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(SUM(MINUTOS_ATRASO_TOTAL) % 60 AS VARCHAR(2)), 2) + 'M' AS TOTAL_HORAS_ATRASO_CONSOLIDADO_TEXTO,
            COUNT(CASE WHEN MINUTOS_ATRASO_COLACION > 0 THEN 1 END) AS TOTAL_DIAS_ATRASO_COLACION,
            SUM(MINUTOS_SALIDA_ANTICIPADA) AS TOTAL_MINUTOS_SALIDA_ANTICIPADA,
            CAST(SUM(MINUTOS_SALIDA_ANTICIPADA) / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(SUM(MINUTOS_SALIDA_ANTICIPADA) % 60 AS VARCHAR(2)), 2) + 'M' AS TOTAL_HORAS_SALIDA_ANTICIPADA_TEXTO,
            COUNT(CASE WHEN MINUTOS_SALIDA_ANTICIPADA > 0 THEN 1 END) AS TOTAL_DIAS_SALIDA_ANTICIPADA,
            SUM(PERMISO_DIA_COMPLETO) AS TOTAL_DIAS_PERMISO_COMPLETO,
            (SELECT CAST(SUM(CASE WHEN MINUTOS_PERMISO = 0 THEN 0
                          WHEN MINUTOS_COMPENSATORIOS_AUTORIZADOS > 0
                          THEN MINUTOS_PERMISO * 1.0 / NULLIF(MINUTOS_TURNO,0)
                          WHEN PERMISO_MEDIO_DIA = 1 THEN 0.50 ELSE 1 END) AS DECIMAL(8,4))
             FROM #RESULTADO_BASE) AS TOTAL_DIAS_JUSTIFICADOS,
            SUM(MINUTOS_PERMISO) AS TOTAL_MINUTOS_PERMISO,
            CAST(SUM(MINUTOS_PERMISO) / 60.0 AS DECIMAL(10,2)) AS TOTAL_HORAS_PERMISO,
            CAST(SUM(MINUTOS_PERMISO) / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(SUM(MINUTOS_PERMISO) % 60 AS VARCHAR(2)), 2) + 'M' AS TOTAL_HORAS_PERMISO_TEXTO,
            COUNT(CASE WHEN ESTADO_PERMISO LIKE 'Revisar%' THEN 1 END) AS TOTAL_DIAS_PERMISO_REVISAR,
            SUM(PERMISO_MEDIO_DIA) AS TOTAL_DIAS_PERMISO_MEDIO,
            SUM(MINUTOS_INASISTENCIA) AS TOTAL_MINUTOS_INASISTENCIA,
            CAST(SUM(MINUTOS_INASISTENCIA) / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(SUM(MINUTOS_INASISTENCIA) % 60 AS VARCHAR(2)), 2) + 'M' AS TOTAL_HORAS_INASISTENCIA_TEXTO,
            SUM(PERMISO_COMPENSATORIO) AS TOTAL_DIAS_CON_COMPENSATORIO,
            SUM(CANT_PERMISOS_COMPENSATORIOS) AS TOTAL_PERMISOS_COMPENSATORIOS,
            SUM(MINUTOS_COMPENSATORIOS_AUTORIZADOS) AS TOTAL_MINUTOS_COMPENSATORIOS_AUTORIZADOS,
            SUM(MINUTOS_COMPENSATORIOS_UTILIZADOS) AS TOTAL_MINUTOS_COMPENSATORIOS_UTILIZADOS,
            SUM(MINUTOS_COMPENSATORIOS_NO_UTILIZADOS) AS TOTAL_MINUTOS_COMPENSATORIOS_NO_UTILIZADOS,
            SUM(MINUTOS_COMPENSATORIOS_PENDIENTES) AS TOTAL_MINUTOS_COMPENSATORIOS_PENDIENTES,
            CAST(SUM(MINUTOS_COMPENSATORIOS_UTILIZADOS) / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(SUM(MINUTOS_COMPENSATORIOS_UTILIZADOS) % 60 AS VARCHAR(2)),2) + 'M' AS TOTAL_HORAS_COMPENSATORIAS_UTILIZADAS_TEXTO,
            COUNT(CASE WHEN ESTADO_COMPENSATORIO LIKE 'Revisar%' THEN 1 END) AS TOTAL_DIAS_COMPENSATORIOS_REVISAR,
            SUM(CANT_PERMISOS_INTERMEDIOS) AS TOTAL_PERMISOS_INTERMEDIOS,
            SUM(MINUTOS_AUSENCIA_INTERMEDIA) AS TOTAL_MINUTOS_AUSENCIA_INTERMEDIA,
            SUM(MINUTOS_EXCESO_SALIDA_PERMISO) AS TOTAL_MINUTOS_EXCESO_SALIDA_PERMISO,
            SUM(MINUTOS_EXCESO_REGRESO_PERMISO) AS TOTAL_MINUTOS_EXCESO_REGRESO_PERMISO,
            SUM(MINUTOS_EXCESO_PERMISO) AS TOTAL_MINUTOS_EXCESO_PERMISO,
            CAST(SUM(MINUTOS_EXCESO_PERMISO) / 60 AS varchar(10)) + 'H ' +
            RIGHT('0' + CAST(SUM(MINUTOS_EXCESO_PERMISO) % 60 AS varchar(2)),2) + 'M' AS TOTAL_HORAS_EXCESO_PERMISO_TEXTO,
            COUNT(CASE WHEN MINUTOS_EXCESO_PERMISO > 0 THEN 1 END) AS TOTAL_DIAS_EXCESO_PERMISO,
            COUNT(CASE WHEN ESTADO_PERMISO_INTERMEDIO LIKE 'Revisar%' THEN 1 END) AS TOTAL_DIAS_INTERMEDIOS_REVISAR,
            COUNT(CASE WHEN ESTADO_SECUENCIA_MARCAS = 'Revisar secuencia' THEN 1 END) AS TOTAL_DIAS_SECUENCIA_REVISAR

		FROM #RESULTADO;

        -- 11. Tercer resultado: permisos consolidados y pausas, sin repetir importes.
        SELECT FECHA, CONCEPTO, IDS AS IDS_PERMISOS, CANTIDAD AS CANT_PERMISOS,
               INICIO AS INICIO_AUTORIZADO, FIN AS FIN_AUTORIZADO, SALIDA, REGRESO,
               DURACION AS MINUTOS_AUSENCIA, AUTORIZADOS AS MINUTOS_AUTORIZADOS,
               UTILIZADOS AS MINUTOS_UTILIZADOS, PENDIENTES AS MINUTOS_PENDIENTES,
               ANTES AS MINUTOS_EXCESO_SALIDA, DESPUES AS MINUTOS_EXCESO_REGRESO,
               ANTES + DESPUES + EXCESO_COLACION AS MINUTOS_EXCESO, ESTADO
        FROM #MOVIMIENTOS
        ORDER BY FECHA, COALESCE(CONVERT(time,SALIDA),INICIO), POS, IDS;

        DROP TABLE #MOVIMIENTOS, #VINCULOS, #PAUSAS, #COMPENSATORIOS, #BLOQUES, #SOLICITUDES, #ORDEN;
        DROP TABLE #RESULTADO;
        DROP TABLE #RESULTADO_BASE;
        DROP TABLE #HORARIOS;
        DROP TABLE #MARCAS;
        DROP TABLE #JORNADAS;
        DROP TABLE #CALENDARIO;

    END TRY
    BEGIN CATCH

        DROP TABLE IF EXISTS #MOVIMIENTOS, #VINCULOS, #PAUSAS, #COMPENSATORIOS, #BLOQUES, #SOLICITUDES, #ORDEN;
        IF OBJECT_ID('tempdb..#RESULTADO') IS NOT NULL DROP TABLE #RESULTADO;
        IF OBJECT_ID('tempdb..#RESULTADO_BASE') IS NOT NULL DROP TABLE #RESULTADO_BASE;
        IF OBJECT_ID('tempdb..#HORARIOS') IS NOT NULL DROP TABLE #HORARIOS;
        IF OBJECT_ID('tempdb..#MARCAS') IS NOT NULL DROP TABLE #MARCAS;
        IF OBJECT_ID('tempdb..#JORNADAS') IS NOT NULL DROP TABLE #JORNADAS;
        IF OBJECT_ID('tempdb..#CALENDARIO') IS NOT NULL DROP TABLE #CALENDARIO;

        DECLARE @MENSAJE NVARCHAR(4000) = ERROR_MESSAGE();

        RAISERROR(@MENSAJE, 16, 1);

    END CATCH
END;
