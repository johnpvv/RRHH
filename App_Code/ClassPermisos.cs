using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Data;
using System.Data.SqlClient;

/// <summary>
/// Clase que permite la gestion de permisos de un trabajador
/// </summary>
public class ClassPermisos
{
    modFunciones modfun = new modFunciones();
    BaseDatos bd = new BaseDatos();
    System.Data.SqlClient.SqlConnection con = null;

    //Campos generales
    public int li_idpermiso { get; set; }
    public int li_idtipopermiso { get; set; }
    public int li_idusuario { get; set; }

    public DateTime? ld_fecha { get; set; }
    public DateTime? ld_hinicio { get; set; }
    public DateTime? ld_htermino { get; set; }

    public decimal? ld_dias { get; set; }
    public int? li_minutos_permiso { get; set; }
    public int? li_idestado { get; set; }

    // FILTROS DE BÚSQUEDA
    public string ls_rut { get; set; }
    public string ls_nombre { get; set; }
    public int? li_idusuario_web { get; set; }
    public int? li_idcentro { get; set; }
    public DateTime? ld_fecha_ini { get; set; }
    public DateTime? ld_fecha_fin { get; set; }

    // DOCUMENTACIÓN
    public int li_idpermisodoc { get; set; }
    public int? li_idtipodoc { get; set; }

    public string ls_documento { get; set; }
    public string ls_descripcion { get; set; }
    public string ls_tipo { get; set; }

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

    public DataSet mfBuscarTiposPermiso()
    {
        return mfEjecutarSP("dbo.PU_BUSCAR_TIPOS_PERMISO");
    }

    public DataSet mfBuscarPermisos()
    {
        return mfEjecutarSP("dbo.PU_BUSCAR_PERMISOS",
            new SqlParameter("@IDPERMISO", SqlDbType.Int)
            {
                Value = li_idpermiso > 0 ? (object)li_idpermiso : DBNull.Value
            },
            new SqlParameter("@IDUSUARIO", SqlDbType.Int)
            {
                Value = li_idusuario > 0 ? (object)li_idusuario : DBNull.Value
            },
            new SqlParameter("@IDTIPOPERMISO", SqlDbType.Int)
            {
                Value = li_idtipopermiso > 0 ? (object)li_idtipopermiso : DBNull.Value
            },
            new SqlParameter("@RUT", SqlDbType.VarChar, 20)
            {
                Value = string.IsNullOrWhiteSpace(ls_rut) ? (object)DBNull.Value : ls_rut.Trim()
            },
            new SqlParameter("@NOMBRE", SqlDbType.VarChar, 100)
            {
                Value = string.IsNullOrWhiteSpace(ls_nombre) ? (object)DBNull.Value : ls_nombre.Trim()
            },
            new SqlParameter("@FECHA_INI", SqlDbType.Date)
            {
                Value = ld_fecha_ini.HasValue ? (object)ld_fecha_ini.Value.Date : DBNull.Value
            },
            new SqlParameter("@FECHA_FIN", SqlDbType.Date)
            {
                Value = ld_fecha_fin.HasValue ? (object)ld_fecha_fin.Value.Date : DBNull.Value
            },
            new SqlParameter("@IDESTADO", SqlDbType.Int)
            {
                Value = li_idestado.HasValue ? (object)li_idestado.Value : DBNull.Value
            },
            new SqlParameter("@IDUSUARIO_SESION", SqlDbType.Int)
            {
                Value = li_idusuario_web.HasValue ? (object)li_idusuario_web.Value : DBNull.Value
            },
            new SqlParameter("@CENTRO", SqlDbType.Int)
            {
                Value = li_idcentro.HasValue ? (object)li_idcentro.Value : DBNull.Value
            }
        );
    }
    public DataSet mfGuardarPermiso()
    {
        return mfEjecutarSP("dbo.PU_GUARDAR_PERMISO",
            new SqlParameter("@IDPERMISO", SqlDbType.Int)
            {
                Value = li_idpermiso
            },
            new SqlParameter("@IDTIPOPERMISO", SqlDbType.Int)
            {
                Value = li_idtipopermiso
            },
            new SqlParameter("@IDUSUARIO", SqlDbType.Int)
            {
                Value = li_idusuario
            },
            new SqlParameter("@FECHA", SqlDbType.DateTime)
            {
                Value = ld_fecha.HasValue ? (object)ld_fecha.Value : DBNull.Value
            },
            new SqlParameter("@HINICIO", SqlDbType.DateTime)
            {
                Value = ld_hinicio.HasValue ? (object)ld_hinicio.Value : DBNull.Value
            },
            new SqlParameter("@HTERMINO", SqlDbType.DateTime)
            {
                Value = ld_htermino.HasValue ? (object)ld_htermino.Value : DBNull.Value
            }
        );
    }

    public DataSet mfGuardarDocumento()
    {
        return mfEjecutarSP( "dbo.PU_GUARDAR_PERMISO_DOC",
            new SqlParameter("@IDPERMISODOC", SqlDbType.Int)
            {
                Value = li_idpermisodoc
            },
            new SqlParameter("@IDPERMISO", SqlDbType.Int)
            {
                Value = li_idpermiso
            },
            new SqlParameter("@DOCUMENTO", SqlDbType.VarChar, -1)
            {
                Value = string.IsNullOrEmpty(ls_documento) ? (object)DBNull.Value : ls_documento
            },
            new SqlParameter("@IDTIPODOC", SqlDbType.Int)
            {
                Value = li_idtipodoc.HasValue ? (object)li_idtipodoc.Value : DBNull.Value
            },
            new SqlParameter("@DESCRIPCION", SqlDbType.VarChar, 100)
            {
                Value = string.IsNullOrWhiteSpace(ls_descripcion) ? (object)DBNull.Value : ls_descripcion
            },
            new SqlParameter("@TIPO", SqlDbType.VarChar, 10)
            {
                Value = string.IsNullOrWhiteSpace(ls_tipo) ? (object)DBNull.Value : ls_tipo
            }
        );
    }

    public DataSet mfBuscarDocumentos()
    {
        return mfEjecutarSP("dbo.PU_BUSCAR_PERMISO_DOC",
            new SqlParameter("@IDPERMISO", SqlDbType.Int)
            {
                Value = li_idpermiso
            }
        );
    }
    public DataSet mfValidarHorarioPermiso()
    {
        return mfEjecutarSP("dbo.PU_VALIDAR_HORARIO_PERMISO",
            new SqlParameter("@IDUSUARIO", SqlDbType.Int) { Value = li_idusuario },
            new SqlParameter("@FECHA_INI", SqlDbType.Date) { Value = ld_fecha_ini.HasValue ? (object)ld_fecha_ini.Value.Date : DBNull.Value },
            new SqlParameter("@FECHA_FIN", SqlDbType.Date) { Value = ld_fecha_fin.HasValue ? (object)ld_fecha_fin.Value.Date : DBNull.Value },
            new SqlParameter("@HINICIO", SqlDbType.Time) { Value = ld_hinicio.HasValue ? (object)ld_hinicio.Value.TimeOfDay : DBNull.Value },
            new SqlParameter("@HTERMINO", SqlDbType.Time) { Value = ld_htermino.HasValue ? (object)ld_htermino.Value.TimeOfDay : DBNull.Value }
        );
    }
}
