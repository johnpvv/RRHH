using System;
using System.Data;
using System.IO;
using System.Web.UI.WebControls;

public partial class contenido_GestionRRHH_GestionPermisos : System.Web.UI.Page
{
    Mensaje mens = new Mensaje();
    ClassPermisos per = new ClassPermisos();
    ClassTrabajadores usr = new ClassTrabajadores();
    ClassTurnos tur = new ClassTurnos();
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            CargarTiposPermiso();
            IniciarFechas();
            CargarCentrosAdmin();
            CargarPermisos();
            LimpiarFormulario();
        }
    }

    #region CARGA GENERAL
    private void CargarTiposPermiso()
    {
        DataSet ds = per.mfBuscarTiposPermiso();

        if (per.lb_error)
        {
            mens.mensaje(Page, per.ls_mensaje);
            return;
        }

        if (ds != null && ds.Tables.Count > 0)
        {
            ddlTipoPermiso.DataSource = ds.Tables[0];
            ddlTipoPermiso.DataTextField = "DESCRIPCION";
            ddlTipoPermiso.DataValueField = "IDTIPOPERMISO";
            ddlTipoPermiso.DataBind();
            ddlTipoPermiso.Items.Insert(0, new System.Web.UI.WebControls.ListItem("-- Seleccione --", "0"));

            ddlBuscarTipo.DataSource = ds.Tables[0];
            ddlBuscarTipo.DataTextField = "DESCRIPCION";
            ddlBuscarTipo.DataValueField = "IDTIPOPERMISO";
            ddlBuscarTipo.DataBind();
            ddlBuscarTipo.Items.Insert(0, new System.Web.UI.WebControls.ListItem("Todos", "0"));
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
        CargarPermisos();
    }

    private void CargarPermisos()
    {
        per.li_idpermiso = 0;
        per.li_idusuario = 0;
        per.li_idusuario_web = Convert.ToInt32(Session["user"].ToString());
        per.li_idcentro = ddlCentro.SelectedValue == "0" ? 0 : Convert.ToInt32(ddlCentro.SelectedValue);
        per.li_idtipopermiso = ddlBuscarTipo.SelectedValue == "0" ? 0 : Convert.ToInt32(ddlBuscarTipo.SelectedValue);
        per.ls_rut = txtBuscarRut.Text.Trim();
        per.ls_nombre = txtBuscarNombre.Text.Trim();
        per.ld_fecha_ini = string.IsNullOrEmpty(txtFechaDesde.Text) ? (DateTime?)null : Convert.ToDateTime(txtFechaDesde.Text);
        per.ld_fecha_fin = string.IsNullOrEmpty(txtFechaHasta.Text) ? (DateTime?)null : Convert.ToDateTime(txtFechaHasta.Text);
        per.li_idestado = ddlBuscarEstado.SelectedValue == "0" ? (int?)null : Convert.ToInt32(ddlBuscarEstado.SelectedValue);

        DataSet ds = per.mfBuscarPermisos();

        if (per.lb_error)
        {
            dgPermisos.DataSource = null;
            dgPermisos.DataBind();
            lblTotal.Text = "0";
            MostrarMensajePermiso(per.ls_mensaje);
            return;
        }

        if (ds != null && ds.Tables.Count > 0)
        {
            dgPermisos.DataSource = ds.Tables[0];
            dgPermisos.DataBind();
            lblTotal.Text = ds.Tables[0].Rows.Count.ToString();
        }
        else
        {
            dgPermisos.DataSource = null;
            dgPermisos.DataBind();
            lblTotal.Text = "0";
        }
    }
    protected void IniciarFechas()
    {
        txtFechaDesde.Text = new DateTime(DateTime.Now.Year, 1, 1).ToString("yyyy-MM-dd");
        txtFechaHasta.Text = DateTime.Today.ToString("yyyy-MM-dd");
    }
    protected bool PuedeEditarPermisos
    {
        get { return true; }//revisar como hacemos esa validacion para editar
    }
    #endregion

    #region BÚSQUEDA
    protected void btnBuscar_Click(object sender, EventArgs e)
    {
        dgPermisos.PageIndex = 0;
        CargarPermisos();
    }

    protected void btnLimpiar_Click(object sender, EventArgs e)
    {
        txtBuscarRut.Text = "";
        txtBuscarNombre.Text = "";
        txtFechaDesde.Text = "";
        txtFechaHasta.Text = "";
        ddlBuscarTipo.SelectedIndex = 0;
        ddlBuscarEstado.SelectedValue = "0";

        dgPermisos.PageIndex = 0;
        IniciarFechas();
        dgPermisos.DataSource = null;
        dgPermisos.DataBind();
        lblTotal.Text = "0";
    }
    protected void dgPermisos_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
    {
        dgPermisos.PageIndex = e.NewPageIndex;
        CargarPermisos();
    }
    #endregion

    #region NUEVO PERMISO
    //protected void btnNuevo_Click(object sender, EventArgs e)
    //{
    //    LimpiarFormulario();
    //    pnlPermiso.Visible = true;
    //    lblTituloPermiso.Text = "Registrar Permiso";
    //}

    private void LimpiarFormulario()
    {
        hdIdPermiso.Value = "";
        hdIdUsuario.Value = "";
        hdPermisoValidado.Value = "0";
        txtRutTrabajador.Text = "";
        lblTrabajador.Text = "Sin trabajador seleccionado";
        ddlTipoPermiso.SelectedIndex = 0;
        txtFechaInicio.Text = "";
        txtFechaFin.Text = "";
        txtHoraInicio.Text = "";
        txtHoraTermino.Text = "";
        txtDescripcionDoc.Text = "";
        lblTituloPermiso.Text = "Registrar Permiso";
        btnGuardarPermiso.Text = "Guardar permiso";
        btnGuardarPermiso.Enabled = false;
        pnlResultadoValidacion.Visible = false;
        pnlDocumentosActuales.Visible = false;
        rpDocumentosActuales.DataSource = null;
        rpDocumentosActuales.DataBind();
        dgDetalleValidacion.DataSource = null;
        dgDetalleValidacion.DataBind();
        lblInfoTurno.Text = "";
        lblMensajePermiso.Text = "";
        lblMensajePermiso.Visible = false;
        lblMinutosPermiso.Text = "";
        lblDiasPermiso.Text = "";
        lblResultadoValidacion.Text = "";
    }

    protected void btnCancelarPermiso_Click(object sender, EventArgs e)
    {
        LimpiarFormulario();
        TC_1.ActiveTabIndex = 0;
    }

    #endregion

    #region BUSCAR TRABAJADOR
    protected void btnBuscarTrabajador_Click(object sender, EventArgs e)
    {
        hdPermisoValidado.Value = "0";
        btnGuardarPermiso.Enabled = false;
        pnlResultadoValidacion.Visible = false;

        if (string.IsNullOrWhiteSpace(txtRutTrabajador.Text))
        {
            MostrarMensajePermiso("Debe ingresar el RUT del trabajador.");
            return;
        }

        usr.ls_rut = txtRutTrabajador.Text.Trim();
        DataSet ds = usr.ConsultarID();

        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            hdIdUsuario.Value = "";
            lblTrabajador.Text = "Trabajador no encontrado.";
            return;
        }

        DataRow dr = ds.Tables[0].Rows[0];
        hdIdUsuario.Value = dr["IDUSUARIO"].ToString();
        txtRutTrabajador.Text = dr["RUT"].ToString() + "-" + dr["DV"].ToString();
        lblTrabajador.Text = (dr["NOMBRE"].ToString() + " " + dr["AP_PATERNO"].ToString() + " " + dr["AP_MATERNO"].ToString()).Trim();
    }

    #endregion

    #region GUARDAR PERMISO
    protected void btnGuardarPermiso_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(hdIdUsuario.Value))
        {
            MostrarMensajePermiso("Debe seleccionar un trabajador.");
            return;
        }

        if (ddlTipoPermiso.SelectedValue == "0")
        {
            MostrarMensajePermiso("Debe seleccionar el tipo de permiso.");
            return;
        }

        DateTime fecha;
        if (!DateTime.TryParse(txtFechaInicio.Text, out fecha))//revisar
        {
            MostrarMensajePermiso("Debe ingresar una fecha válida.");
            return;
        }

        DateTime? horaInicio = null;
        DateTime? horaTermino = null;

        if (!string.IsNullOrWhiteSpace(txtHoraInicio.Text) ||
            !string.IsNullOrWhiteSpace(txtHoraTermino.Text))
        {
            DateTime hInicio, hTermino;

            if (!DateTime.TryParse(fecha.ToString("yyyy-MM-dd") + " " + txtHoraInicio.Text, out hInicio) ||
                !DateTime.TryParse(fecha.ToString("yyyy-MM-dd") + " " + txtHoraTermino.Text, out hTermino))
            {
                MostrarMensajePermiso("Debe ingresar un horario válido.");
                return;
            }

            if (hTermino <= hInicio)
            {
                MostrarMensajePermiso("La hora de término debe ser posterior a la hora de inicio.");
                return;
            }

            horaInicio = hInicio;
            horaTermino = hTermino;
        }

        per.li_idpermiso = string.IsNullOrEmpty(hdIdPermiso.Value) ? 0 : Convert.ToInt32(hdIdPermiso.Value);
        per.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
        per.li_idtipopermiso = Convert.ToInt32(ddlTipoPermiso.SelectedValue);
        per.ld_fecha = fecha;
        per.ld_hinicio = horaInicio;
        per.ld_htermino = horaTermino;

        DataSet ds = per.mfGuardarPermiso();

        if (per.lb_error)
        {
            MostrarMensajePermiso(per.ls_mensaje);
            return;
        }

        // El SP debe devolver el IDPERMISO generado o actualizado.
        int idPermiso = per.li_idpermiso;

        if (ds != null && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0 &&
            ds.Tables[0].Columns.Contains("IDPERMISO"))
        {
            idPermiso = Convert.ToInt32(ds.Tables[0].Rows[0]["IDPERMISO"]);
        }

        if (idPermiso <= 0)
        {
            MostrarMensajePermiso("El permiso se procesó, pero no se recibió su identificador. Revise el resultado del procedimiento.");
            return;
        }

        // Guardar documento si se adjuntó uno.
        if (fuDocumento.HasFile)
        {
            byte[] archivo = fuDocumento.FileBytes;
            string base64 = Convert.ToBase64String(archivo);

            per.li_idpermiso = idPermiso;
            per.li_idpermisodoc = 0;
            per.li_idtipodoc = null;
            per.ls_documento = base64;
            per.ls_descripcion = txtDescripcionDoc.Text.Trim();
            per.ls_tipo = fuDocumento.PostedFile.ContentType;

            DataSet dsDoc = per.mfGuardarDocumento();

            if (per.lb_error)
            {
                MostrarMensajePermiso("El permiso fue guardado, pero ocurrió un error al guardar el documento: " + per.ls_mensaje);
                return;
            }
        }

        mens.mensaje(Page, "Permiso guardado correctamente.");
        //pnlPermiso.Visible = false;
        LimpiarFormulario();
        CargarPermisos();
    }
    protected void btnValidarHorario_Click(object sender, EventArgs e)
    {

    }
    #endregion

    #region grid 
    protected void dgPermisos_RowCommand(object sender, System.Web.UI.WebControls.GridViewCommandEventArgs e)
    {
        if (e.CommandName == "EditarPermiso")
        {
            // La carga de datos para edición se completará al definir
            // las columnas y el resultado definitivo del SP de búsqueda.
            MostrarMensajePermiso("La edición del permiso se habilitará en la siguiente etapa.");
        }
        else if (e.CommandName == "VerDocumentos")
        {
            int idPermiso = Convert.ToInt32(e.CommandArgument);

            per.li_idpermiso = idPermiso;
            DataSet ds = per.mfBuscarDocumentos();

            if (per.lb_error)
            {
                mens.mensaje(Page, per.ls_mensaje);
                return;
            }

            if (ds != null && ds.Tables.Count > 0)
                mens.mensaje(Page, "Documentos asociados: " + ds.Tables[0].Rows.Count);
            else
                mens.mensaje(Page, "No se encontraron documentos asociados.");
        }
    }
    #endregion

    #region MENSAJES
    private void MostrarMensajePermiso(string mensaje)
    {
        lblMensajePermiso.Text = mensaje;
        lblMensajePermiso.Visible = true;
    }

    #endregion


}
