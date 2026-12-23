using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class contenido_GestionRRHH_GestionMarcaciones : System.Web.UI.Page
{
    Mensaje mens = new Mensaje();
    ClassTrabajadores usr = new ClassTrabajadores();
    ClassTurnos tur = new ClassTurnos();
    ClassHorarios hor = new ClassHorarios();
    ClassReloj rlj = new ClassReloj();
    ClassFeriado fer = new ClassFeriado();
    ClassExcelExportar excel = new ClassExcelExportar();
    ClassPDF pdf = new ClassPDF();
    private HashSet<DateTime> feriados = new HashSet<DateTime>();
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            CargarMeses();
            CargarAnios();
            CargarCentrosAdmin();
        }
    }
    #region General
    private void CargarMeses()
    {
        DataSet ds = tur.mfGenerarMeses();
        ddlMes.DataSource = ds.Tables[0];
        ddlMes.DataTextField = "MES";
        ddlMes.DataValueField = "IDMES";
        ddlMes.DataBind();
        ddlMes.SelectedValue = DateTime.Now.Month.ToString();
    }

    private void CargarAnios()
    {
        ddlAnio.Items.Clear();
        DataSet ds = tur.mfGenerarAnios();
        ddlAnio.DataSource = ds.Tables[0];
        ddlAnio.DataTextField = "ANIO";
        ddlAnio.DataValueField = "ID";
        ddlAnio.DataBind();
        ddlAnio.SelectedValue = DateTime.Now.Year.ToString();
    }
    private void CargarFeriados()
    {
        fer.ls_anio = ddlAnio.SelectedValue;
        DataSet ds = fer.mfBuscar();
        feriados.Clear();
        if (ds == null || ds.Tables.Count == 0) return;
        foreach (DataRow dr in ds.Tables[0].Rows)
        {
            DateTime fechaVal;
            if (DateTime.TryParse(dr["FECHA"].ToString(), out fechaVal))
                feriados.Add(fechaVal.Date);
        }
    }
    private void CargarCentrosAdmin()
    {
        usr.ls_iduser = Session["user"].ToString();
        DataSet ds = usr.mfBuscarCentrosAdmin();

        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            return;

        ddlCentro.DataSource = ds;
        ddlCentro.DataTextField = "DESCRIPCION";
        ddlCentro.DataValueField = "CODUNIOP";
        ddlCentro.DataBind();
        ddlCentro.Items.Insert(0, new ListItem("-- Seleccione centro / unidad --", "0"));
    }

    protected void ddlCentro_SelectedIndexChanged(object sender, EventArgs e)
    {
        CargarTrabajadoresMarcas();
    }
    protected void btnVolver_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/contenido/frmblksiab.aspx");
    }
    protected void ddlMes_SelectedIndexChanged(object sender, EventArgs e)
    {
        CargarTrabajadoresMarcas();
    }

    protected void ddlAnio_SelectedIndexChanged(object sender, EventArgs e)
    {
        CargarTrabajadoresMarcas();
    }
    #endregion

    #region cargar Marcas total
    private void CargarTrabajadoresMarcas()
    {
        rlj.ls_mes = this.ddlMes.SelectedValue;
        rlj.ls_anio = this.ddlAnio.SelectedValue;
        rlj.ls_nombre = this.txtBuscarTrab.Text.Trim();
        rlj.ls_unidad = this.ddlCentro.SelectedValue;
        // Validar que se haya seleccionado un centro
        if (string.IsNullOrEmpty(ddlCentro.SelectedValue) || ddlCentro.SelectedValue == "0")
        {
            mens.mensaje(Page, "Debe seleccionar un centro antes de buscar las marcaciones.");
            return;
        }
        DataSet ds = rlj.mfBuscarTrabajadoresMarcas();
        if (ds != null && ds.Tables.Count > 0)
        {
            DataView dv = ds.Tables[0].DefaultView;
            dv.Sort = OrdenTrabajadores;
            dgTrabajadores.DataSource = dv;
            dgTrabajadores.DataBind();
            lblTotalTrab.Text = ds.Tables[0].Rows.Count.ToString();
            divDetalleMarcas.Visible = false;
        }
        else
        {
            dgTrabajadores.DataSource = null;
            dgTrabajadores.DataBind();
            divDetalleMarcas.Visible = false;
        }
    }
    private string OrdenTrabajadores
    {
        get
        {
            return ViewState["OrdenTrabajadores"] == null
                ? "NOMBRE ASC" :
                ViewState["OrdenTrabajadores"].ToString();
        }
        set
        {
            ViewState["OrdenTrabajadores"] = value;
        }
    }
    protected void dgTrabajadores_Sorting(object sender, GridViewSortEventArgs e)
    {
        string ordenActual = OrdenTrabajadores;
        string campoActual = ordenActual.Split(' ')[0];
        string direccionActual = ordenActual.Split(' ')[1];
        if (campoActual == e.SortExpression)
        {
            direccionActual = direccionActual == "ASC" ? "DESC" : "ASC";
        }
        else
        {
            direccionActual = "ASC";
        }
        OrdenTrabajadores = e.SortExpression + " " + direccionActual;
        CargarTrabajadoresMarcas();
    }
    protected void btnBuscarMarcas_Click(object sender, EventArgs e)
    {
        CargarTrabajadoresMarcas();
    }
    protected void dgTrabajadores_SelectedIndexChanged(object sender, EventArgs e)
    {
        CargarMarcasTrabajador();
        CargarCentrosMarca();

        string script =
            "var detalle = document.getElementById('" + divDetalleMarcas.ClientID + "');" +
            "if (detalle) {" +
            "  var y = detalle.getBoundingClientRect().top + window.pageYOffset - 12;" +
            "  window.scrollTo({ top: y, behavior: 'smooth' });" +
            "}";

        ScriptManager.RegisterStartupScript(this, GetType(), "scrollDetalleMarcas", script, true);
    }
    protected void dgTrabajadores_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        dgTrabajadores.PageIndex = e.NewPageIndex;
        CargarTrabajadoresMarcas();
    }
    #endregion

    #region grid detalle por trabajador
    private void CargarCentrosMarca()
    {
        string iduser = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        if (iduser.StartsWith("U:"))
        {
            rlj.ls_iduser = iduser.Substring(2);
            DataSet ds = rlj.mfBuscarRelojesUsuario();

            ddlCentroMarca.DataSource = ds;
            ddlCentroMarca.DataTextField = "CENTRO";
            ddlCentroMarca.DataValueField = "IDUSRELOJ";
            ddlCentroMarca.DataBind();
            ddlCentroMarca.Items.Insert(0, new ListItem("-- Seleccione centro --", ""));
        }
    }
    protected void ddlCentroMarca_SelectedIndexChanged(object sender, EventArgs e)
    {
        hdIdUserReloj.Value = "";
        //hdIdUsrRelojCod.Value = "";
        hdIdReloj.Value = "";

        if (ddlCentroMarca.SelectedValue == "") return;

        rlj.ls_iduserreloj = ddlCentroMarca.SelectedValue;
        DataSet ds = rlj.mfBuscarUsrReloj();

        if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
        {
            DataRow r = ds.Tables[0].Rows[0];

            hdIdUserReloj.Value = r["IDUSRELOJ"].ToString();
            //hdIdUsrRelojCod.Value = r["IDUSRRELOJ"].ToString();
            hdIdReloj.Value = r["IDRELOJ"].ToString();
        }
    }

    private void CargarMarcasTrabajador()
    {
        string idSeleccion = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        //string idReloj =dgTrabajadores.SelectedDataKey.Values["IDRELOJ"].ToString();
        rlj.ls_mes = ddlMes.SelectedValue;
        rlj.ls_anio = ddlAnio.SelectedValue;
        rlj.ls_iduser = "";
        rlj.ls_iduserreloj = "";
        //rlj.ls_idreloj = idReloj;
        CargarFeriados();
        if (idSeleccion.StartsWith("U:"))
        {
            rlj.ls_iduser = idSeleccion.Substring(2);
            lblTituloMarcas.Text = dgTrabajadores.SelectedRow.Cells[0].Text + " (" + dgTrabajadores.SelectedRow.Cells[2].Text + ")";
        }
        else if (idSeleccion.StartsWith("R:"))
        {
            rlj.ls_iduserreloj = idSeleccion.Substring(2);
            lblTituloMarcas.Text = idSeleccion.Substring(2) + " (Sin identificación RRHH)";
        }
        DataSet ds = rlj.mfBuscarMarcasTrabajador();
        dgMarcas.DataSource = ds;
        dgMarcas.DataBind();
        lblTotalMarcas.Text = ds.Tables[0].Rows.Count.ToString() + " resultado(s)";
        divDetalleMarcas.Visible = true;
        int ok = 0, entradaRep = 0, salidaRep = 0, faltantes = 0, revisar = 0;
        foreach (DataRow r in ds.Tables[0].Rows)
        {
            string e = r["ESTADO"].ToString();
            if (e == "OK")
                ok++;
            else if
                (e == "ENTRADA REPETIDA") entradaRep++;
            else if
                (e == "SALIDA REPETIDA") salidaRep++;
            else if
                (e.Contains("FALTANTE")) faltantes++;
            else
                revisar++;
        }

        lblResumenMarcas.Text =
            "<span>Resumen Marcas: OK: " + ok + ",</span> &nbsp; " +
            "<span>Repetidas: " + (entradaRep + salidaRep) + ",</span> &nbsp; " +
            "<span>Faltantes: " + faltantes + ",</span> &nbsp; " +
            "<span>Para Revisar: " + revisar + ",</span> &nbsp;" +
            "<span>Total: " + (ok + revisar + faltantes + entradaRep + salidaRep) + "</span>";
    }
    protected void dgMarcas_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        string estado = DataBinder.Eval(e.Row.DataItem, "ESTADO").ToString();

        if (estado == "OK")
            e.Row.Cells[5].CssClass = "marca-ok";
        else if (estado.Contains("FALTANTE"))
            e.Row.Cells[5].CssClass = "marca-alerta";
        else if (estado.Contains("REPETIDA"))
            e.Row.Cells[5].CssClass = "marca-warning";

        string id = dgMarcas.DataKeys[e.Row.RowIndex].Values["IDMARCACION"].ToString();

        if (Convert.ToString(ViewState["MarcaDestacada"]) == id)
            e.Row.CssClass = "fila-marca-seleccionada";

        DateTime fechaVal;
        if (!DateTime.TryParse(DataBinder.Eval(e.Row.DataItem, "F_H_MARCA").ToString(), out fechaVal))
            return;

        if (fechaVal.DayOfWeek == DayOfWeek.Sunday || feriados.Contains(fechaVal.Date))
        {
            e.Row.CssClass = "calendario-feriado";
            e.Row.ToolTip = "Festivo";
        }
    }
    protected void dgMarcas_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        GridViewRow row = (GridViewRow)((Control)e.CommandSource).NamingContainer;
        DataKey key = dgMarcas.DataKeys[row.RowIndex];

        string id = e.CommandArgument.ToString();
        string idUserReloj = key.Values["CODIGO_EMP_RELOJ"].ToString();
        string idReloj = key.Values["IDRELOJ"].ToString();
        ViewState["MarcaDestacada"] = id;

        if (e.CommandName == "EditarMarca")
            mfEditarMarca(id, idUserReloj);
        else if (e.CommandName == "EliminarMarca")
            mfAnularMarca(id);
        else if (e.CommandName == "InsertarMarca")
            mfInsertarMarca(e.CommandArgument.ToString(), idUserReloj, idReloj);
        else if (e.CommandName == "DescargaDoc")
        {
            long idMarcacion = Convert.ToInt64(e.CommandArgument);
            DataSet dsDoc = rlj.mfBuscarDocumentoMarca(idMarcacion);
            if (dsDoc == null || dsDoc.Tables.Count == 0 ||
                dsDoc.Tables[0].Rows.Count == 0)
            {
                mens.mensaje(Page, "No se encontró el documento de respaldo.");
                return;
            }
            DataRow fila = dsDoc.Tables[0].Rows[0];
            try
            {
                string base64 = Convert.ToString(fila["DOCUMENTO"]);
                string nombre = Convert.ToString(fila["DESCRIPCION"]);
                string tipo = Convert.ToString(fila["TIPO"]);
                byte[] archivo = Convert.FromBase64String(base64);
                nombre = System.IO.Path.GetFileName(nombre);
                string contentType = "application/octet-stream";
                switch (tipo.ToLowerInvariant())
                {
                    case ".pdf":
                        contentType = "application/pdf";
                        break;
                    case ".jpg":
                        contentType = "image/jpeg";
                        break;
                    case ".doc":
                        contentType = "application/msword";
                        break;
                    case ".docx":
                        contentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                        break;
                    case ".xls":
                        contentType = "application/vnd.ms-excel";
                        break;
                    case ".xlsx":
                        contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                        break;
                }
                Response.Clear();
                Response.ContentType = contentType;
                Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombre.Replace("\"", "") + "\"");
                Response.BinaryWrite(archivo);
                Response.Flush();
                HttpContext.Current.ApplicationInstance.CompleteRequest();
                return;
            }
            catch (FormatException)
            {
                mens.mensaje(Page, "El documento almacenado no tiene un formato válido.");
                return;
            }
        }
    }
    private void mfEditarMarca(string id, string idUserReloj)
    {
        string iduser = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        if (!iduser.StartsWith("U:"))
        {
            mens.mensaje(Page, "El Trabajador no está registrado en sistema WEB RR.HH, no se puede continuar...");
            return;
        }
        rlj.ls_idmarca = id;
        DataSet ds = rlj.mfBuscarMarca();

        if (ds != null && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
        {
            DataRow r = ds.Tables[0].Rows[0];
            hdIdMarcacion.Value = id;
            DateTime f = Convert.ToDateTime(r["F_H_MARCA"]);
            txtFechaMarca.Text = f.ToString("dd/MM/yyyy");
            txtHoraMarca.Text = f.ToString("HH:mm:ss");
            ddlTipoMarca.SelectedValue = r["TIPO_MARCA"].ToString();
            //ddlCentroMarca.SelectedValue = r["CENTRO"].ToString();
            txtObsMarca.Text = r["OBSERVACIONES"].ToString();
            //hdIdUserReloj.Value = idUserReloj;
            CargarCentrosMarca();
            if (idUserReloj != "")
                SeleccionarCentroMarca(idUserReloj);

            lblTituloMarca.Text = "Editar Marcación:";
            pnlEditarMarca.Style["display"] = "flex";
        }
    }
    protected void btnCancelarMarca_Click(object sender, EventArgs e)
    {
        txtFechaMarca.Enabled = false;
        hdTipoAgrega.Value = "0";
        pnlEditarMarca.Style["display"] = "none";
    }
    protected void btnGuardarMarca_Click(object sender, EventArgs e)
    {
        rlj.ls_idmarca = hdIdMarcacion.Value;
        rlj.ls_fecha = txtFechaMarca.Text;
        rlj.ls_hora = txtHoraMarca.Text;
        rlj.ls_tipo = ddlTipoMarca.SelectedValue;
        rlj.ls_obs = txtObsMarca.Text.Trim();
        rlj.ls_iduserreloj = hdIdUserReloj.Value;
        rlj.ls_idreloj = hdIdReloj.Value;
        rlj.ls_iduserweb = Session["user"].ToString();
        string iduser = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        long idmarcacion;
        DateTime fechaVal;

        if (!DateTime.TryParseExact(txtFechaMarca.Text, "dd/MM/yyyy", null, DateTimeStyles.None, out fechaVal))
        {
            mens.mensaje(Page, "La fecha ingresada no es válida.");
            return;
        }
        DateTime horaVal;

        if (!DateTime.TryParseExact(txtHoraMarca.Text, "HH:mm:ss", null, DateTimeStyles.None, out horaVal))
        {
            mens.mensaje(Page, "La hora ingresada no es válida.");
            return;
        }

        if (fechaVal.Month != int.Parse(ddlMes.SelectedValue) || fechaVal.Year != int.Parse(ddlAnio.SelectedValue))
        {
            mens.mensaje(Page, "La fecha debe pertenecer al período seleccionado: (" + ddlMes.SelectedValue + "/" + ddlAnio.SelectedValue + ")");
            return;
        }

        if (hdIdMarcacion.Value == "" && hdTipoAgrega.Value == "1")
        {
            if (iduser.StartsWith("U:"))
            {
                rlj.ls_iduser = iduser.Substring(2);
                if (rlj.mfExisteMarca())
                {
                    mens.mensaje(Page, "El trabajador ya tiene marcas registradas para este día. Para agregar una marca, utilice la opción correspondiente desde el detalle.");
                    return;
                }
            }
            if (hdIdUserReloj.Value == "" || hdIdReloj.Value == "")
            {
                mens.mensaje(Page, "No fue posible obtener la información del reloj seleccionado.");
                return;
            }
        }
        if (ddlCentroMarca.SelectedValue == "")
        {
            mens.mensaje(Page, "Debe seleccionar un centro para la marca.");
            return;
        }

        if (rlj.ls_obs == "")
        {
            rlj.ls_obs = "Marca Modificada Por Analista";
        }

        if (hdIdMarcacion.Value != "")
        {
            rlj.mfActualizarMarca();
            idmarcacion = Convert.ToInt64(hdIdMarcacion.Value);
        }
        else
        {
            idmarcacion = rlj.mfInsertarMarca();
        }

        //archivos a cargar - JVV - 26/10/2026
        string archBase64 = null;
        string nomArch = null;
        string tipoArch = null;

        if (fuRespaldoMarca.HasFile)
        {
            string extension = System.IO.Path.GetExtension(fuRespaldoMarca.FileName).ToLowerInvariant();//validar archivos permitidos
            string[] extensionesPermitidas = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg" };

            if (Array.IndexOf(extensionesPermitidas, extension) < 0)
            {
                mens.mensaje(Page, "Solo se permiten documentos PDF, Word, Excel e Imágenes JPG.");
                return;
            }
            if (fuRespaldoMarca.PostedFile.ContentLength > 5 * 1024 * 1024)// Validar tamaño máximo: 5 MB
            {
                mens.mensaje(Page, "El archivo no puede superar los 5 MB.");
                return;
            }

            byte[] bytesArchivo = fuRespaldoMarca.FileBytes;

            archBase64 = Convert.ToBase64String(bytesArchivo);
            nomArch = System.IO.Path.GetFileName(fuRespaldoMarca.FileName);
            tipoArch = System.IO.Path.GetExtension(fuRespaldoMarca.FileName).ToLowerInvariant();
        }
        if (fuRespaldoMarca.HasFile)
        {
            string mensajeError;
            bool docEst = rlj.mfGuardaArchMarca(idmarcacion, archBase64, nomArch, tipoArch, out mensajeError);
            if (!docEst)
            {
                mens.mensaje(Page, mensajeError);
                return;
            }
        }
        txtFechaMarca.Enabled = false;
        hdTipoAgrega.Value = "0";
        pnlEditarMarca.Style["display"] = "none";
        CargarTrabajadoresMarcas();
        CargarMarcasTrabajador();
    }
    private void mfAnularMarca(string id)
    {
        string iduser = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        if (!iduser.StartsWith("U:"))
        {
            mens.mensaje(Page, "El Trabajador no está registrado en sistema WEB RR.HH, no se puede continuar...");
            return;
        }
        rlj.ls_idmarca = id;
        rlj.ls_iduserweb = Session["user"].ToString();
        rlj.mfAnularMarca();
        CargarTrabajadoresMarcas();
        CargarMarcasTrabajador();
    }
    private void mfInsertarMarca(string datos, string idUserReloj, string idReloj)
    {
        string iduser = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        if (!iduser.StartsWith("U:"))
        {
            mens.mensaje(Page, "El Trabajador no está registrado en sistema WEB RR.HH, no se puede continuar...");
            return;
        }
        string[] p = datos.Split('|');

        DateTime fecha = Convert.ToDateTime(p[0]);
        txtFechaMarca.Text = fecha.ToString("dd/MM/yyyy");
        txtFechaMarca.Enabled = false;
        txtHoraMarca.Text = "";
        ddlTipoMarca.SelectedValue = p[1] == "ENTRADA FALTANTE" ? "0" : "1";//si falta entrada , dejarla precargada
        txtObsMarca.Text = "Marca agregada por regularización RRHH";
        //ddlCentroMarca.SelectedValue = "";
        hdIdMarcacion.Value = "";
        hdIdUserReloj.Value = idUserReloj;
        hdIdReloj.Value = idReloj;

        CargarCentrosMarca();
        if (idUserReloj != "")
            SeleccionarCentroMarca(idUserReloj);

        lblTituloMarca.Text = "Agregar Marcación:";
        pnlEditarMarca.Style["display"] = "flex";
    }
    protected void btnNuevaMarca_Click(object sender, EventArgs e)
    {
        string iduser = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        if (!iduser.StartsWith("U:"))
        {
            mens.mensaje(Page, "El Trabajador no está registrado en sistema WEB RR.HH, no se puede continuar...");
            return;
        }
        DateTime fechaInicio = new DateTime(int.Parse(ddlAnio.SelectedValue), int.Parse(ddlMes.SelectedValue), 1);
        DateTime fechaFin = fechaInicio.AddMonths(1).AddDays(-1);

        txtFechaMarca.Text = "";
        calFechaMarca.StartDate = fechaInicio;
        calFechaMarca.EndDate = fechaFin;
        txtFechaMarca.Enabled = true;

        hdIdMarcacion.Value = "";
        lblTituloMarca.Text = "Agregar Nueva Marca:";
        txtHoraMarca.Text = "";
        ddlTipoMarca.SelectedValue = "0";
        txtObsMarca.Text = "Marca agregada por regularización RRHH";
        CargarCentrosMarca();
        hdTipoAgrega.Value = "1";
        pnlEditarMarca.Style["display"] = "flex";
    }
    private void SeleccionarCentroMarca(string idUsrReloj)
    {
        for (int i = 0; i < ddlCentroMarca.Items.Count; i++)
        {
            if (ddlCentroMarca.Items[i].Value == idUsrReloj)
            {
                ddlCentroMarca.SelectedIndex = i;
                ddlCentroMarca_SelectedIndexChanged(ddlCentroMarca, EventArgs.Empty);
                break;
            }
        }
    }
    #endregion

    #region panel calculo horas
    protected void btnMostrarCalculoHoras_Click(object sender, EventArgs e)
    {
        limpiaPanelCalc();
        divDetalleMarcas.Visible = true;
        pnlCalculoHoras.Style["display"] = "flex";
        lblTituloCalculoHoras.Text = lblTituloMarcas.Text;
    }
    protected void btnCalcularHoras_Click(object sender, EventArgs e)
    {
        mfCargarCalculoHoras();
    }
    protected void btnVolverMarcas_Click(object sender, EventArgs e)
    {
        pnlCalculoHoras.Style["display"] = "none";
    }
    private void mfCargarCalculoHoras()
    {
        limpiaPanelCalc();
        try
        {
            string iduser = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
            if (!iduser.StartsWith("U:"))
            {
                mens.mensaje(Page, "El Trabajador no está registrado en sistema WEB RR.HH, no se puede continuar...");
                return;
            }
            CargarFeriados();
            rlj.ls_rut = usr.mfDevuelveRut(iduser.Substring(2));
            rlj.ls_mes = ddlMes.SelectedValue;
            rlj.ls_anio = ddlAnio.SelectedValue;

            DataSet ds = rlj.mfCalcularHorasTrabajador();

            if (ds.Tables.Count >= 2)
            {
                // Durante el despliegue, mantener la grilla operativa con la versión previa de SQL.
                ReporteHoras.PrepararDetalle(ds.Tables[0]);
                bool incluyeSalida = ds.Tables[0].Columns.Contains("ESTADO_SALIDA");
                foreach (DataControlField columna in dgCalculoHoras.Columns)
                {
                    BoundField campo = columna as BoundField;
                    if (campo != null) campo.Visible = ds.Tables[0].Columns.Contains(campo.DataField);
                }
                dgCalculoHoras.DataSource = ds.Tables[0];
                dgCalculoHoras.DataBind();

                // Resumen mensual
                if (ds.Tables[1].Rows.Count > 0)
                {
                    DataRow fila = ds.Tables[1].Rows[0];

                    lblHorasTrabajadas.Text = fila["TOTAL_HORAS_TRABAJADAS_TEXTO"].ToString();
                    lblAtrasos.Text = fila["TOTAL_HORAS_ATRASO_TEXTO"].ToString();
                    lblAtrasosColacion.Text = fila["TOTAL_HORAS_ATRASO_COLACION_TEXTO"].ToString();
                    lblSalidaAnticipada.Text = incluyeSalida ? fila["TOTAL_HORAS_SALIDA_ANTICIPADA_TEXTO"].ToString() : "—";
                    lblDiasSalidaAnticipada.Text = incluyeSalida ? fila["TOTAL_DIAS_SALIDA_ANTICIPADA"].ToString() : "—";
                    lblAtrasosTotal.Text = fila["TOTAL_HORAS_ATRASO_CONSOLIDADO_TEXTO"].ToString();
                    lblDiasAtrasoColacion.Text = fila["TOTAL_DIAS_ATRASO_COLACION"].ToString();
                    string revisar = "ESTADO_COLACION = 'Revisar'";
                    if (incluyeSalida) revisar += " OR ESTADO_SALIDA = 'Revisar'";
                    lblRevisarColacion.Text = ds.Tables[0].Select(revisar).Length.ToString();
                    lblExtrasDiurnas.Text = fila["TOTAL_HORAS_EXTRAS_DIURNAS_TEXTO"].ToString();
                    lblExtrasFestivas.Text = fila["TOTAL_HORAS_EXTRAS_FESTIVAS_TEXTO"].ToString();
                    lblInasistencias.Text = ReporteHoras.Dias(fila["TOTAL_INASISTENCIAS"]);
                    lblInasistencias.ToolTip = ReporteHoras.DiasExactos(fila["TOTAL_INASISTENCIAS"]) + " días";
                    lblHorasInasistencia.Text = fila.Table.Columns.Contains("TOTAL_HORAS_INASISTENCIA_TEXTO") ? fila["TOTAL_HORAS_INASISTENCIA_TEXTO"].ToString() : "—";
                    lblDiasTrabajados.Text = fila["TOTAL_DIAS_TRABAJADOS"].ToString();
                }
                CargarPermisosHoras(ds);
                CargarAuditoriaHoras(ds);
                pnlCalculoHoras.Visible = true;
                btnExportarCalcExcel.Visible = true;
                btnExportarPDFHoras.Visible = true;
                lblTituloCalculoHoras.Text = lblTituloMarcas.Text;
                lblEstadoCalculo.Text = incluyeSalida ? "Cálculo generado correctamente." : "El procedimiento instalado todavía no incluye las salidas anticipadas.";
            }
            else
            {
                lblEstadoCalculo.Text = "No se recibieron resultados del cálculo.";
            }
        }
        catch (Exception ex)
        {
            lblEstadoCalculo.Text = "Error al calcular las horas: " + ex.Message;
        }
    }
    private void CargarAuditoriaHoras(DataSet calculo)
    {
        if (!ReporteHoras.IncluyeAuditoria(calculo)) return;

        DataRow mes = calculo.Tables[1].Rows[0];
        indicadorExcesoPermiso.Visible = indicadorDiasExceso.Visible = true;
        lblExcesoPermiso.Text = mes["TOTAL_HORAS_EXCESO_PERMISO_TEXTO"].ToString();
        lblDiasExcesoPermiso.Text = mes["TOTAL_DIAS_EXCESO_PERMISO"].ToString();

        DataTable resumen = ReporteHoras.ResumenAuditoria(calculo);
        rptResumenAuditoria.DataSource = resumen.Columns.Cast<DataColumn>()
            .Select(c => new { Titulo = c.Caption, Valor = resumen.Rows[0][c] });
        rptResumenAuditoria.DataBind();

        DataTable movimientos = ReporteHoras.Auditoria(calculo);
        int cantidad = movimientos.Rows.Count;
        pnlMovimientosHoras.Visible = cantidad > 0;
        lblSinMovimientos.Visible = cantidad == 0;
        lblConteoAuditoria.Text = cantidad + " de " + cantidad + " movimientos";
        dgAuditoriaHoras.DataSource = movimientos;
        dgAuditoriaHoras.DataBind();
        pnlAuditoriaHoras.Visible = true;
    }

    protected void dgAuditoriaHoras_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;
        DataRowView movimiento = (DataRowView)e.Row.DataItem;
        e.Row.Attributes["data-concepto"] = movimiento["AUD_CONCEPTO"].ToString();
        if (movimiento["AUD_ESTADO"].ToString().StartsWith("Revisar", StringComparison.OrdinalIgnoreCase))
            e.Row.CssClass = "permiso-pendiente";
        if (Convert.ToInt32(movimiento["AUD_EXCESO"]) > 0)
            e.Row.CssClass = (e.Row.CssClass + " con-exceso").Trim();
    }

    private void CargarPermisosHoras(DataSet calculo)
    {
        if (!ReporteHoras.IncluyePermisos(calculo)) return;

        DataRow resumen = calculo.Tables[1].Rows[0];
        lblDiasPermisoCompleto.Text = resumen["TOTAL_DIAS_PERMISO_COMPLETO"].ToString();
        lblMediosDiasPermiso.Text = resumen.Table.Columns.Contains("TOTAL_DIAS_PERMISO_MEDIO") ? resumen["TOTAL_DIAS_PERMISO_MEDIO"].ToString() : "—";
        lblDiasJustificados.Text = ReporteHoras.Dias(resumen["TOTAL_DIAS_JUSTIFICADOS"]);
        lblHorasPermiso.Text = resumen["TOTAL_HORAS_PERMISO_TEXTO"].ToString();
        lblPermisosRevisar.Text = resumen["TOTAL_DIAS_PERMISO_REVISAR"].ToString();
        lblPermisosRevisar.CssClass = Convert.ToInt32(resumen["TOTAL_DIAS_PERMISO_REVISAR"]) > 0 ? "permiso-pendiente" : "";

        DataTable permisos = ReporteHoras.PermisosPorFecha(calculo.Tables[0]);
        pnlDetallePermisos.Visible = permisos.Rows.Count > 0;
        lblSinPermisosHoras.Visible = permisos.Rows.Count == 0;
        dgPermisosHoras.DataSource = permisos;
        dgPermisosHoras.DataBind();
        CargarCompensatorios(calculo);
        pnlPermisosHoras.Visible = true;
    }

    private void CargarCompensatorios(DataSet calculo)
    {
        DataTable compensatorios = ReporteHoras.CompensatoriosPorFecha(calculo);
        pnlCompensatorios.Visible = compensatorios.Rows.Count > 0;
        if (compensatorios.Rows.Count == 0) return;

        DataRow resumen = calculo.Tables[1].Rows[0];
        lblCantCompensatorios.Text = resumen["TOTAL_PERMISOS_COMPENSATORIOS"].ToString();
        lblCompAutorizadas.Text = ReporteHoras.HorasCompensatorias(resumen, "AUTORIZADOS", true);
        lblCompUtilizadas.Text = ReporteHoras.HorasCompensatorias(resumen, "UTILIZADOS", true);
        lblCompSinUtilizar.Text = ReporteHoras.HorasCompensatorias(resumen, "NO_UTILIZADOS", true);
        lblCompPendientes.Text = ReporteHoras.HorasCompensatorias(resumen, "PENDIENTES", true);
        lblCompRevisar.Text = resumen["TOTAL_DIAS_COMPENSATORIOS_REVISAR"].ToString();
        lblCompRevisar.CssClass = Convert.ToInt32(resumen["TOTAL_DIAS_COMPENSATORIOS_REVISAR"]) > 0 ? "permiso-pendiente" : "";
        dgCompensatorios.DataSource = compensatorios;
        dgCompensatorios.DataBind();
    }

    protected void dgPermisosHoras_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;
        string campoEstado = sender == dgCompensatorios ? "COMP_ESTADO" : "ESTADO_PERMISO";
        string estado = Convert.ToString(DataBinder.Eval(e.Row.DataItem, campoEstado));
        if (estado.StartsWith("Revisar", StringComparison.OrdinalIgnoreCase))
            e.Row.CssClass = "permiso-pendiente";
    }

    protected void dgCalculoHoras_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        for (int i = 0; i < dgCalculoHoras.Columns.Count; i++)
        {
            BoundField campo = dgCalculoHoras.Columns[i] as BoundField;
            if (campo != null && campo.Visible && campo.DataField.StartsWith("ESTADO_")
                && Convert.ToString(DataBinder.Eval(e.Row.DataItem, campo.DataField))
                .StartsWith("Revisar", StringComparison.OrdinalIgnoreCase))
                e.Row.Cells[i].CssClass = "revisar-colacion";
        }

        DateTime fechaVal;
        if (!DateTime.TryParse(DataBinder.Eval(e.Row.DataItem, "FECHA").ToString(), out fechaVal))
            return;

        if (fechaVal.DayOfWeek == DayOfWeek.Sunday || feriados.Contains(fechaVal.Date))
        {
            e.Row.CssClass = "calendario-feriado";
            e.Row.ToolTip = "Festivo";
        }
    }
    private void limpiaPanelCalc()
    {
        indicadorExcesoPermiso.Visible = indicadorDiasExceso.Visible = pnlAuditoriaHoras.Visible = false;
        lblExcesoPermiso.Text = "0H 00M";
        lblDiasExcesoPermiso.Text = "0";
        lblConteoAuditoria.Text = "";
        rptResumenAuditoria.DataSource = null;
        rptResumenAuditoria.DataBind();
        dgAuditoriaHoras.DataSource = null;
        dgAuditoriaHoras.DataBind();
        pnlPermisosHoras.Visible = false;
        pnlCompensatorios.Visible = false;
        dgCompensatorios.DataSource = null;
        dgCompensatorios.DataBind();
        lblCantCompensatorios.Text = lblCompRevisar.Text = "0";
        lblCompAutorizadas.Text = lblCompUtilizadas.Text = lblCompSinUtilizar.Text = lblCompPendientes.Text = "0H 00M";
        lblInasistencias.ToolTip = "";
        dgPermisosHoras.DataSource = null;
        dgPermisosHoras.DataBind();
        lblDiasPermisoCompleto.Text = lblDiasJustificados.Text = lblPermisosRevisar.Text = "0";
        lblHorasPermiso.Text = "0H 00M";
        lblHorasTrabajadas.Text = "0H 00M";
        lblDiasTrabajados.Text = "0";
        lblAtrasos.Text = "0H 00M";
        lblAtrasosColacion.Text = "0H 00M";
        lblSalidaAnticipada.Text = "0H 00M";
        lblDiasSalidaAnticipada.Text = "0";
        lblAtrasosTotal.Text = "0H 00M";
        lblDiasAtrasoColacion.Text = "0";
        lblRevisarColacion.Text = "0";
        lblExtrasDiurnas.Text = "0H 00M";
        lblExtrasFestivas.Text = "0H 00M";
        lblInasistencias.Text = "0,00";
        lblHorasInasistencia.Text = "0H 00M";
        lblMediosDiasPermiso.Text = "0";
        dgCalculoHoras.DataSource = null;
        dgCalculoHoras.DataBind();
        lblEstadoCalculo.Text = "";
        btnExportarPDFHoras.Visible = false;
        btnExportarCalcExcel.Visible = false;
    }
    #endregion

    #region Exportar Excel
    protected void btnExportarTrab_Click(object sender, EventArgs e)
    {
        rlj.ls_mes = this.ddlMes.SelectedValue;
        rlj.ls_anio = this.ddlAnio.SelectedValue;
        rlj.ls_nombre = this.txtBuscarTrab.Text.Trim();
        rlj.ls_unidad = this.ddlCentro.SelectedValue;
        if (string.IsNullOrEmpty(ddlCentro.SelectedValue) || ddlCentro.SelectedValue == "0")
        {
            mens.mensaje(Page, "Debe seleccionar un centro antes de exportar los Datos.");
            return;
        }
        DataSet ds = rlj.mfBuscarTrabajadoresMarcas();
        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para exportar.");
            return;
        }

        excel.Exportar(ds, "Trabajadores_marcacion_Gral");
    }


    protected void btnExportarMarcas_Click(object sender, EventArgs e)
    {
        string idSeleccion = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        rlj.ls_mes = ddlMes.SelectedValue;
        rlj.ls_anio = ddlAnio.SelectedValue;
        rlj.ls_iduser = "";
        rlj.ls_iduserreloj = "";
        if (idSeleccion.StartsWith("U:"))
        {
            rlj.ls_iduser = idSeleccion.Substring(2);
        }
        else if (idSeleccion.StartsWith("R:"))
        {
            rlj.ls_iduserreloj = idSeleccion.Substring(2);
        }
        DataSet ds = rlj.mfBuscarMarcasTrabajador();
        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para exportar.");
            return;
        }
        //excluir columnas
        excel.ColumnasExcluir.Add("IDMARCACION");
        excel.ColumnasExcluir.Add("IDRELOJ");
        excel.ColumnasExcluir.Add("TIPO_MARCA");
        excel.ColumnasExcluir.Add("TIPO_CARGA");
        excel.ColumnasExcluir.Add("HORA");

        //solo formato hora
        excel.ColumnasSoloHora.Add("F_H_MARCA");
        excel.ColumnasSoloFecha.Add("FECHA");

        excel.Exportar(ds, "Trabajador_marcacion_Detalle");
    }

    protected void btnExportarCalcExcel_Click(object sender, EventArgs e)
    {
        string iduser = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        if (!iduser.StartsWith("U:"))
        {
            mens.mensaje(Page, "El Trabajador no está registrado en sistema WEB RR.HH, no se puede continuar...");
            return;
        }
        rlj.ls_rut = usr.mfDevuelveRut(iduser.Substring(2));
        rlj.ls_mes = ddlMes.SelectedValue;
        rlj.ls_anio = ddlAnio.SelectedValue;

        DataSet ds = rlj.mfCalcularHorasTrabajador();
        if (ds == null || ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para exportar.");
            return;
        }

        //excluir columnas
        excel.ColumnasExcluir.Add("IDUSUARIO");
        excel.ColumnasExcluir.Add("IDTURNOS");
        excel.ColumnasExcluir.Add("EXIGE_JORNADA");

        //solo formato hora
        excel.ColumnasSoloHora.Add("HORA_ENTRADA_TURNO");
        excel.ColumnasSoloHora.Add("HORA_SALIDA_TURNO");
        excel.ColumnasSoloHora.Add("ENTRADA_REAL");
        excel.ColumnasSoloHora.Add("SALIDA_REAL");
        excel.ColumnasSoloHora.Add("SALIDA_COLACION");
        excel.ColumnasSoloHora.Add("REGRESO_COLACION");
        excel.ColumnasSoloHora.Add("HORA_INICIO_PERMISO");
        excel.ColumnasSoloHora.Add("HORA_FIN_PERMISO");
        excel.ColumnasSoloHora.Add("HORA_ENTRADA_EXIGIBLE");
        excel.ColumnasSoloHora.Add("HORA_SALIDA_EXIGIBLE");
        excel.ColumnasSoloHora.Add("INICIO_COMPENSATORIO_ENTRADA");
        excel.ColumnasSoloHora.Add("FIN_COMPENSATORIO_ENTRADA");
        excel.ColumnasSoloHora.Add("INICIO_COMPENSATORIO_SALIDA");
        excel.ColumnasSoloHora.Add("FIN_COMPENSATORIO_SALIDA");
        excel.ColumnasSoloHora.AddRange(new[] { "INICIO_AUTORIZADO", "FIN_AUTORIZADO", "SALIDA", "REGRESO" });
        excel.ColumnasSoloFecha.Add("FECHA");

        excel.NombresHojas.AddRange(new[] { "Detalle diario", "Resumen mensual", "Auditoría de movimientos" });
        excel.Exportar(ds, "calculo_trab_" + ddlMes.SelectedValue + "_" + System.Web.HttpUtility.HtmlDecode(dgTrabajadores.SelectedRow.Cells[0].Text));
    }
    #endregion

    #region PDF
    protected void btnExportarPDF_Click(object sender, EventArgs e)
    {
        string idSeleccion = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        rlj.ls_mes = ddlMes.SelectedValue;
        rlj.ls_anio = ddlAnio.SelectedValue;
        rlj.ls_iduser = "";
        rlj.ls_iduserreloj = "";
        if (idSeleccion.StartsWith("U:"))
        {
            rlj.ls_iduser = idSeleccion.Substring(2);
        }
        else if (idSeleccion.StartsWith("R:"))
        {
            rlj.ls_iduserreloj = idSeleccion.Substring(2);
        }
        DataSet ds = rlj.mfBuscarMarcasTrabajador();
        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para generar reporte.");
            return;
        }
        //setear variables para informe
        pdf.Titulo = "Listado Preliminar de Marcaciones por Trabajador";
        pdf.Subtitulo = "Nombre: " + System.Web.HttpUtility.HtmlDecode(dgTrabajadores.SelectedRow.Cells[2].Text) + "\nRUT: " + System.Web.HttpUtility.HtmlDecode(dgTrabajadores.SelectedRow.Cells[0].Text) + "\nPeríodo: " + ddlMes.SelectedItem + " " + ddlAnio.SelectedValue;
        pdf.OrientacionHorizontal = false;
        pdf.MostrarFecha = true;
        pdf.MostrarNumeracion = true;

        //columnas a excluir
        pdf.ColumnasExcluir.Add("IDMARCACION");
        pdf.ColumnasExcluir.Add("IDRELOJ");
        pdf.ColumnasExcluir.Add("F_H_MARCA");
        pdf.ColumnasExcluir.Add("TIPO_MARCA");
        pdf.ColumnasExcluir.Add("F_H_CREACION");
        pdf.ColumnasExcluir.Add("TIPO");
        pdf.ColumnasExcluir.Add("IDUSR");
        pdf.ColumnasExcluir.Add("IDESTADO");
        pdf.ColumnasExcluir.Add("TIPO_CARGA");

        //configurar columnas formato fecha hora
        pdf.ColumnasFechaHora.Add("F_H_MARCA");
        pdf.ColumnasFechaHora.Add("HORA");

        //configurar ancho columnas
        pdf.AnchosColumnas.Add("OBSERVACIONES", 25f);
        pdf.AnchosColumnas.Add("FECHA", 14f);
        pdf.AnchosColumnas.Add("HORA", 13f);
        pdf.AnchosColumnas.Add("CENTRO", 30f);
        pdf.AnchosColumnas.Add("DIA", 13f);

        //generar nombre archivo y descargar
        pdf.ExportarDataTable(Response, ds.Tables[0], "Listado_preliminar_Marcas_" + ddlMes.SelectedValue + "_" + System.Web.HttpUtility.HtmlDecode(dgTrabajadores.SelectedRow.Cells[0].Text));
    }
    protected void btnExportarPDFHoras_Click(object sender, EventArgs e)
    {
        string iduser = dgTrabajadores.SelectedDataKey.Values["ID_SELECCION"].ToString();
        if (!iduser.StartsWith("U:"))
        {
            mens.mensaje(Page, "El Trabajador no está registrado en sistema WEB RR.HH, no se puede continuar...");
            return;
        }
        rlj.ls_rut = usr.mfDevuelveRut(iduser.Substring(2));
        rlj.ls_mes = ddlMes.SelectedValue;
        rlj.ls_anio = ddlAnio.SelectedValue;

        DataSet ds = rlj.mfCalcularHorasTrabajador();
        if (ds == null || ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para generar reporte.");
            return;
        }
        //setear variables para informe
        pdf.Titulo = "Cálculo de Horas por Trabajador";
        pdf.Subtitulo = "Nombre: " + System.Web.HttpUtility.HtmlDecode(dgTrabajadores.SelectedRow.Cells[2].Text) + "\nRUT: " + System.Web.HttpUtility.HtmlDecode(dgTrabajadores.SelectedRow.Cells[0].Text) + "\nPeríodo: " + ddlMes.SelectedItem + " " + ddlAnio.SelectedValue;
        pdf.MostrarFecha = true;
        pdf.MostrarNumeracion = true;
        pdf.OrientacionHorizontal = true;

        // Tabla adicional: resumen
        ReporteHoras.AgregarResumenPdf(pdf, ds, "Resumen del período", "Permisos del período");
        ReporteHoras.ConfigurarPdf(pdf, ds.Tables[0]);

        pdf.InformacionAdicional.Add("Favor verificar bien los datos antes de generar el cálculo final.");

        //generar nombre archivo y descargar
        pdf.ExportarDataTable(Response, ds.Tables[0], "Listado_preliminar_Calculo_" + ddlMes.SelectedValue + "_" + System.Web.HttpUtility.HtmlDecode(dgTrabajadores.SelectedRow.Cells[0].Text));
    }

    protected void btnExportarPDFLista_Click(object sender, EventArgs e)
    {
        generaPDFLista();
    }
    private void generaPDFLista()//para benerar lista desde el grid
    {
        rlj.ls_mes = this.ddlMes.SelectedValue;
        rlj.ls_anio = this.ddlAnio.SelectedValue;
        rlj.ls_nombre = this.txtBuscarTrab.Text.Trim();
        rlj.ls_unidad = this.ddlCentro.SelectedValue;
        if (string.IsNullOrEmpty(ddlCentro.SelectedValue) || ddlCentro.SelectedValue == "0")
        {
            mens.mensaje(Page, "Debe seleccionar un centro antes de exportar los Datos.");
            return;
        }
        DataSet ds = rlj.mfBuscarTrabajadoresMarcas();
        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para exportar.");
            return;
        }
        //setear variables para informe
        pdf.Titulo = "Listado de Trabajadores con Marcaciones";
        pdf.Subtitulo = "Período: " + ddlMes.SelectedItem + " " + ddlAnio.SelectedValue;

        // Configuración del informe
        pdf.MostrarFecha = true;
        pdf.MostrarNumeracion = true;
        pdf.OrientacionHorizontal = false;
        pdf.MargenInferior = 35f;

        // Columnas a excluir
        pdf.ColumnasExcluir.Add("IDUSUARIO");
        pdf.ColumnasExcluir.Add("RUT");
        pdf.ColumnasExcluir.Add("DV");
        pdf.ColumnasExcluir.Add("ID_SELECCION");
        pdf.ColumnasExcluir.Add("CODIGO_EMP_RELOJ");

        // Ancho columnas
        pdf.AnchosColumnas.Add("NOMBRE", 25f);
        pdf.AnchosColumnas.Add("ESTADO_RRHH", 20f);
        pdf.AnchosColumnas.Add("RUT_C", 15f);

        pdf.InformacionAdNeg.Add("Favor verificar bien las marcas de cada trabajador antes de generar los cálculos");

        // Generar PDF
        pdf.ExportarDataTable(Response, ds.Tables[0], "Listado_Trab_marca_" + ddlMes.SelectedValue + "_" + ddlAnio.SelectedValue);

    }
    private void generaPDFLista1()//generar reporte completo de detalle con iteracion por trabajador
    {
        // Limpiar colecciones para evitar acumular datos de exportaciones anteriores
        pdf.TablasAdicionales.Clear();
        pdf.TitulosTablasAdicionales.Clear();
        pdf.ColumnasExcluir.Clear();
        pdf.ColumnasSoloHora.Clear();
        pdf.AnchosColumnas.Clear();
        pdf.InformacionAdicional.Clear();

        List<string> trabajadoresConError = new List<string>();
        bool hayDatos = false;
        int i = 1;

        rlj.ls_mes = this.ddlMes.SelectedValue;
        rlj.ls_anio = this.ddlAnio.SelectedValue;
        rlj.ls_nombre = this.txtBuscarTrab.Text.Trim();
        rlj.ls_unidad = this.ddlCentro.SelectedValue;
        if (string.IsNullOrEmpty(ddlCentro.SelectedValue) || ddlCentro.SelectedValue == "0")
        {
            mens.mensaje(Page, "Debe seleccionar un centro antes de exportar los Datos.");
            return;
        }
        DataSet ds = rlj.mfBuscarTrabajadoresMarcas();
        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para exportar.");
            return;
        }

        foreach (DataRow fila in ds.Tables[0].Rows)
        {
            string iduser = Convert.ToString(fila["ID_SELECCION"]);

            // Solo trabajadores registrados en RR.HH.
            if (!iduser.StartsWith("U:"))
                continue;

            string rut = Convert.ToString(fila["RUT_C"]);
            string nombre = Convert.ToString(fila["NOMBRE"]);

            rlj.ls_rut = usr.mfDevuelveRut(iduser.Substring(2));
            rlj.ls_mes = ddlMes.SelectedValue;
            rlj.ls_anio = ddlAnio.SelectedValue;

            try
            {
                DataSet ds1 = rlj.mfCalcularHorasTrabajador();
                if (ds1 == null || ds1.Tables.Count < 2 || ds1.Tables[0].Rows.Count == 0)
                    continue;

                pdf.TablasAdicionales.Add(ds1.Tables[0]);
                pdf.TitulosTablasAdicionales.Add(i + ".1) Detalle diario: " + nombre + " - RUT: " + rut);

                ReporteHoras.AgregarResumenPdf(pdf, ds1,
                    i + ".2) Resumen del período · " + nombre + " - RUT " + rut,
                    i + ".3) Permisos del período · " + nombre + " - RUT " + rut,
                    i + ".4) Horas compensatorias · " + nombre + " - RUT " + rut,
                    i + ".5) Auditoría de movimientos intermedios · " + nombre + " - RUT " + rut);

                hayDatos = true;
                i++;
            }
            catch (Exception ex)
            {
                trabajadoresConError.Add("- " + nombre + " - " + rut + ": " + ex.Message);
                continue;
            }
        }

        if (!hayDatos)
        {
            mens.mensaje(Page, "No existen datos para generar reporte.");
            return;
        }
        if (trabajadoresConError.Count > 0)
        {
            pdf.InformacionAdicional.Add("TRABAJADORES NO CALCULADOS:");
            foreach (string error in trabajadoresConError)
            {
                pdf.InformacionAdicional.Add(error);
            }
        }
        //setear variables para informe
        pdf.Titulo = "Cálculo Masivo de Horas por Trabajador";
        pdf.Subtitulo = "Período: " + ddlMes.SelectedItem + " " + ddlAnio.SelectedValue;

        // Configuración del informe
        pdf.MostrarFecha = true;
        pdf.MostrarNumeracion = true;
        pdf.OrientacionHorizontal = true;
        pdf.MostrarTablaPrincipal = false;//para ocultar tabla de detalle principal, y dejar listado por trabajador
        pdf.MargenInferior = 35f;

        ReporteHoras.ConfigurarPdf(pdf);

        pdf.InformacionAdNeg.Add("Favor verificar bien los datos antes de generar el cálculo final.");

        // Generar PDF
        pdf.ExportarDataTable(Response, pdf.TablasAdicionales[0], "Listado_Calculo_Horas_" + ddlMes.SelectedValue + "_" + ddlAnio.SelectedValue);

    }
    #endregion

}
