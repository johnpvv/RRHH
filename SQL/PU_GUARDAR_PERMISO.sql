

CREATE OR ALTER PROCEDURE dbo.PU_GUARDAR_PERMISO
(
    @IDPERMISO INT,
    @IDTIPOPERMISO INT,
    @IDUSUARIO INT,
    @FECHA_INI DATE,
    @FECHA_FIN DATE,
    @HINICIO DATETIME = NULL,
    @HTERMINO DATETIME = NULL,
    @DIAS DECIMAL(18,1)
)
AS
/*******************************************************************************
NOMBRE: PU_GUARDAR_PERMISO
CREADOR: [John Vaccarella V.]
FECHA CREACIÓN: 09/12/2026
DESCRIPCIÓN: Permite insertar o actualizar un permiso de un trabajador,
             registrando fechas, horario y cantidad de días autorizados.

PARÁMETROS:
    @IDPERMISO  : Identificador del permiso (0 = nuevo).
    @IDTIPOPERMISO: Tipo de permiso.
    @IDUSUARIO  : Trabajador asociado.
    @FECHA_INI  : Fecha de inicio.
    @FECHA_FIN  : Fecha de término.
    @HINICIO    : Hora de inicio (opcional).
    @HTERMINO   : Hora de término (opcional).
    @DIAS       : Cantidad de días del permiso.

PRUEBAS:
    -- Nuevo permiso:
    EXEC dbo.PU_GUARDAR_PERMISO
        @IDPERMISO = 0,
        @IDTIPOPERMISO = 3,
        @IDUSUARIO = 1225,
        @FECHA_INI = '2026-12-10',
        @FECHA_FIN = '2026-12-10',
        @HINICIO = NULL,
        @HTERMINO = NULL,
        @DIAS = 1.0;

    -- Actualizar permiso:
    EXEC dbo.PU_GUARDAR_PERMISO
        @IDPERMISO = 1,
        @IDTIPOPERMISO = 3,
        @IDUSUARIO = 1,
        @FECHA_INI = '2026-12-10',
        @FECHA_FIN = '2026-12-10',
        @HINICIO = NULL,
        @HTERMINO = NULL,
        @DIAS = 1.0;
*******************************************************************************/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @IDPERMISO_RESULTADO INT;

    BEGIN TRY

        /* VALIDACIONES BÁSICAS */

        IF ISNULL(@IDTIPOPERMISO, 0) <= 0
            THROW 50001, 'Debe seleccionar un tipo de permiso.', 1;

        IF ISNULL(@IDUSUARIO, 0) <= 0
            THROW 50002, 'Debe seleccionar un trabajador.', 1;

        IF @FECHA_INI IS NULL OR @FECHA_FIN IS NULL
            THROW 50003, 'Debe ingresar las fechas del permiso.', 1;

        IF @FECHA_FIN < @FECHA_INI
            THROW 50004, 'La fecha de término no puede ser anterior a la fecha de inicio.', 1;

        IF @DIAS IS NULL OR @DIAS <= 0
            THROW 50005, 'La cantidad de días del permiso debe ser mayor que cero.', 1;

        IF (@HINICIO IS NULL AND @HTERMINO IS NOT NULL)
           OR (@HINICIO IS NOT NULL AND @HTERMINO IS NULL)
            THROW 50006, 'Debe ingresar ambas horas o dejar ambas vacías.', 1;

        IF @HINICIO IS NOT NULL AND @HTERMINO <= @HINICIO
            THROW 50007, 'La hora de término debe ser posterior a la hora de inicio.', 1;

        BEGIN TRANSACTION;

        /* INSERTAR NUEVO PERMISO */

        IF ISNULL(@IDPERMISO, 0) = 0
        BEGIN

            INSERT INTO dbo.M_PERMISOS
            (
                IDTIPOPERMISO,
                IDUSUARIO,
                FECHA_INI,
                FECHA_FIN,
                HINICIO,
                HTERMINO,
                F_H_CREACION,
                DIAS,
                IDESTADO
            )
            VALUES
            (
                @IDTIPOPERMISO,
                @IDUSUARIO,
                @FECHA_INI,
                @FECHA_FIN,
                @HINICIO,
                @HTERMINO,
                GETDATE(),
                @DIAS,
                1
            );

            SET @IDPERMISO_RESULTADO = CONVERT(INT, SCOPE_IDENTITY());

        END
        ELSE
        BEGIN

            /* VERIFICAR QUE EXISTA EL PERMISO */

            IF NOT EXISTS
            (
                SELECT 1
                FROM dbo.M_PERMISOS
                WHERE IDPERMISO = @IDPERMISO
                  AND IDESTADO = 1
            )
                THROW 50008, 'El permiso que intenta modificar no existe o está anulado.', 1;

            /* ACTUALIZAR PERMISO */

            UPDATE dbo.M_PERMISOS
            SET
                IDTIPOPERMISO = @IDTIPOPERMISO,
                IDUSUARIO = @IDUSUARIO,
                FECHA_INI = @FECHA_INI,
                FECHA_FIN = @FECHA_FIN,
                HINICIO = @HINICIO,
                HTERMINO = @HTERMINO,
                DIAS = @DIAS
            WHERE IDPERMISO = @IDPERMISO
              AND IDESTADO = 1;

            SET @IDPERMISO_RESULTADO = @IDPERMISO;

        END

        COMMIT TRANSACTION;

        /* DEVOLVER IDENTIFICADOR */

        SELECT @IDPERMISO_RESULTADO AS IDPERMISO;

    END TRY
    BEGIN CATCH

        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;

    END CATCH
END;
GO