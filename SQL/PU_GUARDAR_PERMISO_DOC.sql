

CREATE OR ALTER PROCEDURE dbo.PU_GUARDAR_PERMISO_DOC
(
    @IDPERMISODOC INT,
    @IDPERMISO INT,
    @DOCUMENTO VARCHAR(MAX),
    @IDTIPODOC INT = NULL,
    @DESCRIPCION VARCHAR(100) = NULL,
    @TIPO VARCHAR(10) = NULL
)
AS
/*******************************************************************************
NOMBRE: PU_GUARDAR_PERMISO_DOC
CREADOR: [John Vaccarella V.]
FECHA CREACIÓN: 09/12/2026
DESCRIPCIÓN: Permite insertar o actualizar documentos asociados a un permiso.

PARÁMETROS:
    @IDPERMISODOC : Identificador del documento (0 = nuevo).
    @IDPERMISO    : Identificador del permiso.
    @DOCUMENTO    : Archivo codificado en Base64.
    @IDTIPODOC    : Tipo de documento (opcional).
    @DESCRIPCION  : Descripción del documento.
    @TIPO         : Tipo MIME del archivo.

PRUEBAS:
    EXEC dbo.PU_GUARDAR_PERMISO_DOC
        @IDPERMISODOC = 0,
        @IDPERMISO = 1,
        @DOCUMENTO = 'BASE64_DE_PRUEBA',
        @IDTIPODOC = NULL,
        @DESCRIPCION = 'Documento de prueba',
        @TIPO = 'application/pdf';
*******************************************************************************/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @IDPERMISODOC_RESULTADO INT;

    BEGIN TRY

        IF ISNULL(@IDPERMISO, 0) <= 0
            THROW 50001, 'Debe indicar un permiso válido.', 1;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.M_PERMISOS
            WHERE IDPERMISO = @IDPERMISO
              AND IDESTADO = 1
        )
            THROW 50002, 'El permiso no existe o se encuentra anulado.', 1;

        IF @IDPERMISODOC = 0
        BEGIN

            IF NULLIF(@DOCUMENTO, '') IS NULL
                THROW 50003, 'Debe proporcionar el documento.', 1;

            INSERT INTO dbo.M_PERMISO_DOC
            (
                IDPERMISO,
                F_H_CREACION,
                IDESTADO,
                DOCUMENTO,
                IDTIPODOC,
                DESCRIPCION,
                TIPO
            )
            VALUES
            (
                @IDPERMISO,
                GETDATE(),
                1,
                @DOCUMENTO,
                @IDTIPODOC,
                @DESCRIPCION,
                @TIPO
            );

            SET @IDPERMISODOC_RESULTADO = CONVERT(INT, SCOPE_IDENTITY());

        END
        ELSE
        BEGIN

            IF NOT EXISTS
            (
                SELECT 1
                FROM dbo.M_PERMISO_DOC
                WHERE IDPERMISODOC = @IDPERMISODOC
                  AND IDPERMISO = @IDPERMISO
                  AND IDESTADO = 1
            )
                THROW 50004, 'El documento no existe o no pertenece al permiso indicado.', 1;

            UPDATE dbo.M_PERMISO_DOC
            SET
                DOCUMENTO = COALESCE(@DOCUMENTO, DOCUMENTO),
                IDTIPODOC = @IDTIPODOC,
                DESCRIPCION = @DESCRIPCION,
                TIPO = @TIPO
            WHERE IDPERMISODOC = @IDPERMISODOC
              AND IDPERMISO = @IDPERMISO
              AND IDESTADO = 1;

            SET @IDPERMISODOC_RESULTADO = @IDPERMISODOC;

        END

        SELECT
            @IDPERMISODOC_RESULTADO AS IDPERMISODOC,
            @IDPERMISO AS IDPERMISO;

    END TRY
    BEGIN CATCH
        THROW;
    END CATCH
END;
GO