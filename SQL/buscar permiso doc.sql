

CREATE OR ALTER PROCEDURE dbo.PU_BUSCAR_PERMISO_DOC
(
    @IDPERMISO INT,
	@IDPERMISODOC INT = NULL
)
AS
/*******************************************************************************
NOMBRE: PU_BUSCAR_PERMISO_DOC
CREADOR: [John Vaccarella V.]
FECHA CREACIÓN: 09/12/2026
DESCRIPCIÓN: Permite consultar los documentos asociados a un permiso.

PARÁMETROS:
    @IDPERMISO: Identificador del permiso.

PRUEBAS:
    EXEC dbo.PU_BUSCAR_PERMISO_DOC @IDPERMISO = 1;
*******************************************************************************/
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY

        IF ISNULL(@IDPERMISO, 0) <= 0
            THROW 50001, 'Debe indicar un permiso válido.', 1;

        SELECT
            IDPERMISODOC,
            IDPERMISO,
            F_H_CREACION,
            IDTIPODOC,
            DESCRIPCION,
            TIPO,
            DOCUMENTO,
            LEN(DOCUMENTO) AS LARGO_DOCUMENTO
        FROM dbo.M_PERMISO_DOC
        WHERE IDPERMISO = @IDPERMISO AND IDESTADO = 1
		AND (@IDPERMISODOC IS NULL OR IDPERMISODOC = @IDPERMISODOC)
        ORDER BY F_H_CREACION DESC, IDPERMISODOC DESC;

    END TRY
    BEGIN CATCH
        THROW;
    END CATCH
END;
GO