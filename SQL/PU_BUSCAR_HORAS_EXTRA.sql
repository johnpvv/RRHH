
create or ALTER PROCEDURE dbo.PU_BUSCAR_HORAS_EXTRA
(
    @IDUSUARIO_SESION INT,
    @CODUNIOP INT = NULL,
    @MES INT = 0,
    @ANIO INT
)
AS
/*******************************************************************************
NOMBRE: PU_BUSCAR_HORAS_EXTRA
CREADOR: [John Vaccarella V.]
FECHA CREACIÓN: 28/12/2026
DESCRIPCIÓN: Obtiene el listado de trabajadores, centro y horas extras
             autorizadas para un período y centro determinado.

PARÁMETROS:
	@IDUSUARIO_SESION : Id usuario que esta buscando
    @CODUNIOP : Centro o unidad operativa. NULL = todos los centros.
    @MES      : Mes de consulta.
    @ANIO     : Año de consulta.

PRUEBAS:
    EXEC dbo.PU_BUSCAR_HORAS_EXTRA
		@IDUSUARIO_SESION = 1225,
        @CODUNIOP = 2,
        @MES = 12,
        @ANIO = 2026;
*******************************************************************************/

BEGIN
    SET NOCOUNT ON;

    /***********************************************************************
      VALIDAR USUARIO CONECTADO
    ***********************************************************************/
    IF ISNULL(@IDUSUARIO_SESION, 0) = 0
    BEGIN
        RAISERROR('Debe indicar el usuario conectado.', 16, 1);
        RETURN;
    END;

    /***********************************************************************
      CENTROS AUTORIZADOS DEL ADMINISTRADOR
    ***********************************************************************/
    ;WITH CENTROS_USUARIO AS
    (
        SELECT CODUNIOP
        FROM dbo.M_USUARIOS
        WHERE IDUSUARIO = @IDUSUARIO_SESION  AND CODUNIOP IS NOT NULL

        UNION

        SELECT CODUNIOP
        FROM dbo.M_USER_UNIDAD
        WHERE IDUSUARIO = @IDUSUARIO_SESION  AND IDESTADO = 1
    ),
    CENTROS_TRABAJADOR AS
    (
        SELECT
            U.IDUSUARIO,
            U.CODUNIOP
        FROM dbo.M_USUARIOS U
        WHERE U.CODUNIOP IS NOT NULL

        UNION

        SELECT
            UU.IDUSUARIO,
            UU.CODUNIOP
        FROM dbo.M_USER_UNIDAD UU
        WHERE UU.IDESTADO = 1
    )
    SELECT
        U.IDUSUARIO,

        CONVERT(VARCHAR(12), U.RUT) + '-' +
            LTRIM(RTRIM(U.DV)) AS RUT,

        LTRIM(RTRIM(
            ISNULL(U.NOMBRE, '') + ' ' +
            ISNULL(U.AP_PATERNO, '') + ' ' +
            ISNULL(U.AP_MATERNO, '')
        )) AS NOMBRE,

        C.CENTROS,

        H.IDHEXTRAS,
        H.MONTO AS HORAS_AUTORIZADAS,
        H.MES,

        CASE H.MES
            WHEN 1 THEN 'Enero'
            WHEN 2 THEN 'Febrero'
            WHEN 3 THEN 'Marzo'
            WHEN 4 THEN 'Abril'
            WHEN 5 THEN 'Mayo'
            WHEN 6 THEN 'Junio'
            WHEN 7 THEN 'Julio'
            WHEN 8 THEN 'Agosto'
            WHEN 9 THEN 'Septiembre'
            WHEN 10 THEN 'Octubre'
            WHEN 11 THEN 'Noviembre'
            WHEN 12 THEN 'Diciembre'
            ELSE 'Desconocido'
        END AS MES_NOMBRE,

        H.ANIO,
        H.F_H_CREACION

    FROM dbo.M_USUARIOS U

    INNER JOIN dbo.M_HORAS_EXTRAS H
        ON H.IDUSUARIO = U.IDUSUARIO
       AND H.IDESTADO = 1
       AND (@MES = 0 OR H.MES = @MES)
       AND H.ANIO = @ANIO

    OUTER APPLY
    (
        SELECT STUFF
        (
            (
                SELECT DISTINCT
                    ', ' + OU.DESCRIPCION
                FROM CENTROS_TRABAJADOR CT
                INNER JOIN CENTROS_USUARIO CU ON CU.CODUNIOP = CT.CODUNIOP
                INNER JOIN dbo.M_UNIDAD_OPERATIVA OU ON OU.CODUNIOP = CT.CODUNIOP
                WHERE CT.IDUSUARIO = U.IDUSUARIO
                  AND
                  (
                      @CODUNIOP IS NULL
                      OR @CODUNIOP = 0
                      OR CT.CODUNIOP = @CODUNIOP
                  )
                FOR XML PATH(''), TYPE
            ).value('.', 'VARCHAR(MAX)'),
            1, 2, ''
        ) AS CENTROS
    ) C

    WHERE U.IDESTADO = 1

      AND EXISTS
      (
          SELECT 1
          FROM CENTROS_USUARIO CU
          WHERE
              (@CODUNIOP IS NULL OR @CODUNIOP = 0 OR CU.CODUNIOP = @CODUNIOP)

            AND EXISTS
            (
                SELECT 1
                FROM CENTROS_TRABAJADOR CT
                WHERE CT.IDUSUARIO = U.IDUSUARIO  AND CT.CODUNIOP = CU.CODUNIOP
            )
      )

    ORDER BY
        H.ANIO,
        H.MES,
        U.AP_PATERNO,
        U.AP_MATERNO,
        U.NOMBRE;

END;