using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;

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
    public TimeSpan? li_hora_permiso_ini { get; set; }
    public TimeSpan? li_hora_permiso_fin { get; set; }
    public bool lb_es_parcial { get; set; }
    public string ls_jornada { get; set; }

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
            new SqlParameter("@FECHA_INI", SqlDbType.Date)
            {
                Value = ld_fecha_ini.HasValue ? (object)ld_fecha_ini.Value.Date : DBNull.Value
            },
            new SqlParameter("@FECHA_FIN", SqlDbType.Date)
            {
                Value = ld_fecha_fin.HasValue ? (object)ld_fecha_fin.Value.Date : DBNull.Value
            },
            new SqlParameter("@HINICIO", SqlDbType.DateTime)
            {
                Value = ld_hinicio.HasValue ? (object)ld_hinicio.Value : DBNull.Value
            },
            new SqlParameter("@HTERMINO", SqlDbType.DateTime)
            {
                Value = ld_htermino.HasValue ? (object)ld_htermino.Value : DBNull.Value
            },
            new SqlParameter("@DIAS", SqlDbType.Decimal)
            {
                Precision = 18,
                Scale = 4,
                Value = ld_dias.HasValue ? (object)ld_dias.Value : DBNull.Value
            },
            new SqlParameter("@JORNADA", SqlDbType.Char, 1)
            {
                Value = string.IsNullOrEmpty(ls_jornada) ? "C" : ls_jornada
            }
        );
    }

    public DataSet mfGuardarDocumento()
    {
        return mfEjecutarSP("dbo.PU_GUARDAR_PERMISO_DOC",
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
            new SqlParameter("@TIPO", SqlDbType.VarChar, 100)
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
            },
            new SqlParameter("@IDPERMISODOC", SqlDbType.Int)
            {
                Value = li_idpermisodoc > 0
                    ? (object)li_idpermisodoc : DBNull.Value
            }
        );
    }

    public DataSet mfValidarHorarioPermiso()
    {
        return mfEjecutarSP("dbo.PU_VALIDAR_HORARIO_PERMISO",
            new SqlParameter("@IDUSUARIO", SqlDbType.Int)
            {
                Value = li_idusuario
            },
            new SqlParameter("@IDTIPOPERMISO", SqlDbType.Int)
            {
                Value = li_idtipopermiso
            },
            new SqlParameter("@FECHA_INI", SqlDbType.Date)
            {
                Value = ld_fecha_ini.HasValue ? (object)ld_fecha_ini.Value.Date : DBNull.Value
            },
            new SqlParameter("@FECHA_FIN", SqlDbType.Date)
            {
                Value = ld_fecha_fin.HasValue ? (object)ld_fecha_fin.Value.Date : DBNull.Value
            },
            new SqlParameter("@ES_PARCIAL", SqlDbType.Bit)
            {
                Value = lb_es_parcial
            },
            new SqlParameter("@JORNADA", SqlDbType.Char, 1)
            {
                Value = string.IsNullOrWhiteSpace(ls_jornada) ? "C" : ls_jornada
            },
            new SqlParameter("@IDPERMISO", SqlDbType.Int)
            {
                Value = li_idpermiso > 0 ? (object)li_idpermiso : DBNull.Value
            },
            new SqlParameter("@HORA_PERMISO_INI", SqlDbType.Time)
            {
                Value = li_hora_permiso_ini.HasValue ? (object)li_hora_permiso_ini.Value : DBNull.Value
            },
            new SqlParameter("@HORA_PERMISO_FIN", SqlDbType.Time)
            {
                Value = li_hora_permiso_fin.HasValue ? (object)li_hora_permiso_fin.Value : DBNull.Value
            }
        );
    }


    public DataSet mfAnularPermisos()
    {
        return mfEjecutarSP("dbo.PU_ANULAR_PERMISO",
            new SqlParameter("@IDPERMISO", SqlDbType.Int)
            {
                Value = li_idpermiso
            },
            new SqlParameter("@IDUSUARIO_SESION", SqlDbType.Int)
            {
                Value = li_idusuario_web
            }
        );
    }
    #region Carga Permisos Excel
    public void ValidarFilaPermisoExcel(DataRow fila)
    {
        SqlConnection cn = null;

        try
        {
            int idUsuario = Convert.ToInt32(fila["IDUSUARIO"]);
            int idTipoPermiso = Convert.ToInt32(fila["IDTIPOPERMISO"]);

            DateTime fechaIni = Convert.ToDateTime(fila["FECHA_INI_VALIDADA"]);
            DateTime fechaFin = Convert.ToDateTime(fila["FECHA_FIN_VALIDADA"]);

            bool esParcial = idTipoPermiso == 3 && fila["DIAS_VALIDOS"] != DBNull.Value && Convert.ToDecimal(fila["DIAS_VALIDOS"]) == 0.5m;

            string jornada = Convert.ToString(fila["JORNADA_PERMISO"]).Trim();
            // Todos los permisos se consideran jornada completa, excepto los administrativos de medio día.
            if (!esParcial)
            {
                jornada = "C";
                fila["JORNADA_PERMISO"] = "C";
            }


            fila["HINICIO_VALIDADO"] = DBNull.Value;
            fila["HTERMINO_VALIDADO"] = DBNull.Value;

            if (esParcial && jornada != "M" && jornada != "T")
            {
                fila["ESTADO_VALIDACION"] = "PENDIENTE JORNADA";
                fila["OBSERVACION"] = "Debe seleccionar jornada mañana o tarde.";
                return;
            }

            cn = bd.fnGetConnRH();

            using (SqlCommand cmd = new SqlCommand("dbo.PU_VALIDAR_PERMISO_EXCEL", cn))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@IDUSUARIO", SqlDbType.Int).Value = idUsuario;
                cmd.Parameters.Add("@IDTIPOPERMISO", SqlDbType.Int).Value = idTipoPermiso;
                cmd.Parameters.Add("@FECHA_INI", SqlDbType.Date).Value = fechaIni.Date;
                cmd.Parameters.Add("@FECHA_FIN", SqlDbType.Date).Value = fechaFin.Date;
                cmd.Parameters.Add("@ES_PARCIAL", SqlDbType.Bit).Value = esParcial;
                cmd.Parameters.Add("@JORNADA", SqlDbType.Char, 1).Value = esParcial ? (object)jornada : DBNull.Value;

                DataSet ds = new DataSet();

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(ds);
                }

                if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                {
                    fila["ESTADO_VALIDACION"] = "ERROR";
                    fila["OBSERVACION"] = "El procedimiento no devolvió resultados.";
                    return;
                }

                DataRow resultado = ds.Tables[0].Rows[0];
                bool valido = Convert.ToBoolean(resultado["VALIDO"]);

                if (!valido)
                {
                    fila["DIAS_VALIDOS"] = 0;
                    fila["ESTADO_VALIDACION"] = "ERROR";
                    fila["OBSERVACION"] = resultado["MENSAJE"].ToString();
                    return;
                }

                fila["DIAS_VALIDOS"] = resultado["DIAS_PERMISO"];
                fila["ESTADO_VALIDACION"] = "VALIDADO";
                fila["OBSERVACION"] = resultado["MENSAJE"].ToString();

                // Recuperar horario de permisos administrativos parciales
                if (esParcial)
                {
                    if (ds.Tables.Count < 2 || ds.Tables[1].Rows.Count != 1)
                    {
                        fila["ESTADO_VALIDACION"] = "ERROR";
                        fila["OBSERVACION"] = "No fue posible recuperar el horario de la jornada.";
                        return;
                    }

                    DataRow detalle = ds.Tables[1].Rows[0];

                    if (!Convert.ToBoolean(detalle["VALIDO"]) || detalle["HORA_PERMISO_INI"] == DBNull.Value || detalle["HORA_PERMISO_FIN"] == DBNull.Value)
                    {
                        fila["ESTADO_VALIDACION"] = "ERROR";
                        fila["OBSERVACION"] = detalle["MENSAJE"].ToString();
                        return;
                    }

                    TimeSpan horaInicio = (TimeSpan)detalle["HORA_PERMISO_INI"];
                    TimeSpan horaTermino = (TimeSpan)detalle["HORA_PERMISO_FIN"];
                    fila["HINICIO_VALIDADO"] = fechaIni.Date.Add(horaInicio);
                    fila["HTERMINO_VALIDADO"] = fechaIni.Date.Add(horaTermino);
                }
            }
        }
        catch (Exception ex)
        {
            fila["ESTADO_VALIDACION"] = "ERROR";
            fila["OBSERVACION"] = "Error al validar permiso: " + ex.Message;
        }
        finally
        {
            if (cn != null && cn.State != ConnectionState.Closed)
                cn.Close();
        }
    }
    public DataSet mfGuardarPermisoExcel()
    {
        return mfEjecutarSP("dbo.PU_GUARDAR_PERMISOS_EXCEL",
            new SqlParameter("@IDTIPOPERMISO", SqlDbType.Int)
            {
                Value = li_idtipopermiso
            },
            new SqlParameter("@IDUSUARIO", SqlDbType.Int)
            {
                Value = li_idusuario
            },
            new SqlParameter("@FECHA_INI", SqlDbType.Date)
            {
                Value = ld_fecha_ini.Value.Date
            },
            new SqlParameter("@FECHA_FIN", SqlDbType.Date)
            {
                Value = ld_fecha_fin.Value.Date
            },
            new SqlParameter("@HINICIO", SqlDbType.DateTime)
            {
                Value = ld_hinicio.HasValue
                    ? (object)ld_hinicio.Value : DBNull.Value
            },
            new SqlParameter("@HTERMINO", SqlDbType.DateTime)
            {
                Value = ld_htermino.HasValue
                    ? (object)ld_htermino.Value : DBNull.Value
            },
            new SqlParameter("@DIAS", SqlDbType.Decimal)
            {
                Precision = 18,
                Scale = 1,
                Value = ld_dias.Value
            },
            new SqlParameter("@JORNADA", SqlDbType.Char, 1)
            {
                Value = ls_jornada
            }
        );
    }
    #endregion
}
