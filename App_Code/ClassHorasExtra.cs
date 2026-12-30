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
    //buscar por detalla de trabajador
    //public DataSet mfBuscarDetalleHorasExtra()
    //{
    //    SqlConnection cn = null;

    //    try
    //    {
    //        cn = bd.fnGetConn();

    //        using (SqlCommand cmd = new SqlCommand(@"
    //        SELECT
    //            IDHEXTRAS,
    //            IDUSUARIO,
    //            MONTO,
    //            MES,
    //            ANIO,
    //            F_H_CREACION
    //        FROM dbo.M_HORAS_EXTRAS
    //        WHERE IDUSUARIO = @IDUSUARIO AND MES = @MES AND ANIO = @ANIO AND IDESTADO = 1", cn))
    //        {
    //            cmd.Parameters.Add("@IDUSUARIO", SqlDbType.Int).Value = li_idusuario;
    //            cmd.Parameters.Add("@MES", SqlDbType.Int).Value = li_mes;
    //            cmd.Parameters.Add("@ANIO", SqlDbType.Int).Value = li_anio;

    //            DataSet ds = new DataSet();

    //            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
    //            {
    //                da.Fill(ds);
    //            }

    //            return ds;
    //        }
    //    }
    //    finally
    //    {
    //        if (cn != null && cn.State != ConnectionState.Closed)
    //            cn.Close();
    //    }
    //}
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

            IF EXISTS (
                SELECT 1
                FROM dbo.M_HORAS_EXTRAS
                WHERE IDUSUARIO = @IDUSUARIO AND MES = @MES AND ANIO = @ANIO AND IDESTADO = 1
            )
            BEGIN
                UPDATE dbo.M_HORAS_EXTRAS
                SET MONTO = @MONTO
                WHERE IDUSUARIO = @IDUSUARIO AND MES = @MES AND ANIO = @ANIO AND IDESTADO = 1;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.M_HORAS_EXTRAS
                (
                    IDUSUARIO,
                    F_H_CREACION,
                    MONTO,
                    MES,
                    ANIO,
                    IDESTADO
                )
                VALUES
                (
                    @IDUSUARIO,
                    GETDATE(),
                    @MONTO,
                    @MES,
                    @ANIO,
                    1
                );
            END
            COMMIT TRANSACTION;", cn))
            {
                cmd.Parameters.Add("@IDUSUARIO", SqlDbType.Int).Value = li_idusuario;
                cmd.Parameters.Add("@MONTO", SqlDbType.Int).Value = li_monto;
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
}