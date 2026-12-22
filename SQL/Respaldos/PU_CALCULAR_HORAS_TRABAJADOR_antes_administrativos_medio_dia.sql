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
        -- 8. Solo jornadas completas. No inferirlas sumando permisos parciales.
        -- DIAS distingue fracciones, pero no mide las horas del turno ni
        -- determina qué días son laborables (ej. licencias en días corridos).
        ------------------------------------------------------------
        ;WITH PERMISOS_COMPLETOS AS
        (
            SELECT P.IDPERMISO, P.FECHA_INI, COALESCE(P.FECHA_FIN, P.FECHA_INI) AS FECHA_FIN,
                   T.DESCRIPCION
            FROM dbo.M_PERMISOS P
            INNER JOIN dbo.TG_TIPO_PERMISO T ON T.IDTIPOPERMISO = P.IDTIPOPERMISO
            WHERE P.IDUSUARIO = @IDUSUARIO
              AND P.IDESTADO = 1
              AND T.TIPO_DURACION IN (1, 2)
              -- En permisos por días enteros rigen las fechas, aunque se hayan registrado horas.
              AND P.DIAS >= 1 AND P.DIAS = FLOOR(P.DIAS)
              AND P.FECHA_INI < DATEADD(DAY, 1, @FECHA_FIN)
              AND COALESCE(P.FECHA_FIN, P.FECHA_INI) >= @FECHA_INI
              AND COALESCE(P.FECHA_FIN, P.FECHA_INI) >= CONVERT(DATE, P.FECHA_INI)
        ),
        PERMISOS_DIA AS
        (
            -- Una fila por jornada evita multiplicar las marcas y los totales.
            SELECT J.FECHA, COUNT(*) AS CANT_PERMISOS,
                   STRING_AGG(CONVERT(NVARCHAR(MAX), P.DESCRIPCION), N', ')
                       WITHIN GROUP (ORDER BY P.IDPERMISO) AS TIPO_PERMISO
            FROM #JORNADAS J
            INNER JOIN PERMISOS_COMPLETOS P
                ON P.FECHA_INI < DATEADD(DAY, 1, J.FECHA)
               AND P.FECHA_FIN >= J.FECHA
            WHERE J.EXIGE_JORNADA = 1
            GROUP BY J.FECHA
        )
        SELECT
            J.FECHA,
            J.ES_FERIADO,
            J.TIENE_TURNO,
            J.EXIGE_JORNADA,
            ISNULL(P.CANT_PERMISOS, 0) AS CANT_PERMISOS,
            P.TIPO_PERMISO,
            -- Con marcas, conservar el cálculo habitual y dejar el abono pendiente.
            CASE WHEN P.FECHA IS NULL THEN 'Sin permiso completo'
                 WHEN M.FECHA IS NOT NULL THEN 'Revisar marcas'
                 WHEN H.MINUTOS_TURNO IS NULL THEN 'Revisar horario'
                 WHEN P.CANT_PERMISOS > 1 THEN 'Revisar coincidencia'
                 ELSE 'Justificado' END AS ESTADO_PERMISO,
            CASE WHEN P.FECHA IS NOT NULL AND M.FECHA IS NULL
                 THEN ISNULL(H.MINUTOS_TURNO, 0) ELSE 0 END AS MINUTOS_PERMISO,
            J.HORA_INI AS HORA_ENTRADA_TURNO,
            J.HORA_FIN AS HORA_SALIDA_TURNO,
            M.ENTRADA_REAL,
            M.SALIDA_REAL,
            M.SALIDA_COLACION, M.REGRESO_COLACION, M.MINUTOS_COLACION,
            CASE WHEN J.EXIGE_JORNADA = 1 AND M.MINUTOS_COLACION > @MINUTOS_MAX_COLACION
                 THEN M.MINUTOS_COLACION - @MINUTOS_MAX_COLACION
                 ELSE 0 END AS MINUTOS_ATRASO_COLACION,
            CASE WHEN M.SECUENCIA IS NULL THEN 'Sin marcas'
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


            CASE
                WHEN J.EXIGE_JORNADA = 1
                 AND J.HORA_INI IS NOT NULL
                 AND M.ENTRADA_REAL IS NOT NULL
                 -- Hasta 5 minutos después del inicio del turno no se
                 -- consideran atraso. Desde el minuto 6 se contabiliza
                 -- la diferencia completa respecto de la hora de inicio.
                 AND DATEDIFF
                 (
                     MINUTE,
                     CAST(J.HORA_INI AS TIME),
                     CAST(M.ENTRADA_REAL AS TIME)
                 ) > @MINUTOS_TOLERANCIA_ATRASO
                THEN DATEDIFF
                (
                    MINUTE,
                    CAST(J.HORA_INI AS TIME),
                    CAST(M.ENTRADA_REAL AS TIME)
                )
                ELSE 0
            END AS MINUTOS_ATRASO,

            -- Usar la última salida válida del día, independientemente de la secuencia de colación.
            -- El cálculo diario no vincula marcas de fechas distintas.
            CASE WHEN V.ESTADO_SALIDA = 'Evaluable'
                       AND CAST(M.SALIDA_REAL AS TIME) < CAST(J.HORA_FIN AS TIME)
                 THEN CONVERT(INT, DATEDIFF_BIG(NANOSECOND, CAST(M.SALIDA_REAL AS TIME),
                         CAST(J.HORA_FIN AS TIME)) / CAST(60000000000 AS BIGINT))
                 ELSE 0 END AS MINUTOS_SALIDA_ANTICIPADA,
            V.ESTADO_SALIDA,

            CASE
                WHEN M.ENTRADA_REAL IS NULL
                 AND M.SALIDA_REAL IS NULL
                 AND J.EXIGE_JORNADA = 1 AND P.FECHA IS NULL
                THEN 1
                ELSE 0
            END AS INASISTENCIA,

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
        FROM #JORNADAS J
        LEFT JOIN #MARCAS M ON M.FECHA = J.FECHA
        LEFT JOIN PERMISOS_DIA P ON P.FECHA = J.FECHA
        -- El horario del sistema admite turnos nocturnos y de 24 horas.
        CROSS APPLY (VALUES (
            DATEDIFF(MINUTE, CAST(J.HORA_INI AS TIME), CAST(J.HORA_FIN AS TIME))
            + CASE WHEN CAST(J.HORA_FIN AS TIME) <= CAST(J.HORA_INI AS TIME)
                   THEN 1440 ELSE 0 END
        )) H(MINUTOS_TURNO)
        CROSS APPLY (VALUES (
            CASE WHEN J.EXIGE_JORNADA = 0 OR (P.FECHA IS NOT NULL AND M.FECHA IS NULL) THEN 'No aplica'
                 WHEN J.HORA_INI IS NULL OR J.HORA_FIN IS NULL
                   OR CAST(J.HORA_INI AS TIME) >= CAST(J.HORA_FIN AS TIME) THEN 'Revisar'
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
            CASE WHEN B.CANT_PERMISOS > 0 THEN 1 ELSE 0 END AS PERMISO_DIA_COMPLETO,
            B.ESTADO_PERMISO, B.MINUTOS_PERMISO,
            CAST(B.MINUTOS_PERMISO / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(B.MINUTOS_PERMISO % 60 AS VARCHAR(2)), 2) + 'M' AS HORAS_PERMISO_TEXTO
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
            COUNT(CASE WHEN MINUTOS_PERMISO > 0 THEN 1 END) AS TOTAL_DIAS_JUSTIFICADOS,
            SUM(MINUTOS_PERMISO) AS TOTAL_MINUTOS_PERMISO,
            CAST(SUM(MINUTOS_PERMISO) / 60.0 AS DECIMAL(10,2)) AS TOTAL_HORAS_PERMISO,
            CAST(SUM(MINUTOS_PERMISO) / 60 AS VARCHAR(10)) + 'H ' +
            RIGHT('0' + CAST(SUM(MINUTOS_PERMISO) % 60 AS VARCHAR(2)), 2) + 'M' AS TOTAL_HORAS_PERMISO_TEXTO,
            COUNT(CASE WHEN ESTADO_PERMISO LIKE 'Revisar%' THEN 1 END) AS TOTAL_DIAS_PERMISO_REVISAR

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
