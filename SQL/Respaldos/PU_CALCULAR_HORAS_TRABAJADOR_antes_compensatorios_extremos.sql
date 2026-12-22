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
Se suman entrada, exceso de colación y salida anticipada. Solo la entrada tiene tolerancia.
Los permisos vigentes de jornada completa justifican el turno en un acumulador separado.
El administrativo de medio día ajusta el horario exigible y abona solo minutos sin trabajar.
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
        -- 7. La pausa solo se identifica con cuatro marcas estrictamente
        -- ordenadas (entrada, salida, entrada, salida) del mismo día.
        -- EXISTS evita duplicar una marca por equivalencias repetidas.
        ------------------------------------------------------------
        ;WITH DIAS AS
        (
            SELECT CAST(M.F_H_MARCA AS DATE) AS FECHA,
                   COUNT(*) AS MARCAS,
                   COUNT(CASE WHEN M.TIPO_MARCA = 0 THEN 1 END) AS ENTRADAS,
                   COUNT(CASE WHEN M.TIPO_MARCA = 1 THEN 1 END) AS SALIDAS,
                   MIN(CASE WHEN M.TIPO_MARCA = 0 THEN M.F_H_MARCA END) AS ENTRADA_REAL,
                   MAX(CASE WHEN M.TIPO_MARCA = 1 THEN M.F_H_MARCA END) AS SALIDA_REAL,
                   MIN(CASE WHEN M.TIPO_MARCA = 1 THEN M.F_H_MARCA END) AS PRIMERA_SALIDA,
                   MAX(CASE WHEN M.TIPO_MARCA = 0 THEN M.F_H_MARCA END) AS ULTIMA_ENTRADA
            FROM dbo.M_MARCACIONES M
            WHERE M.F_H_MARCA >= @FECHA_INI AND M.F_H_MARCA < DATEADD(DAY, 1, @FECHA_FIN)
              AND ISNULL(M.IDESTADO, 1) <> 3
              AND EXISTS (
                  SELECT 1 FROM dbo.M_USR_RELOJ UR
                  WHERE UR.IDUSUARIO = @IDUSUARIO AND ISNULL(UR.IDESTADO, 1) <> 3
                    AND UR.IDRELOJ = M.IDRELOJ
                    AND CONVERT(VARCHAR(50), UR.IDUSRELOJ) = M.CODIGO_EMP_RELOJ
              )
            GROUP BY CAST(M.F_H_MARCA AS DATE)
        ),
        SECUENCIAS AS
        (
            SELECT D.*,
                CASE
                    WHEN MARCAS = 2 AND ENTRADAS = 1 AND SALIDAS = 1
                         AND ENTRADA_REAL < SALIDA_REAL THEN 2
                    WHEN MARCAS = 4 AND ENTRADAS = 2 AND SALIDAS = 2
                         AND ENTRADA_REAL < PRIMERA_SALIDA
                         AND PRIMERA_SALIDA < ULTIMA_ENTRADA
                         AND ULTIMA_ENTRADA < SALIDA_REAL THEN 4
                    ELSE 0
                END AS SECUENCIA
            FROM DIAS D
        )
        SELECT FECHA, ENTRADA_REAL, SALIDA_REAL, SECUENCIA,
               CASE WHEN SECUENCIA = 4 THEN PRIMERA_SALIDA END AS SALIDA_COLACION,
               CASE WHEN SECUENCIA = 4 THEN ULTIMA_ENTRADA END AS REGRESO_COLACION,
               -- Minutos completos de duración, sin redondear por cambio de minuto.
               CASE WHEN SECUENCIA = 4 THEN
                   CONVERT(INT, DATEDIFF_BIG(NANOSECOND, PRIMERA_SALIDA, ULTIMA_ENTRADA) / CAST(60000000000 AS BIGINT))
               END AS MINUTOS_COLACION
        INTO #MARCAS
        FROM SECUENCIAS;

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
        SELECT
            J.FECHA, J.ES_FERIADO, J.TIENE_TURNO, J.EXIGE_JORNADA,
            J.CANT_PERMISOS, J.TIPO_PERMISO, J.PERMISO_DIA_COMPLETO, J.PERMISO_MEDIO_DIA,
            J.JORNADA_PERMISO, J.HORA_INICIO_PERMISO, J.HORA_FIN_PERMISO,
            J.HORA_ENTRADA_EXIGIBLE, J.HORA_SALIDA_EXIGIBLE,
            CASE WHEN J.CANT_PERMISOS = 0 THEN 'Sin permiso completo'
                 WHEN J.PERMISO_DIA_COMPLETO = 1 AND M.FECHA IS NOT NULL THEN 'Revisar marcas'
                 WHEN J.MINUTOS_TURNO IS NULL OR J.INVALIDOS > 0 THEN 'Revisar horario'
                 WHEN J.COINCIDENCIA = 1 THEN 'Revisar coincidencia'
                 WHEN J.PERMISO_MEDIO_DIA = 1 AND M.FECHA IS NOT NULL
                  AND (M.ENTRADA_REAL IS NULL OR M.SALIDA_REAL IS NULL
                       OR M.ENTRADA_REAL >= M.SALIDA_REAL) THEN 'Revisar marcas'
                 WHEN S.SUPERPUESTOS > 0 THEN 'Revisar superposición'
                 ELSE 'Justificado' END AS ESTADO_PERMISO,
            CASE WHEN J.PERMISO_DIA_COMPLETO = 1 AND M.FECHA IS NULL THEN ISNULL(J.MINUTOS_TURNO, 0)
                 WHEN J.PERMISO_MEDIO_DIA = 1
                 THEN DATEDIFF(MINUTE, J.HORA_INICIO_PERMISO, J.HORA_FIN_PERMISO) - S.SUPERPUESTOS
                 ELSE 0 END AS MINUTOS_PERMISO,














































            J.HORA_INI AS HORA_ENTRADA_TURNO,
            J.HORA_FIN AS HORA_SALIDA_TURNO,
            M.ENTRADA_REAL,
            M.SALIDA_REAL,
            M.SALIDA_COLACION, M.REGRESO_COLACION, M.MINUTOS_COLACION,
            CASE WHEN J.PERMISO_MEDIO_DIA = 0 AND J.EXIGE_JORNADA = 1
                       AND M.MINUTOS_COLACION > @MINUTOS_MAX_COLACION
                 THEN M.MINUTOS_COLACION - @MINUTOS_MAX_COLACION
                 ELSE 0 END AS MINUTOS_ATRASO_COLACION,
            CASE WHEN J.PERMISO_MEDIO_DIA = 1 THEN 'No aplica'
                 WHEN M.SECUENCIA IS NULL THEN 'Sin marcas'
                 WHEN M.SECUENCIA = 0 THEN 'Revisar'
                 WHEN J.EXIGE_JORNADA = 0 THEN 'No aplica'
                 WHEN M.SECUENCIA = 2 THEN 'Presunta'
                 WHEN M.MINUTOS_COLACION > @MINUTOS_MAX_COLACION THEN 'Atraso'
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
            END AS MINUTOS_TRABAJADOS,


            -- Conservar los cinco minutos de tolerancia sobre la entrada exigible.
            CASE WHEN J.EXIGE_JORNADA = 1
                   AND DATEDIFF(MINUTE, J.HORA_ENTRADA_EXIGIBLE, R.ENTRADA) > @MINUTOS_TOLERANCIA_ATRASO
                 THEN DATEDIFF(MINUTE, J.HORA_ENTRADA_EXIGIBLE,
                    CASE WHEN J.JORNADA_PERMISO = 'Tarde' AND R.ENTRADA > J.HORA_SALIDA_EXIGIBLE
                         THEN J.HORA_SALIDA_EXIGIBLE ELSE R.ENTRADA END)
                 ELSE 0 END AS MINUTOS_ATRASO,





















            -- Usar la última salida válida del día, independientemente de la secuencia de colación.
            -- El cálculo diario no vincula marcas de fechas distintas.
            CASE WHEN V.ESTADO_SALIDA = 'Evaluable'
                       AND R.SALIDA < J.HORA_SALIDA_EXIGIBLE
                 THEN CONVERT(INT, DATEDIFF_BIG(NANOSECOND,
                         CASE WHEN J.JORNADA_PERMISO = 'Mañana' AND R.SALIDA < J.HORA_ENTRADA_EXIGIBLE
                              THEN J.HORA_ENTRADA_EXIGIBLE ELSE R.SALIDA END,
                         J.HORA_SALIDA_EXIGIBLE) / CAST(60000000000 AS BIGINT))


                 ELSE 0 END AS MINUTOS_SALIDA_ANTICIPADA,
            V.ESTADO_SALIDA,

            CAST(CASE WHEN F.SIN_ASISTENCIA = 0 THEN 0
                      WHEN J.PERMISO_MEDIO_DIA = 1 THEN 0.50 ELSE 1 END AS DECIMAL(4,2)) AS INASISTENCIA,
            CASE WHEN F.SIN_ASISTENCIA = 0 THEN 0
                 WHEN J.PERMISO_MEDIO_DIA = 1 THEN DATEDIFF(MINUTE, J.HORA_ENTRADA_EXIGIBLE, J.HORA_SALIDA_EXIGIBLE)
                 ELSE ISNULL(J.MINUTOS_TURNO, 0) END AS MINUTOS_INASISTENCIA,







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
        FROM HORARIOS J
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
            CASE WHEN J.EXIGE_JORNADA = 1 AND M.ENTRADA_REAL IS NULL AND M.SALIDA_REAL IS NULL
                   AND J.PERMISO_DIA_COMPLETO = 0 THEN 1 ELSE 0 END
        )) F(SIN_ASISTENCIA)
        CROSS APPLY (VALUES (
            CASE WHEN J.EXIGE_JORNADA = 0 OR (J.PERMISO_DIA_COMPLETO = 1 AND M.FECHA IS NULL) THEN 'No aplica'
                 WHEN J.HORA_INI IS NULL OR J.HORA_FIN IS NULL
                   OR J.HORA_ENTRADA_EXIGIBLE >= J.HORA_SALIDA_EXIGIBLE THEN 'Revisar'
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

			B.INASISTENCIA,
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
            RIGHT('0' + CAST(B.MINUTOS_INASISTENCIA % 60 AS VARCHAR(2)), 2) + 'M' AS HORAS_INASISTENCIA_TEXTO
        INTO #RESULTADO
        FROM #RESULTADO_BASE B
        CROSS APPLY (VALUES (
            B.MINUTOS_ATRASO + B.MINUTOS_ATRASO_COLACION + B.MINUTOS_SALIDA_ANTICIPADA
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
			SUM(INASISTENCIA) AS TOTAL_INASISTENCIAS,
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
            SUM(CASE WHEN MINUTOS_PERMISO = 0 THEN 0
                     WHEN PERMISO_MEDIO_DIA = 1 THEN 0.50 ELSE 1 END) AS TOTAL_DIAS_JUSTIFICADOS,
            SUM(MINUTOS_PERMISO) AS TOTAL_MINUTOS_PERMISO,
            CAST(SUM(MINUTOS_PERMISO) / 60.0 AS DECIMAL(10,2)) AS TOTAL_HORAS_PERMISO,
            CAST(SUM(MINUTOS_PERMISO) / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(SUM(MINUTOS_PERMISO) % 60 AS VARCHAR(2)), 2) + 'M' AS TOTAL_HORAS_PERMISO_TEXTO,
            COUNT(CASE WHEN ESTADO_PERMISO LIKE 'Revisar%' THEN 1 END) AS TOTAL_DIAS_PERMISO_REVISAR,
            SUM(PERMISO_MEDIO_DIA) AS TOTAL_DIAS_PERMISO_MEDIO,
            SUM(MINUTOS_INASISTENCIA) AS TOTAL_MINUTOS_INASISTENCIA,
            CAST(SUM(MINUTOS_INASISTENCIA) / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(SUM(MINUTOS_INASISTENCIA) % 60 AS VARCHAR(2)), 2) + 'M' AS TOTAL_HORAS_INASISTENCIA_TEXTO

		FROM #RESULTADO;

        DROP TABLE #RESULTADO;
        DROP TABLE #RESULTADO_BASE;
        DROP TABLE #MARCAS;
        DROP TABLE #JORNADAS;
        DROP TABLE #CALENDARIO;

    END TRY
    BEGIN CATCH

        IF OBJECT_ID('tempdb..#RESULTADO') IS NOT NULL DROP TABLE #RESULTADO;
        IF OBJECT_ID('tempdb..#RESULTADO_BASE') IS NOT NULL DROP TABLE #RESULTADO_BASE;
        IF OBJECT_ID('tempdb..#MARCAS') IS NOT NULL DROP TABLE #MARCAS;
        IF OBJECT_ID('tempdb..#JORNADAS') IS NOT NULL DROP TABLE #JORNADAS;
        IF OBJECT_ID('tempdb..#CALENDARIO') IS NOT NULL DROP TABLE #CALENDARIO;

        DECLARE @MENSAJE NVARCHAR(4000) = ERROR_MESSAGE();

        RAISERROR(@MENSAJE, 16, 1);

    END CATCH
END;
