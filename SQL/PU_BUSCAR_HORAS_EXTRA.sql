
create or ALTER PROCEDURE dbo.PU_BUSCAR_HORAS_EXTRA
(
    @CODUNIOP INT = NULL,
    @MES INT,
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
    @CODUNIOP : Centro o unidad operativa. NULL = todos los centros.
    @MES      : Mes de consulta.
    @ANIO     : Año de consulta.

PRUEBAS:
    EXEC dbo.PU_BUSCAR_HORAS_EXTRA
        @CODUNIOP = 122,
        @MES = 12,
        @ANIO = 2026;
*******************************************************************************/
BEGIN
    SET NOCOUNT ON;

    SELECT
        U.IDUSUARIO,
        CONVERT(VARCHAR(12), U.RUT) + '-' + LTRIM(RTRIM(U.DV)) AS RUT,
        LTRIM(RTRIM( CONCAT(U.NOMBRE, ' ', U.AP_PATERNO, ' ', U.AP_MATERNO ) )) AS NOMBRE,
        UU.CODUNIOP,
        OU.DESCRIPCION AS CENTRO,
        ISNULL(H.IDHEXTRAS, 0) AS IDHEXTRAS,
        ISNULL(H.MONTO, 0) AS HORAS_AUTORIZADAS,
        H.MES,
        H.ANIO,
        H.F_H_CREACION

    FROM dbo.M_USUARIOS U

    INNER JOIN dbo.M_USER_UNIDAD UU ON UU.IDUSUARIO = U.IDUSUARIO AND UU.IDESTADO = 1
    INNER JOIN dbo.M_UNIDAD_OPERATIVA OU  ON OU.CODUNIOP = UU.CODUNIOP
    INNER JOIN dbo.M_HORAS_EXTRAS H ON H.IDUSUARIO = U.IDUSUARIO AND H.MES = @MES AND H.ANIO = @ANIO AND H.IDESTADO = 1
    WHERE
        U.IDESTADO = 1
        AND (@CODUNIOP IS NULL OR UU.CODUNIOP = @CODUNIOP)

    ORDER BY
        OU.DESCRIPCION,
        U.AP_PATERNO,
        U.AP_MATERNO,
        U.NOMBRE;

END;
GO