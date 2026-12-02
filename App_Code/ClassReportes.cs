using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;

/// <summary>
/// Esta Clase permite Crear reportes de datos desde el sistema RRHH Web
/// </summary>

public class ClassReportes
{
    public int li_centro { get; set; }
    public int li_mes { get; set; }
    public int li_anio { get; set; }
    public string ls_rut { get; set; }
    public string ls_nombre { get; set; }
    public string ls_codigo_reloj { get; set; }
    public int? li_idreloj { get; set; }
    public string ls_orden { get; set; }
    public string ls_mensaje { get; set; }
    public bool lb_error { get; set; }

    BaseDatos bd = new BaseDatos();

    // Consulta del reporte
    public DataSet mfRepMarcaCentro()
    {
        DataSet ds = new DataSet();

        ls_mensaje = "";
        lb_error = false;

        try
        {
            using (SqlConnection conexion = bd.fnGetConn())
            using (SqlCommand comando = new SqlCommand("dbo.PU_RPT_MARCA_CENTRO", conexion))
            {
                comando.CommandType = CommandType.StoredProcedure;
                comando.Parameters.Add("@CENTRO", SqlDbType.Int).Value = li_centro;
                comando.Parameters.Add("@MES", SqlDbType.Int).Value = li_mes;
                comando.Parameters.Add("@ANIO", SqlDbType.Int).Value = li_anio;
                comando.Parameters.Add("@RUT", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(ls_rut) ? (object)DBNull.Value : ls_rut.Trim();
                comando.Parameters.Add("@NOMBRE", SqlDbType.VarChar, 100).Value = string.IsNullOrWhiteSpace(ls_nombre) ? (object)DBNull.Value : ls_nombre.Trim();
                comando.Parameters.Add("@CODIGO_RELOJ", SqlDbType.VarChar, 50).Value = string.IsNullOrWhiteSpace(ls_codigo_reloj) ? (object)DBNull.Value : ls_codigo_reloj.Trim();
                comando.Parameters.Add("@IDRELOJ", SqlDbType.Int).Value = li_idreloj.HasValue ? (object)li_idreloj.Value : DBNull.Value;
                comando.Parameters.Add("@ORDEN", SqlDbType.VarChar, 30).Value = string.IsNullOrWhiteSpace(ls_orden) ? "FECHA" : ls_orden.Trim();
                using (SqlDataAdapter da = new SqlDataAdapter(comando))
                {
                    da.Fill(ds);
                }
            }
        }
        catch (SqlException ex)
        {
            lb_error = true;
            ls_mensaje = "Error al obtener los datos: " + ex.Message;
        }
        catch (Exception ex)
        {
            lb_error = true;
            ls_mensaje = "Error al generar el reporte: " + ex.Message;
        }
        return ds;
    }
}