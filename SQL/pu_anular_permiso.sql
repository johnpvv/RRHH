
CREATE or alter PROCEDURE dbo.PU_ANULAR_PERMISO
    @IDPERMISO INT,
    @IDUSUARIO_SESION INT
AS
/*******************************************************************************
NOMBRE: PU_ANULAR_PERMISO
CREADOR: [John Vaccarella V.]
FECHA CREACIÓN: 10/12/2026
DESCRIPCIÓN: Anula un permiso mediante cambio de estado, conservando
             el registro y sus documentos.
PARÁMETROS:
    @IDPERMISO          INT
    @IDUSUARIO_SESION   INT
PRUEBAS:
    EXEC dbo.PU_ANULAR_PERMISO
        @IDPERMISO = 1,
        @IDUSUARIO_SESION = 1;
*******************************************************************************/
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1
        FROM M_PERMISOS P
        INNER JOIN M_USUARIOS UT
            ON UT.IDUSUARIO = P.IDUSUARIO
        INNER JOIN M_USUARIOS US
            ON US.IDUSUARIO = @IDUSUARIO_SESION
        WHERE P.IDPERMISO = @IDPERMISO
          AND P.IDESTADO = 1
          AND
          (
              UT.CODUNIOP = US.CODUNIOP
              OR EXISTS
              (
                  SELECT 1
                  FROM M_USER_UNIDAD MU
                  WHERE MU.IDUSUARIO = @IDUSUARIO_SESION
                    AND MU.CODUNIOP = UT.CODUNIOP
                    AND MU.IDESTADO = 1
              )
          )
    )
    BEGIN
        SELECT 0 AS EXITO,
               'El permiso no existe, ya está anulado o no tiene autorización para modificarlo.' AS MENSAJE;
        RETURN;
    END;

    UPDATE M_PERMISOS
    SET IDESTADO = 3
    WHERE IDPERMISO = @IDPERMISO
      AND IDESTADO = 1;

    SELECT 1 AS EXITO,
           'Permiso anulado correctamente.' AS MENSAJE;
END;
GO
