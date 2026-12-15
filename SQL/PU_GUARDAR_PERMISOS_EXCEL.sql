USE [rrhhloes_]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO


CREATE OR ALTER PROCEDURE dbo.PU_GUARDAR_PERMISOS_EXCEL
(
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
NOMBRE: PU_GUARDAR_PERMISOS_EXCEL
CREADOR: [John Vaccarella V.]
FECHA CREACIÓN: 15/12/2026
DESCRIPCIÓN: Permite insertar permisos de trabajadores provenientes de una
             carga masiva Excel, registrando fechas, horario y días autorizados.
             Cada ejecución inserta un único permiso y devuelve su identificador.

PARÁMETROS:
    @IDTIPOPERMISO : Tipo de permiso.
    @IDUSUARIO     : Trabajador asociado.
    @FECHA_INI     : Fecha de inicio.
    @FECHA_FIN     : Fecha de término.
    @HINICIO       : Hora de inicio (opcional).
    @HTERMINO      : Hora de término (opcional).
    @DIAS          : Cantidad de días del permiso.

PRUEBAS:
    EXEC dbo.PU_GUARDAR_PERMISOS_EXCEL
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