USE [rrhhloes_]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE dbo.PU_VALIDAR_PERMISO_EXCEL
    @IDUSUARIO INT,
    @IDTIPOPERMISO INT,
    @FECHA_INI DATE,
    @FECHA_FIN DATE,
    @ES_PARCIAL BIT = 0,
    @JORNADA CHAR(1) = NULL
AS
/*******************************************************************************************************
NOMBRE: PU_VALIDAR_PERMISO_EXCEL
CREADOR: [John Vaccarella V.]
FECHA CREACIÓN: 14/12/2026
DESCRIPCIÓN:
Valida permisos provenientes de carga masiva Excel.
Calcula días según tipo de permiso y turno asignado.
Detecta cruces con permisos vigentes.
No inserta ni modifica registros.

PARÁMETROS:
@IDUSUARIO       INT       Trabajador.
@IDTIPOPERMISO   INT       Tipo de permiso.
@FECHA_INI       DATE      Fecha inicial.
@FECHA_FIN       DATE      Fecha final.
@ES_PARCIAL      BIT       1 = media jornada; 0 = jornada completa.
@JORNADA         CHAR(1)   M = mañana; T = tarde.

PRUEBAS:
EXEC dbo.PU_VALIDAR_PERMISO_EXCEL
    @IDUSUARIO = 1225,
    @IDTIPOPERMISO = 1,
    @FECHA_INI = '2026-12-10',
    @FECHA_FIN = '2026-12-15',
    @ES_PARCIAL = 0,
    @JORNADA = NULL;

HISTORIAL DE MODIFICACIONES:
*******************************************************************************************************/
BEGIN
    SET NOCOUNT ON;

    DECLARE
        @TIPO_DURACION INT,
        @IDTURNOS INT,
        @TIPO_TURNO INT,
        @FERIADOS INT,
        @CANT_TURNOS INT,
        @VALIDO BIT = 1,
        @MENSAJE VARCHAR(500),
        @TOTAL_DIAS DECIMAL(18,1) = 0,
        @TOTAL_MINUTOS INT = 0;

    DECLARE @DETALLE TABLE
    (
        FECHA DATE,
        HORA_TURNO_INI TIME(0),
        HORA_TURNO_FIN TIME(0),
        HORA_PERMISO_INI TIME(0),
        HORA_PERMISO_FIN TIME(0),
        MINUTOS_PERMISO INT,
        DIAS_PERMISO DECIMAL(18,1),
        VALIDO BIT,
        MENSAJE VARCHAR(500)
    );

    /* VALIDAR PARÁMETROS */

    IF @IDUSUARIO IS NULL
       OR @IDTIPOPERMISO IS NULL
       OR @FECHA_INI IS NULL
       OR @FECHA_FIN IS NULL
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'Debe indicar trabajador, tipo de permiso y fechas.';
        GOTO FINALIZAR;
    END;

    IF @FECHA_FIN < @FECHA_INI
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'La fecha final no puede ser anterior a la fecha inicial.';
        GOTO FINALIZAR;
    END;

    IF DATEDIFF(DAY, @FECHA_INI, @FECHA_FIN) > 3660
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'El período solicitado supera el máximo permitido.';
        GOTO FINALIZAR;
    END;

    /* VALIDAR TIPO DE PERMISO */

    SELECT @TIPO_DURACION = TIPO_DURACION
    FROM dbo.TG_TIPO_PERMISO
    WHERE IDTIPOPERMISO = @IDTIPOPERMISO
      AND IDESTADO = 1;

    IF @TIPO_DURACION IS NULL
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'El tipo de permiso no existe o no está vigente.';
        GOTO FINALIZAR;
    END;

    /* LICENCIA MÉDICA: SOLO DÍAS CALENDARIO COMPLETOS */

    IF @IDTIPOPERMISO = 2
    BEGIN
        IF @ES_PARCIAL = 1
        BEGIN
            SET @VALIDO = 0;
            SET @MENSAJE = 'Las licencias médicas deben registrarse por días completos.';
            GOTO FINALIZAR;
        END;

        /* CUALQUIER PERMISO ACTIVO QUE SE CRUCE ES CONFLICTO */

        IF EXISTS
        (
            SELECT 1
            FROM dbo.M_PERMISOS P
            WHERE P.IDUSUARIO = @IDUSUARIO
              AND P.IDESTADO = 1
              AND P.FECHA_INI <= @FECHA_FIN
              AND ISNULL(P.FECHA_FIN,P.FECHA_INI) >= @FECHA_INI
        )
        BEGIN
            SET @VALIDO = 0;
            SET @MENSAJE = 'La licencia médica se cruza con otro permiso vigente.';
            GOTO FINALIZAR;
        END;

        ;WITH FECHAS AS
        (
            SELECT @FECHA_INI AS FECHA

            UNION ALL

            SELECT DATEADD(DAY,1,FECHA)
            FROM FECHAS
            WHERE FECHA < @FECHA_FIN
        )
        INSERT INTO @DETALLE
        (
            FECHA,
            MINUTOS_PERMISO,
            DIAS_PERMISO,
            VALIDO,
            MENSAJE
        )
        SELECT
            FECHA,
            0,
            1,
            1,
            'Día de licencia médica válido.'
        FROM FECHAS
        OPTION (MAXRECURSION 0);

        SELECT
            @TOTAL_DIAS = COUNT(*)
        FROM @DETALLE;

        SET @TOTAL_MINUTOS = 0;
        SET @VALIDO = 1;
        SET @MENSAJE = 'Licencia médica validada correctamente.';

        GOTO FINALIZAR;
    END;

    /* VALIDACIONES PARA FERIADO Y ADMINISTRATIVO */

    IF @TIPO_DURACION = 1 AND @ES_PARCIAL = 1
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'Este tipo de permiso solamente permite días completos.';
        GOTO FINALIZAR;
    END;

    IF @TIPO_DURACION = 2 AND @ES_PARCIAL = 0
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'Este tipo de permiso solamente permite permisos parciales.';
        GOTO FINALIZAR;
    END;

    IF @ES_PARCIAL = 1
    BEGIN
        IF @FECHA_INI <> @FECHA_FIN
        BEGIN
            SET @VALIDO = 0;
            SET @MENSAJE = 'El permiso parcial debe corresponder a una sola fecha.';
            GOTO FINALIZAR;
        END;

        IF @JORNADA NOT IN ('M','T')
        BEGIN
            SET @VALIDO = 0;
            SET @MENSAJE = 'Debe seleccionar jornada mañana o tarde.';
            GOTO FINALIZAR;
        END;
    END;

    /* LICENCIA MÉDICA PREVALECE SOBRE OTROS PERMISOS */

    IF EXISTS
    (
        SELECT 1
        FROM dbo.M_PERMISOS P
        INNER JOIN dbo.TG_TIPO_PERMISO T
            ON T.IDTIPOPERMISO = P.IDTIPOPERMISO
        WHERE P.IDUSUARIO = @IDUSUARIO
          AND P.IDESTADO = 1
          AND P.IDTIPOPERMISO = 2
          AND P.FECHA_INI <= @FECHA_FIN
          AND ISNULL(P.FECHA_FIN,P.FECHA_INI) >= @FECHA_INI
    )
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'Existe una licencia médica vigente que se cruza con el período solicitado.';
        GOTO FINALIZAR;
    END;

    /* OBTENER TURNO VIGENTE */

    SELECT
        @CANT_TURNOS = COUNT(*),
        @IDTURNOS = MIN(IDTURNOS)
    FROM dbo.M_TURNO_USUARIOS
    WHERE IDUSUARIO = @IDUSUARIO
      AND IDESTADO <> 3;

    IF ISNULL(@CANT_TURNOS,0) = 0
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'El trabajador no tiene un turno asignado.';
        GOTO FINALIZAR;
    END;

    IF @CANT_TURNOS > 1
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'El trabajador tiene más de un turno vigente asignado.';
        GOTO FINALIZAR;
    END;

    SELECT
        @TIPO_TURNO = TIPO_TURNO,
        @FERIADOS = ISNULL(FERIADOS,0)
    FROM dbo.M_TURNOS
    WHERE IDTURNOS = @IDTURNOS
      AND IDESTADO = 1;

    IF @TIPO_TURNO IS NULL OR @TIPO_TURNO NOT IN (0,1)
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'El turno asignado no existe o no es válido.';
        GOTO FINALIZAR;
    END;

    /* GENERAR FECHAS Y OBTENER HORARIOS DEL TURNO */

    ;WITH FECHAS AS
    (
        SELECT @FECHA_INI AS FECHA

        UNION ALL

        SELECT DATEADD(DAY,1,FECHA)
        FROM FECHAS
        WHERE FECHA < @FECHA_FIN
    ),
    TURNOS_DIA AS
    (
        SELECT
            F.FECHA,
            COUNT(TD.IDTURNODIA) AS CANT_REGISTROS,
            MIN(TD.IDHORA) AS IDHORA
        FROM FECHAS F
        LEFT JOIN dbo.M_TURNO_DIA TD
            ON TD.IDTURNOS = @IDTURNOS
           AND TD.IDESTADO = 1
           AND
           (
               (
                   @TIPO_TURNO = 1
                   AND CONVERT(DATE,TD.FECHA) = F.FECHA
               )
               OR
               (
                   @TIPO_TURNO = 0
                   AND TD.FECHA IS NULL
                   AND TD.IDDIA =
                       ((DATEDIFF(DAY,CONVERT(DATE,'19000101',112),F.FECHA) % 7) + 1)
               )
           )
        GROUP BY F.FECHA
    ),
    JORNADAS AS
    (
        SELECT
            T.FECHA,
            T.CANT_REGISTROS,
            H.IDHORA,
            CONVERT(TIME(0),H.HORA_INI) AS HORA_INI,
            CONVERT(TIME(0),H.HORA_FIN) AS HORA_FIN,
            DATEDIFF(MINUTE,H.HORA_INI,H.HORA_FIN) AS MINUTOS_TURNO
        FROM TURNOS_DIA T
        LEFT JOIN dbo.TG_HORAS H
            ON H.IDHORA = T.IDHORA
    )
    INSERT INTO @DETALLE
    (
        FECHA,
        HORA_TURNO_INI,
        HORA_TURNO_FIN,
        HORA_PERMISO_INI,
        HORA_PERMISO_FIN,
        MINUTOS_PERMISO,
        DIAS_PERMISO,
        VALIDO,
        MENSAJE
    )
    SELECT
        J.FECHA,
        J.HORA_INI,
        J.HORA_FIN,

        CASE
            WHEN @ES_PARCIAL = 0 THEN J.HORA_INI
            WHEN @JORNADA = 'M' THEN J.HORA_INI
            ELSE CONVERT(TIME(0),
                 DATEADD(MINUTE,J.MINUTOS_TURNO / 2,
                 CAST(J.HORA_INI AS DATETIME)))
        END,

        CASE
            WHEN @ES_PARCIAL = 0 THEN J.HORA_FIN
            WHEN @JORNADA = 'M' THEN CONVERT(TIME(0),
                 DATEADD(MINUTE,J.MINUTOS_TURNO / 2,
                 CAST(J.HORA_INI AS DATETIME)))
            ELSE J.HORA_FIN
        END,

        CASE
            WHEN @ES_PARCIAL = 0 THEN J.MINUTOS_TURNO
            WHEN @JORNADA = 'M' THEN J.MINUTOS_TURNO / 2
            WHEN @JORNADA = 'T' THEN J.MINUTOS_TURNO - (J.MINUTOS_TURNO / 2)
        END,

        CASE WHEN @ES_PARCIAL = 1 THEN 0.5 ELSE 1.0 END,

        CASE
            WHEN J.CANT_REGISTROS > 1 THEN 0
            WHEN J.IDHORA IS NULL THEN 0
            WHEN J.HORA_INI IS NULL OR J.HORA_FIN IS NULL THEN 0
            WHEN J.MINUTOS_TURNO <= 0 THEN 0
            ELSE 1
        END,

        CASE
            WHEN J.CANT_REGISTROS > 1 THEN 'Existe más de una jornada asignada para esta fecha.'
            WHEN J.IDHORA IS NULL THEN 'No se encontró un horario válido para esta fecha.'
            WHEN J.HORA_INI IS NULL OR J.HORA_FIN IS NULL THEN 'El horario no tiene hora de inicio o término.'
            WHEN J.MINUTOS_TURNO <= 0 THEN 'La hora de término debe ser posterior a la hora de inicio.'
            ELSE 'Horario válido.'
        END

    FROM JORNADAS J
    WHERE
        (
            @FERIADOS = 1
            OR NOT EXISTS
            (
                SELECT 1
                FROM dbo.M_FERIADOS F
                WHERE F.FERIADO >= J.FECHA
                  AND F.FERIADO < DATEADD(DAY,1,J.FECHA)
            )
        )
        AND J.CANT_REGISTROS > 0

    OPTION (MAXRECURSION 0);

    /* VALIDAR EXISTENCIA DE DÍAS LABORALES */

    IF NOT EXISTS (SELECT 1 FROM @DETALLE)
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'No existen días laborales asignados al trabajador dentro del período solicitado.';
        GOTO FINALIZAR;
    END;

    /* VALIDAR CRUCES CON OTROS PERMISOS ACTIVOS */

    UPDATE D
    SET
        D.VALIDO = 0,
        D.MENSAJE = 'Existe otro permiso vigente que se cruza con el horario solicitado.'
    FROM @DETALLE D
    WHERE EXISTS
    (
        SELECT 1
        FROM dbo.M_PERMISOS P
        WHERE P.IDUSUARIO = @IDUSUARIO
          AND P.IDESTADO = 1
          AND P.IDTIPOPERMISO <> 2
          AND P.FECHA_INI < DATEADD(DAY,1,D.FECHA)
          AND ISNULL(P.FECHA_FIN,P.FECHA_INI) >= D.FECHA
          AND
          (
              P.HINICIO IS NULL
              OR P.HTERMINO IS NULL
              OR
              (
                  CONVERT(TIME(0),P.HINICIO) < D.HORA_PERMISO_FIN
                  AND CONVERT(TIME(0),P.HTERMINO) > D.HORA_PERMISO_INI
              )
          )
    );

    /* CALCULAR RESUMEN */

    SELECT
        @TOTAL_DIAS = ISNULL(SUM(DIAS_PERMISO),0),
        @TOTAL_MINUTOS = ISNULL(SUM(MINUTOS_PERMISO),0)
    FROM @DETALLE
    WHERE VALIDO = 1;

    IF EXISTS (SELECT 1 FROM @DETALLE WHERE VALIDO = 0)
    BEGIN
        SET @VALIDO = 0;
        SET @MENSAJE = 'La solicitud presenta fechas u horarios que requieren corrección.';
        SET @TOTAL_DIAS = 0;
        SET @TOTAL_MINUTOS = 0;
    END
    ELSE
    BEGIN
        SET @VALIDO = 1;
        SET @MENSAJE = 'La validación del permiso se realizó correctamente.';
    END;

FINALIZAR:

    /* RESULTADO RESUMEN */

    SELECT
        @VALIDO AS VALIDO,
        @MENSAJE AS MENSAJE,
        @TOTAL_DIAS AS DIAS_PERMISO,
        @TOTAL_MINUTOS AS MINUTOS_PERMISO;

    /* RESULTADO DETALLE */

    SELECT
        FECHA,
        HORA_TURNO_INI,
        HORA_TURNO_FIN,
        HORA_PERMISO_INI,
        HORA_PERMISO_FIN,
        MINUTOS_PERMISO,
        DIAS_PERMISO,
        VALIDO,
        MENSAJE
    FROM @DETALLE
    ORDER BY FECHA;

END;
GO