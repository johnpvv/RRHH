using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;

/// <summary>
/// Clase que permite interactuar con la Tabla de Horas extras de los trabajadores
/// </summary>
public class ClassHorasExtra
{
    modFunciones modfun = new modFunciones();
    BaseDatos bd = new BaseDatos();
    System.Data.SqlClient.SqlConnection con = null;

    public int li_idhextras { get; set; }
    public int li_idusuario { get; set; }
    public int li_coduniop { get; set; }
    public int li_monto { get; set; }
    public int li_hext_diurna { get; set; }
    public int li_hext_festiva { get; set; }
    public int li_mes { get; set; }
    public int li_anio { get; set; }
    public int li_idusuario_sesion { get; set; }
    // CONTROL DE ERRORES
    public string ls_mensaje { get; set; }
    public bool lb_error { get; set; }



    // MÉTODO GENERAL PARA EJECUTAR PROCEDIMIENTOS
    private DataSet mfEjecutarSP(string nombreSP, params SqlParameter[] parametros)
    {
        DataSet ds = new DataSet();
        lb_error = false;
        ls_mensaje = "";
        try
        {
            using (SqlConnection conexion = bd.fnGetConn())
            using (SqlCommand comando = new SqlCommand(nombreSP, conexion))
            {
                comando.CommandType = CommandType.StoredProcedure;
                comando.CommandTimeout = 120;
                if (parametros != null)
                {
                    foreach (SqlParameter parametro in parametros)
                    {
                        comando.Parameters.Add(parametro);
                    }
                }
                using (SqlDataAdapter adapter = new SqlDataAdapter(comando))
                {
                    adapter.Fill(ds);
                }
            }
        }
        catch (SqlException ex)
        {
            lb_error = true;
            ls_mensaje = "Error en base de datos: " + ex.Message;
        }
        catch (Exception ex)
        {
            lb_error = true;
            ls_mensaje = "Error al procesar la operación: " + ex.Message;
        }
        return ds;
    }
    // Buscar listado mediante SP
    public DataSet mfBuscarHorasExtra()
    {
        return mfEjecutarSP("dbo.PU_BUSCAR_HORAS_EXTRA",
            new SqlParameter("@CODUNIOP", SqlDbType.Int)
            {
                Value = li_coduniop == 0 ? (object)DBNull.Value : li_coduniop
            },
            new SqlParameter("@MES", SqlDbType.Int)
            {
                Value = li_mes
            },
            new SqlParameter("@ANIO", SqlDbType.Int)
            {
                Value = li_anio
            },
            new SqlParameter("@IDUSUARIO_SESION", SqlDbType.Int)
            {
                Value = li_idusuario_sesion
            }
        );
    }
    public DataSet mfBuscarDetalleHorasExtra()
    {
        SqlConnection cn = null;

        try
        {
            cn = bd.fnGetConn();

            string sql = @"
            SELECT
                IDHEXTRAS,
                IDUSUARIO,
                MONTO,
                HEXT_DIURNA,
                HEXT_FESTIVA,
                MES,
                ANIO,
                F_H_CREACION
            FROM dbo.M_HORAS_EXTRAS
            WHERE IDESTADO = 1
              AND (
                    (@IDHEXTRAS > 0 AND IDHEXTRAS = @IDHEXTRAS)
                    OR
                    (@IDHEXTRAS = 0
                     AND IDUSUARIO = @IDUSUARIO
                     AND MES = @MES
                     AND ANIO = @ANIO))";

            using (SqlCommand cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@IDHEXTRAS", SqlDbType.Int).Value = li_idhextras;
                cmd.Parameters.Add("@IDUSUARIO", SqlDbType.Int).Value = li_idusuario;
                cmd.Parameters.Add("@MES", SqlDbType.Int).Value = li_mes;
                cmd.Parameters.Add("@ANIO", SqlDbType.Int).Value = li_anio;

                DataSet ds = new DataSet();

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(ds);
                }

                return ds;
            }
        }
        finally
        {
            if (cn != null && cn.State != ConnectionState.Closed)
                cn.Close();
        }
    }
    //editar o guardar horas extras    
    public bool mfGuardarHorasExtra()
    {
        SqlConnection cn = null;

        try
        {
            cn = bd.fnGetConn();

            using (SqlCommand cmd = new SqlCommand(@"
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;

            IF @IDHEXTRAS > 0
            BEGIN
                UPDATE dbo.M_HORAS_EXTRAS
                SET
                    HEXT_DIURNA = @HEXT_DIURNA,
                    HEXT_FESTIVA = @HEXT_FESTIVA
                WHERE IDHEXTRAS = @IDHEXTRAS
                  AND IDUSUARIO = @IDUSUARIO
                  AND IDESTADO = 1;

                IF @@ROWCOUNT = 0
                    THROW 50001, 'No se encontró el registro de horas extras que desea modificar.', 1;
            END
            ELSE
            BEGIN
                IF EXISTS
                (
                    SELECT 1
                    FROM dbo.M_HORAS_EXTRAS
                    WHERE IDUSUARIO = @IDUSUARIO AND MES = @MES AND ANIO = @ANIO AND IDESTADO = 1
                )
                BEGIN
                    UPDATE dbo.M_HORAS_EXTRAS
                    SET
                        HEXT_DIURNA = @HEXT_DIURNA,
                        HEXT_FESTIVA = @HEXT_FESTIVA
                    WHERE IDUSUARIO = @IDUSUARIO AND MES = @MES AND ANIO = @ANIO AND IDESTADO = 1;
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.M_HORAS_EXTRAS
                    (
                        IDUSUARIO,
                        F_H_CREACION,
                        HEXT_DIURNA,
                        HEXT_FESTIVA,
                        MES,
                        ANIO,
                        IDESTADO
                    )
                    VALUES
                    (
                        @IDUSUARIO,
                        GETDATE(),
                        @HEXT_DIURNA,
                        @HEXT_FESTIVA,
                        @MES,
                        @ANIO,
                        1
                    );
                END
            END
            COMMIT TRANSACTION;", cn))
            {
                cmd.Parameters.Add("@IDHEXTRAS", SqlDbType.Int).Value = li_idhextras;
                cmd.Parameters.Add("@IDUSUARIO", SqlDbType.Int).Value = li_idusuario;
                cmd.Parameters.Add("@HEXT_DIURNA", SqlDbType.Int).Value = li_hext_diurna;
                cmd.Parameters.Add("@HEXT_FESTIVA", SqlDbType.Int).Value = li_hext_festiva;
                cmd.Parameters.Add("@MES", SqlDbType.Int).Value = li_mes;
                cmd.Parameters.Add("@ANIO", SqlDbType.Int).Value = li_anio;

                if (cn.State != ConnectionState.Open)
                    cn.Open();

                cmd.ExecuteNonQuery();

                return true;
            }
        }
        finally
        {
            if (cn != null && cn.State != ConnectionState.Closed)
                cn.Close();
        }
    }

    //eliminar horas extras
    public bool mfEliminarHorasExtra()
    {
        SqlConnection cn = null;

        try
        {
            cn = bd.fnGetConn();

            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE dbo.M_HORAS_EXTRAS
                SET IDESTADO = 3
                WHERE IDHEXTRAS = @IDHEXTRAS AND IDESTADO <> 3", cn))
            {
                cmd.Parameters.Add("@IDHEXTRAS", SqlDbType.Int).Value = li_idhextras;
                if (cn.State != ConnectionState.Open)
                    cn.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }
        finally
        {
            if (cn != null && cn.State != ConnectionState.Closed)
                cn.Close();
        }
    }
    public DataSet mfBuscarTrabajadorPorRut(int rut, string dv)
    {
        SqlConnection cn = null;
        DataSet ds = new DataSet();

        try
        {
            cn = bd.fnGetConn();

            using (SqlCommand cmd = new SqlCommand(@"
            SELECT
                U.IDUSUARIO,
                CONVERT(VARCHAR(12), U.RUT) + '-' + LTRIM(RTRIM(U.DV)) AS RUT,
                LTRIM(RTRIM(CONCAT(
                    U.NOMBRE, ' ',
                    U.AP_PATERNO, ' ',
                    U.AP_MATERNO
                ))) AS NOMBRE,
                STUFF
                (
                    (
                        SELECT DISTINCT
                            ', ' + OU.DESCRIPCION
                        FROM dbo.M_USER_UNIDAD UU
                        INNER JOIN dbo.M_UNIDAD_OPERATIVA OU ON OU.CODUNIOP = UU.CODUNIOP
                        WHERE UU.IDUSUARIO = U.IDUSUARIO AND UU.IDESTADO = 1
                        FOR XML PATH(''), TYPE
                    ).value('.', 'VARCHAR(MAX)'),
                    1, 2, ''
                ) AS CENTRO
            FROM dbo.M_USUARIOS U
            WHERE U.RUT = @RUT AND U.DV = @DV AND U.IDESTADO = 1
              AND EXISTS
              (
                  SELECT 1
                  FROM dbo.M_USER_UNIDAD UU
                  WHERE UU.IDUSUARIO = U.IDUSUARIO  AND UU.IDESTADO = 1)", cn))
            {
                cmd.Parameters.Add("@RUT", SqlDbType.Int).Value = rut;
                cmd.Parameters.Add("@DV", SqlDbType.Char, 1).Value = dv;

                if (cn.State != ConnectionState.Open)
                    cn.Open();

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(ds);
                }
            }

            return ds;
        }
        finally
        {
            if (cn != null && cn.State != ConnectionState.Closed)
                cn.Close();
        }
    }
    #region Carga Excel masivo
    public void ValidarFilaHorasExtraExcel(DataRow fila)
    {
        SqlConnection cn = null;

        try
        {
            int rut;
            int mes;
            int anio;
            int diurnas;
            int festivas;

            string dv = Convert.ToString(fila["DV"]).Trim().ToUpper();

            // Validar datos numéricos
            if (!int.TryParse(Convert.ToString(fila["RUT"]), out rut) ||
                !int.TryParse(Convert.ToString(fila["MES"]), out mes) ||
                !int.TryParse(Convert.ToString(fila["ANIO"]), out anio) ||
                !int.TryParse(Convert.ToString(fila["HEXT_DIURNA"]), out diurnas) ||
                !int.TryParse(Convert.ToString(fila["HEXT_FESTIVA"]), out festivas))
            {
                fila["ESTADO_VALIDACION"] = "ERROR";
                fila["OBSERVACION"] = "Existen valores numéricos inválidos.";
                return;
            }

            if (li_idusuario_sesion <= 0)
            {
                fila["ESTADO_VALIDACION"] = "ERROR";
                fila["OBSERVACION"] = "No se identificó al administrador conectado.";
                return;
            }

            cn = bd.fnGetConn();

            using (SqlCommand cmd = new SqlCommand(@"
            ;WITH CENTROS_USUARIO AS
            (
                SELECT CODUNIOP
                FROM dbo.M_USUARIOS
                WHERE IDUSUARIO = @IDUSUARIO_SESION
                  AND CODUNIOP IS NOT NULL

                UNION

                SELECT CODUNIOP
                FROM dbo.M_USER_UNIDAD
                WHERE IDUSUARIO = @IDUSUARIO_SESION
                  AND IDESTADO = 1
            )
            SELECT TOP 1
                U.IDUSUARIO,
                H.IDHEXTRAS
            FROM dbo.M_USUARIOS U
            LEFT JOIN dbo.M_HORAS_EXTRAS H
                ON H.IDUSUARIO = U.IDUSUARIO
               AND H.MES = @MES
               AND H.ANIO = @ANIO
               AND H.IDESTADO = 1
            WHERE U.RUT = @RUT
              AND U.DV = @DV
              AND U.IDESTADO = 1
              AND EXISTS
              (
                  SELECT 1
                  FROM CENTROS_USUARIO CU
                  WHERE
                  (
                      U.CODUNIOP = CU.CODUNIOP
                      OR EXISTS
                      (
                          SELECT 1
                          FROM dbo.M_USER_UNIDAD UT
                          WHERE UT.IDUSUARIO = U.IDUSUARIO
                            AND UT.CODUNIOP = CU.CODUNIOP
                            AND UT.IDESTADO = 1
                      )
                  ));", cn))
            {
                cmd.Parameters.Add("@IDUSUARIO_SESION", SqlDbType.Int).Value = li_idusuario_sesion;
                cmd.Parameters.Add("@RUT", SqlDbType.Int).Value = rut;
                cmd.Parameters.Add("@DV", SqlDbType.Char, 1).Value = dv;
                cmd.Parameters.Add("@MES", SqlDbType.Int).Value = mes;
                cmd.Parameters.Add("@ANIO", SqlDbType.Int).Value = anio;

                if (cn.State != ConnectionState.Open)
                    cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (!dr.Read())
                    {
                        fila["ESTADO_VALIDACION"] = "ERROR";
                        fila["OBSERVACION"] = "Trabajador no encontrado, inactivo o fuera de los centros autorizados.";
                        return;
                    }

                    li_idusuario = Convert.ToInt32(dr["IDUSUARIO"]);
                    int idHoras = dr["IDHEXTRAS"] == DBNull.Value ? 0 : Convert.ToInt32(dr["IDHEXTRAS"]);
                    fila["IDUSUARIO"] = li_idusuario;
                    fila["IDHEXTRAS"] = idHoras;
                    fila["ESTADO_VALIDACION"] = "VALIDADO";
                    fila["OBSERVACION"] = idHoras > 0 ? "Registro existente. Se actualizarán las horas del período." : "Nuevo registro. Listo para guardar.";
                }
            }
        }
        catch (Exception ex)
        {
            fila["ESTADO_VALIDACION"] = "ERROR";
            fila["OBSERVACION"] = "Error al validar en BD: " + ex.Message;
        }
        finally
        {
            if (cn != null && cn.State != ConnectionState.Closed)
                cn.Close();
        }
    }
    public int mfGuardarHorasExtraExcel()
    {
        SqlConnection cn = null;
        try
        {
            cn = bd.fnGetConn();

            using (SqlCommand cmd = new SqlCommand(@"
            SET XACT_ABORT ON;
            DECLARE @IDRESULTADO INT;
            BEGIN TRANSACTION;
            -- Si viene un ID, actualizamos ese registro.
            IF @IDHEXTRAS > 0
            BEGIN
                UPDATE dbo.M_HORAS_EXTRAS
                SET
                    HEXT_DIURNA = @HEXT_DIURNA,
                    HEXT_FESTIVA = @HEXT_FESTIVA
                WHERE IDHEXTRAS = @IDHEXTRAS
                  AND IDUSUARIO = @IDUSUARIO
                  AND MES = @MES
                  AND ANIO = @ANIO
                  AND IDESTADO = 1;

                IF @@ROWCOUNT = 0
                    THROW 50001, 'El registro a actualizar ya no existe o fue anulado.', 1;

                SET @IDRESULTADO = @IDHEXTRAS;
            END
            ELSE
            BEGIN
                -- Buscar registro activo existente.
                SELECT @IDRESULTADO = IDHEXTRAS
                FROM dbo.M_HORAS_EXTRAS WITH (UPDLOCK, HOLDLOCK)
                WHERE IDUSUARIO = @IDUSUARIO
                  AND MES = @MES
                  AND ANIO = @ANIO
                  AND IDESTADO = 1;

                IF @IDRESULTADO IS NOT NULL
                BEGIN
                    UPDATE dbo.M_HORAS_EXTRAS
                    SET
                        HEXT_DIURNA = @HEXT_DIURNA,
                        HEXT_FESTIVA = @HEXT_FESTIVA
                    WHERE IDHEXTRAS = @IDRESULTADO;
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.M_HORAS_EXTRAS
                    (
                        IDUSUARIO,
                        F_H_CREACION,
                        HEXT_DIURNA,
                        HEXT_FESTIVA,
                        MES,
                        ANIO,
                        IDESTADO
                    )
                    VALUES
                    (
                        @IDUSUARIO,
                        GETDATE(),
                        @HEXT_DIURNA,
                        @HEXT_FESTIVA,
                        @MES,
                        @ANIO,
                        1
                    );
                    SET @IDRESULTADO = CONVERT(INT, SCOPE_IDENTITY());
                END
            END
            COMMIT TRANSACTION;
            SELECT @IDRESULTADO AS IDHEXTRAS;", cn))
            {
                cmd.Parameters.Add("@IDHEXTRAS", SqlDbType.Int).Value = li_idhextras;
                cmd.Parameters.Add("@IDUSUARIO", SqlDbType.Int).Value = li_idusuario;
                cmd.Parameters.Add("@HEXT_DIURNA", SqlDbType.Int).Value = li_hext_diurna;
                cmd.Parameters.Add("@HEXT_FESTIVA", SqlDbType.Int).Value = li_hext_festiva;
                cmd.Parameters.Add("@MES", SqlDbType.Int).Value = li_mes;
                cmd.Parameters.Add("@ANIO", SqlDbType.Int).Value = li_anio;

                if (cn.State != ConnectionState.Open)
                    cn.Open();

                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }
        finally
        {
            if (cn != null && cn.State != ConnectionState.Closed)
                cn.Close();
        }
    }
    #endregion
}