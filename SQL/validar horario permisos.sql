
CREATE OR ALTER PROCEDURE dbo.PU_VALIDAR_HORARIO_PERMISO
    @IDUSUARIO INT,
    @FECHA_INI DATE,
    @FECHA_FIN DATE,
    @HINICIO TIME(0) = NULL,
    @HTERMINO TIME(0) = NULL
AS

/*******************************************************************************
NOMBRE: PU_VALIDAR_HORARIO_PERMISO
CREADOR: [John Vaccarella V.]
FECHA CREACIÓN: 08/12/2026
DESCRIPCIÓN:
    Valida un permiso según el turno vigente del trabajador.
    Considera turnos fijos y mensuales, valida fechas y horarios
    y calcula los minutos y días equivalentes del permiso.

PARÁMETROS:
    @IDUSUARIO: Trabajador al que corresponde el permiso.
    @FECHA_INI: Fecha inicial del permiso.
    @FECHA_FIN: Fecha final del permiso.
    @HINICIO: Hora de inicio solicitada (NULL = jornada completa).
    @HTERMINO: Hora de término solicitada (NULL = jornada completa).

RESULTADOS:
    Primer conjunto: resultado general de validación.
    Segundo conjunto: detalle de validación por fecha.

PRUEBAS:
    EXEC dbo.PU_VALIDAR_HORARIO_PERMISO
        @IDUSUARIO = 1225,
        @FECHA_INI = '2026-12-08',
        @FECHA_FIN = '2026-12-08',
        @HINICIO = '09:00',
        @HTERMINO = '12:00';
*******************************************************************************/
BEGIN
    SET NOCOUNT ON;
    SET DATEFIRST 1;

    DECLARE @IDTURNOS INT,
            @TIPO_TURNO INT,
            @CANTIDAD INT,
            @FECHA DATE,
            @IDHORA INT,
            @HORA_INI TIME(0),
            @HORA_FIN TIME(0),
            @MIN_INI INT,
            @MIN_FIN INT,
            @MIN_SOL_INI INT,
            @MIN_SOL_FIN INT,
            @MIN_JORNADA INT,
            @MIN_PERMISO INT,
            @TOTAL_MINUTOS INT = 0,
            @TOTAL_DIAS DECIMAL(12,3) = 0,
            @VALIDO BIT = 1,
            @MENSAJE VARCHAR(500) = 'Permiso validado correctamente.';

    DECLARE @DETALLE TABLE
    (
        FECHA DATE,
        DIA_SEMANA INT,
        IDHORA INT NULL,
        HORA_TURNO_INI TIME(0) NULL,
        HORA_TURNO_FIN TIME(0) NULL,
        MINUTOS_JORNADA INT NULL,
        MINUTOS_PERMISO INT NULL,
        DIAS_PERMISO DECIMAL(12,3) NULL,
        VALIDO BIT,
        MENSAJE VARCHAR(300)
    );

    /* VALIDACIONES INICIALES */
    IF @IDUSUARIO IS NULL OR @FECHA_INI IS NULL OR @FECHA_FIN IS NULL
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'Debe indicar trabajador y fechas del permiso.';
    END
    ELSE IF @FECHA_FIN < @FECHA_INI
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'La fecha de término no puede ser anterior a la fecha de inicio.';
    END
    ELSE IF (@HINICIO IS NULL AND @HTERMINO IS NOT NULL)
         OR (@HINICIO IS NOT NULL AND @HTERMINO IS NULL)
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'Debe indicar ambas horas o dejar ambas vacías.';
    END;

    /* OBTENER TURNO VIGENTE DEL TRABAJADOR */
    IF @VALIDO = 1
    BEGIN
        SELECT @CANTIDAD = COUNT(*)
        FROM dbo.M_TURNO_USUARIOS TU
        INNER JOIN dbo.M_TURNOS T ON T.IDTURNOS = TU.IDTURNOS
        WHERE TU.IDUSUARIO = @IDUSUARIO
          AND TU.IDESTADO = 1
          AND T.IDESTADO = 1;

        IF @CANTIDAD = 0
        BEGIN
            SET @VALIDO = 0;
            SET @MENSAJE = 'El trabajador no tiene un turno vigente asignado.';
        END
        ELSE IF @CANTIDAD > 1
        BEGIN
            SET @VALIDO = 0;
            SET @MENSAJE = 'El trabajador tiene más de un turno vigente asignado.';
        END
        ELSE
        BEGIN
            SELECT @IDTURNOS = T.IDTURNOS,
                   @TIPO_TURNO = T.TIPO_TURNO
            FROM dbo.M_TURNO_USUARIOS TU
            INNER JOIN dbo.M_TURNOS T ON T.IDTURNOS = TU.IDTURNOS
            WHERE TU.IDUSUARIO = @IDUSUARIO
              AND TU.IDESTADO = 1
              AND T.IDESTADO = 1;
        END
    END;

    /* VALIDAR CADA FECHA DEL PERMISO */
    IF @VALIDO = 1
    BEGIN
        SET @FECHA = @FECHA_INI;

        WHILE @FECHA <= @FECHA_FIN AND @VALIDO = 1
        BEGIN
            SET @IDHORA = NULL;
            SET @HORA_INI = NULL;
            SET @HORA_FIN = NULL;

            /* TURNO FIJO */
            IF @TIPO_TURNO = 0
            BEGIN
                SELECT @CANTIDAD = COUNT(*)
                FROM dbo.M_TURNO_DIA
                WHERE IDTURNOS = @IDTURNOS
                  AND IDDIA = DATEPART(WEEKDAY, @FECHA)
                  AND FECHA IS NULL
                  AND IDESTADO = 1;

                SELECT TOP 1 @IDHORA = IDHORA
                FROM dbo.M_TURNO_DIA
                WHERE IDTURNOS = @IDTURNOS
                  AND IDDIA = DATEPART(WEEKDAY, @FECHA)
                  AND FECHA IS NULL
                  AND IDESTADO = 1;
            END
            /* TURNO MENSUAL */
            ELSE IF @TIPO_TURNO = 1
            BEGIN
                SELECT @CANTIDAD = COUNT(*)
                FROM dbo.M_TURNO_DIA
                WHERE IDTURNOS = @IDTURNOS
                  AND CONVERT(DATE, FECHA) = @FECHA
                  AND IDESTADO = 1;

                SELECT TOP 1 @IDHORA = IDHORA
                FROM dbo.M_TURNO_DIA
                WHERE IDTURNOS = @IDTURNOS
                  AND CONVERT(DATE, FECHA) = @FECHA
                  AND IDESTADO = 1;
            END
            ELSE
            BEGIN
                SET @CANTIDAD = 0;
            END;

            IF @CANTIDAD = 0
            BEGIN
                INSERT INTO @DETALLE
                VALUES (@FECHA, DATEPART(WEEKDAY, @FECHA), NULL, NULL, NULL, NULL, NULL, NULL, 0,
                        'El trabajador no tiene jornada asignada para esta fecha.');

                SET @VALIDO = 0;
                SET @MENSAJE = 'El permiso incluye una fecha sin jornada asignada.';
            END
            ELSE IF @CANTIDAD > 1
            BEGIN
                INSERT INTO @DETALLE
                VALUES (@FECHA, DATEPART(WEEKDAY, @FECHA), NULL, NULL, NULL, NULL, NULL, NULL, 0,
                        'Existen varios horarios vigentes para esta fecha.');

                SET @VALIDO = 0;
                SET @MENSAJE = 'Se encontraron varios horarios para un mismo día.';
            END
            ELSE
            BEGIN
                SELECT @HORA_INI = CONVERT(TIME(0), HORA_INI),
                       @HORA_FIN = CONVERT(TIME(0), HORA_FIN)
                FROM dbo.TG_HORAS
                WHERE IDHORA = @IDHORA
                  AND IDESTADO = 1;

                IF @HORA_INI IS NULL OR @HORA_FIN IS NULL
                BEGIN
                    INSERT INTO @DETALLE
                    VALUES (@FECHA, DATEPART(WEEKDAY, @FECHA), @IDHORA, @HORA_INI, @HORA_FIN, NULL, NULL, NULL, 0,
                            'El horario asignado no tiene horas válidas.');

                    SET @VALIDO = 0;
                    SET @MENSAJE = 'El horario asignado al trabajador no está correctamente configurado.';
                END
                ELSE
                BEGIN
                    /* CONVERTIR HORARIOS A MINUTOS */
                    SET @MIN_INI = DATEDIFF(MINUTE, '00:00', @HORA_INI);
                    SET @MIN_FIN = DATEDIFF(MINUTE, '00:00', @HORA_FIN);

                    /* JORNADA QUE CRUZA MEDIANOCHE */
                    IF @MIN_FIN <= @MIN_INI
                        SET @MIN_FIN = @MIN_FIN + 1440;

                    SET @MIN_JORNADA = @MIN_FIN - @MIN_INI;

                    /* HORARIO SOLICITADO PARA CADA FECHA */
                    SET @MIN_SOL_INI = CASE
                        WHEN @FECHA = @FECHA_INI AND @HINICIO IS NOT NULL
                        THEN DATEDIFF(MINUTE, '00:00', @HINICIO)
                        ELSE @MIN_INI
                    END;

                    SET @MIN_SOL_FIN = CASE
                        WHEN @FECHA = @FECHA_FIN AND @HTERMINO IS NOT NULL
                        THEN DATEDIFF(MINUTE, '00:00', @HTERMINO)
                        ELSE @MIN_FIN
                    END;

                    IF @MIN_SOL_FIN <= @MIN_SOL_INI
                        SET @MIN_SOL_FIN = @MIN_SOL_FIN + 1440;

                    SET @MIN_PERMISO = @MIN_SOL_FIN - @MIN_SOL_INI;

                    IF @MIN_SOL_INI < @MIN_INI OR @MIN_SOL_FIN > @MIN_FIN
                       OR @MIN_PERMISO <= 0
                    BEGIN
                        INSERT INTO @DETALLE
                        VALUES (@FECHA, DATEPART(WEEKDAY, @FECHA), @IDHORA, @HORA_INI, @HORA_FIN,
                                @MIN_JORNADA, NULL, NULL, 0,
                                'El horario solicitado está fuera de la jornada del trabajador.');

                        SET @VALIDO = 0;
                        SET @MENSAJE = 'El permiso contiene horas fuera de la jornada asignada.';
                    END
                    ELSE
                    BEGIN
                        SET @TOTAL_MINUTOS = @TOTAL_MINUTOS + @MIN_PERMISO;
                        SET @TOTAL_DIAS = @TOTAL_DIAS +
                            CONVERT(DECIMAL(12,3), @MIN_PERMISO) / NULLIF(@MIN_JORNADA, 0);

                        INSERT INTO @DETALLE
                        VALUES (@FECHA, DATEPART(WEEKDAY, @FECHA), @IDHORA, @HORA_INI, @HORA_FIN,
                                @MIN_JORNADA, @MIN_PERMISO,
                                CONVERT(DECIMAL(12,3), @MIN_PERMISO) / NULLIF(@MIN_JORNADA, 0),
                                1, 'Horario válido.');
                    END
                END
            END;

            SET @FECHA = DATEADD(DAY, 1, @FECHA);
        END
    END;

    /* RESULTADO GENERAL */
    SELECT @VALIDO AS VALIDO,
           CASE WHEN @VALIDO = 1 THEN @TOTAL_MINUTOS ELSE 0 END AS MINUTOS_PERMISO,
           CASE WHEN @VALIDO = 1 THEN @TOTAL_DIAS ELSE 0 END AS DIAS_PERMISO,
           @MENSAJE AS MENSAJE;

    /* DETALLE POR FECHA */
    SELECT FECHA, DIA_SEMANA, IDHORA, HORA_TURNO_INI, HORA_TURNO_FIN,
           MINUTOS_JORNADA, MINUTOS_PERMISO, DIAS_PERMISO, VALIDO, MENSAJE
    FROM @DETALLE
    ORDER BY FECHA;
END;
GO
