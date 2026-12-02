
CREATE OR ALTER PROCEDURE dbo.PU_RPT_MARCA_CENTRO
(
    @CENTRO INT,
    @MES INT,
    @ANIO INT,
    @RUT VARCHAR(20) = NULL,
    @NOMBRE VARCHAR(100) = NULL,
    @CODIGO_RELOJ VARCHAR(50) = NULL,
    @IDRELOJ INT = NULL,
	@ORDEN VARCHAR(30) = 'FECHA'
)
AS
BEGIN

	/*****************************************************************************************************************************
	NOMBRE: pu_rpt_marca_centro
	CREADOR: [John Vaccarella V.]
	FECHA CREACIÓN: 01/12/2026

	DESCRIPCIÓN:
	Reporte de marcaciones realizadas en relojes asociados a un centro. Permite filtrar por mes, año, RUT, nombre, código de 
	reloj e ID de reloj. Identifica si el trabajador registra marcaciones en otros centros durante el período consultado.

	PARÁMETROS:
		@CENTRO			Centro de las marcaciones (obligatorio)
		@MES			Mes (obligatorio)
		@ANIO			Año (obligatorio)
		@RUT			RUT (opcional)
		@NOMBRE			Nombre o apellidos (opcional)
		@CODIGO_RELOJ	Código del trabajador en el reloj (opcional)
		@IDRELOJ		Identificador del reloj (opcional)
		@ORDEN			Orden de las columnas(defecto fecha) opcional

	PRUEBAS:
	EXEC dbo.pu_rpt_marca_centro @CENTRO = 1, @MES = 11, @ANIO = 2026;

	*****************************************************************************************************************************/
    SET NOCOUNT ON;

    /*==============================================================
      VALIDACIONES
    ==============================================================*/

    IF @CENTRO IS NULL OR @CENTRO <= 0
    BEGIN
        RAISERROR('Debe indicar un centro válido.', 16, 1);
        RETURN;
    END;

    IF @MES IS NULL OR @MES < 1 OR @MES > 12
    BEGIN
        RAISERROR('Debe indicar un mes válido.', 16, 1);
        RETURN;
    END;

    IF @ANIO IS NULL OR @ANIO < 2000
    BEGIN
        RAISERROR('Debe indicar un año válido.', 16, 1);
        RETURN;
    END;
	IF @ORDEN NOT IN ('FECHA', 'TRABAJADOR', 'RUT', 'CODIGO_RELOJ', 'IDRELOJ', 'TIPO')
    BEGIN
        SET @ORDEN = 'FECHA';
    END;

    /*==============================================================
      PERÍODO
    ==============================================================*/

    DECLARE @FECHA_INI DATE;
    DECLARE @FECHA_FIN DATE;

    SET @FECHA_INI = DATEFROMPARTS(@ANIO, @MES, 1);
    SET @FECHA_FIN = DATEADD(MONTH, 1, @FECHA_INI);

    /*==============================================================
      BASE DE MARCACIONES DEL CENTRO
    ==============================================================*/

    SELECT
        M.IDMARCACION,
        M.F_H_MARCA,
        M.TIPO_MARCA,

        CASE
            WHEN M.TIPO_MARCA = 0 THEN 'Entrada'
            WHEN M.TIPO_MARCA = 1 THEN 'Salida'
            ELSE 'Sin clasificar'
        END AS TIPO_MARCA_DESC,

        M.CODIGO_EMP_RELOJ,
        M.IDRELOJ,
        R.CODUNIOP AS CENTRO_MARCA,
        UO.DESCRIPCION AS CENTRO,
        UR.IDUSUARIO,
        US.RUT,
        US.DV,

        CASE
            WHEN US.IDUSUARIO IS NOT NULL THEN
                LTRIM(RTRIM(
                    ISNULL(US.NOMBRE, '') + ' ' +
                    ISNULL(US.AP_PATERNO, '')+ ' ' +
					ISNULL(US.AP_MATERNO, '')
                ))
            ELSE 'Pendiente de identificación'
        END AS TRABAJADOR,
        M.OBSERVACIONES,
        ISNULL(M.IDESTADO, 1) AS IDESTADO

    INTO #MARCAS_BASE
    FROM dbo.M_MARCACIONES M
    INNER JOIN dbo.M_RELOJES R ON R.IDRELOJ = M.IDRELOJ
    LEFT JOIN dbo.M_UNIDAD_OPERATIVA UO ON UO.CODUNIOP = R.CODUNIOP
    OUTER APPLY
    (
        SELECT TOP 1
            MR.IDUSUARIO,
            MR.IDUSRRELOJ
        FROM dbo.M_USR_RELOJ MR
        WHERE MR.IDUSRELOJ = M.CODIGO_EMP_RELOJ
          AND MR.IDRELOJ = M.IDRELOJ
          AND ISNULL(MR.IDESTADO, 1) <> 3
        ORDER BY
            CASE
                WHEN MR.IDUSUARIO IS NOT NULL THEN 0
                ELSE 1
            END,
            MR.IDUSRRELOJ DESC
    ) UR

    LEFT JOIN dbo.M_USUARIOS US ON US.IDUSUARIO = UR.IDUSUARIO
    WHERE M.F_H_MARCA >= @FECHA_INI
      AND M.F_H_MARCA < @FECHA_FIN
      AND ISNULL(M.IDESTADO, 1) <> 3
      AND R.CODUNIOP = @CENTRO
      AND (
            @RUT IS NULL
            OR LTRIM(RTRIM(@RUT)) = ''
            OR US.RUT LIKE '%' + LTRIM(RTRIM(@RUT)) + '%'
      )
      AND (
            @NOMBRE IS NULL
            OR LTRIM(RTRIM(@NOMBRE)) = ''
            OR US.NOMBRE LIKE '%' + LTRIM(RTRIM(@NOMBRE)) + '%'
            OR US.AP_PATERNO LIKE '%' + LTRIM(RTRIM(@NOMBRE)) + '%'
			OR US.AP_MATERNO LIKE '%' + LTRIM(RTRIM(@NOMBRE)) + '%'
            OR (
                ISNULL(US.NOMBRE, '') + ' ' +
                ISNULL(US.AP_PATERNO, '') + ' ' +
				ISNULL(US.AP_MATERNO, '')
            ) LIKE '%' + LTRIM(RTRIM(@NOMBRE)) + '%'
      )

      AND (
            @CODIGO_RELOJ IS NULL
            OR LTRIM(RTRIM(@CODIGO_RELOJ)) = ''
            OR M.CODIGO_EMP_RELOJ LIKE '%' + LTRIM(RTRIM(@CODIGO_RELOJ)) + '%'
      )

      AND (
            @IDRELOJ IS NULL OR M.IDRELOJ = @IDRELOJ
      );

    /*==============================================================
      INDEX TEMPORAL
    ==============================================================*/

    CREATE INDEX IX_MARCAS_BASE_IDUSUARIO ON #MARCAS_BASE (IDUSUARIO, F_H_MARCA);

    /*==============================================================
      IDENTIFICAR MARCAS EN OTROS CENTROS DURANTE EL MISMO PERÍODO
    ==============================================================*/

    SELECT
        B.IDMARCACION,
        CASE
            WHEN B.IDUSUARIO IS NULL THEN 'No'
            WHEN EXISTS
            (
                SELECT 1

                FROM dbo.M_MARCACIONES MO
                INNER JOIN dbo.M_RELOJES RO ON RO.IDRELOJ = MO.IDRELOJ
                INNER JOIN dbo.M_USR_RELOJ MRO ON MRO.IDRELOJ = MO.IDRELOJ
                   AND MRO.IDUSRELOJ = MO.CODIGO_EMP_RELOJ
                   AND MRO.IDUSUARIO = B.IDUSUARIO
                   AND ISNULL(MRO.IDESTADO, 1) <> 3

                WHERE MO.F_H_MARCA >= @FECHA_INI
                  AND MO.F_H_MARCA < @FECHA_FIN
                  AND ISNULL(MO.IDESTADO, 1) <> 3
                  AND RO.CODUNIOP <> @CENTRO
            )
            THEN 'Sí'
            ELSE 'No'
        END AS MARCA_OTRO_CENTRO
    INTO #ANOMALIAS
    FROM #MARCAS_BASE B
    GROUP BY
        B.IDMARCACION,
        B.IDUSUARIO;

    /*==============================================================
      RESULTADO FINAL
    ==============================================================*/

    SELECT
        --B.IDMARCACION AS [N°],
        --B.RUT AS [RUT],
        --B.DV AS [DV],
		CONCAT(B.RUT, '-', B.DV) AS [RUT],
        B.TRABAJADOR AS [Trabajador],
        B.F_H_MARCA AS [Fecha y hora],
        B.TIPO_MARCA_DESC AS [Tipo de marca],
        B.CENTRO AS [Centro],
        B.IDRELOJ AS [Reloj],
        B.CODIGO_EMP_RELOJ AS [Código reloj],
        B.OBSERVACIONES AS [Observaciones],
        A.MARCA_OTRO_CENTRO AS [Marca en otro centro]
    FROM #MARCAS_BASE B

    INNER JOIN #ANOMALIAS A ON A.IDMARCACION = B.IDMARCACION
        ORDER BY
        CASE WHEN @ORDEN = 'FECHA'
             THEN B.F_H_MARCA END,
        CASE WHEN @ORDEN = 'TRABAJADOR'
             THEN B.TRABAJADOR END,
        CASE WHEN @ORDEN = 'RUT'
             THEN B.RUT END,
        CASE WHEN @ORDEN = 'CODIGO_RELOJ'
             THEN B.CODIGO_EMP_RELOJ END,
        CASE WHEN @ORDEN = 'IDRELOJ'
             THEN B.IDRELOJ END,
        CASE WHEN @ORDEN = 'TIPO'
             THEN B.TIPO_MARCA_DESC END,
        B.F_H_MARCA,
        B.TRABAJADOR;
    DROP TABLE #ANOMALIAS;
    DROP TABLE #MARCAS_BASE;
END;
GO