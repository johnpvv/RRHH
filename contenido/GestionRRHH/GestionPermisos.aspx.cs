using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Web;
using System.Web.UI.WebControls;

public partial class contenido_GestionRRHH_GestionPermisos : System.Web.UI.Page
{
    Mensaje mens = new Mensaje();
    ClassPermisos per = new ClassPermisos();
    ClassTrabajadores usr = new ClassTrabajadores();
    ClassTurnos tur = new ClassTurnos();
    ClassExcel excel = new ClassExcel();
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
            ddlTipoPermiso.Items.Insert(0, new ListItem("-- Seleccione --", "0"));

            ddlBuscarTipo.DataSource = ds.Tables[0];
            ddlBuscarTipo.DataTextField = "DESCRIPCION";
            ddlBuscarTipo.DataValueField = "IDTIPOPERMISO";
            ddlBuscarTipo.DataBind();
            ddlBuscarTipo.Items.Insert(0, new ListItem("Todos", "0"));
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
        txtFechaHasta.Text = new DateTime(DateTime.Now.Year, 12, 31).ToString("yyyy-MM-dd");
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
        btnAnularPermiso.Visible = false;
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

    #region GUARDAR / EDITAR PERMISOS
    private void CargarPermisoEdicion(int idPermiso)
    {
        per.li_idusuario_web = Convert.ToInt32(Session["user"].ToString());
        per.li_idpermiso = idPermiso;
        // Limpiar filtros para consultar solamente por ID.
        per.li_idusuario = 0;
        per.li_idtipopermiso = 0;
        per.ls_rut = null;
        per.ls_nombre = null;
        per.ld_fecha_ini = null;
        per.ld_fecha_fin = null;
        per.li_idestado = null;
        per.li_idcentro = null;

        DataSet ds = per.mfBuscarPermisos();

        if (per.lb_error)
        {
            MostrarMensajePermiso(per.ls_mensaje);
            return;
        }

        if (ds == null || ds.Tables.Count == 0 ||
            ds.Tables[0].Rows.Count == 0)
        {
            MostrarMensajePermiso("No se encontró el permiso solicitado o no tiene autorización para consultarlo.");
            return;
        }

        DataRow fila = ds.Tables[0].Rows[0];

        // Identificadores.
        hdIdPermiso.Value = fila["IDPERMISO"].ToString();
        hdIdUsuario.Value = fila["IDUSUARIO"].ToString();

        // Trabajador.
        txtRutTrabajador.Text = fila["RUT_C"].ToString();
        lblTrabajador.Text = fila["TRABAJADOR"].ToString();

        // Tipo de permiso.
        ddlTipoPermiso.SelectedValue = fila["IDTIPOPERMISO"].ToString();

        // Fechas.
        txtFechaInicio.Text = Convert.ToDateTime(fila["FECHA_INI"]).ToString("yyyy-MM-dd");

        txtFechaFin.Text = Convert.ToDateTime(fila["FECHA_FIN"]).ToString("yyyy-MM-dd");

        // Horas.
        if (fila["HINICIO"] != DBNull.Value && fila["HTERMINO"] != DBNull.Value)
        {
            DateTime inicio = Convert.ToDateTime(fila["HINICIO"]);
            DateTime termino = Convert.ToDateTime(fila["HTERMINO"]);
            txtHoraInicio.Text = inicio.ToString("HH:mm");
            txtHoraTermino.Text = termino.ToString("HH:mm");
        }
        else
        {
            txtHoraInicio.Text = "";
            txtHoraTermino.Text = "";
        }

        // Modalidad: pendiente de determinar mañana/tarde
        // mediante comparación con el horario del turno.
        ddlJornadaPermiso.SelectedValue = fila["HINICIO"] == DBNull.Value ? "C" : "C";

        // Recuperar documentos existentes.
        per.li_idpermiso = idPermiso;
        DataSet dsDocumentos = per.mfBuscarDocumentos();
        if (!per.lb_error && dsDocumentos != null && dsDocumentos.Tables.Count > 0)
        {
            bool tieneDocumentos = dsDocumentos.Tables[0].Rows.Count > 0;
            rpDocumentosActuales.DataSource = dsDocumentos.Tables[0];
            rpDocumentosActuales.DataBind();
            pnlDocumentosActuales.Visible = tieneDocumentos;
            cntDoc.Text = dsDocumentos.Tables[0].Rows.Count.ToString();
        }
        else
        {
            rpDocumentosActuales.DataSource = null;
            rpDocumentosActuales.DataBind();
            pnlDocumentosActuales.Visible = false;
        }
        // El usuario debe volver a validar antes de guardar.
        hdPermisoValidado.Value = "0";
        btnGuardarPermiso.Enabled = false;
        pnlResultadoValidacion.Visible = false;
        btnAnularPermiso.Visible = true;
    }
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

        DateTime fechaInicio, fechaFin;

        if (!DateTime.TryParseExact(txtFechaInicio.Text, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaInicio))
        {
            MostrarMensajePermiso("Debe ingresar una fecha de inicio válida.");
            return;
        }

        if (!DateTime.TryParseExact(txtFechaFin.Text, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaFin))
        {
            MostrarMensajePermiso("Debe ingresar una fecha de término válida.");
            return;
        }

        if (fechaFin < fechaInicio)
        {
            MostrarMensajePermiso("La fecha de término no puede ser anterior a la fecha de inicio.");
            return;
        }

        string jornada = ddlJornadaPermiso.SelectedValue;
        bool esParcial = jornada == "M" || jornada == "T";

        // Preparar datos para validar nuevamente.
        per.li_idpermiso = string.IsNullOrEmpty(hdIdPermiso.Value) ? 0 : Convert.ToInt32(hdIdPermiso.Value);

        per.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
        per.li_idtipopermiso = Convert.ToInt32(ddlTipoPermiso.SelectedValue);
        per.ld_fecha_ini = fechaInicio;
        per.ld_fecha_fin = fechaFin;
        per.lb_es_parcial = esParcial;
        per.ls_jornada = esParcial ? jornada : null;

        // Validar nuevamente antes de guardar.
        DataSet dsValidacion = per.mfValidarHorarioPermiso();

        if (per.lb_error)
        {
            MostrarMensajePermiso(per.ls_mensaje);
            return;
        }

        if (dsValidacion == null || dsValidacion.Tables.Count < 2 || dsValidacion.Tables[0].Rows.Count == 0)
        {
            MostrarMensajePermiso("No se pudo validar el horario del permiso.");
            return;
        }

        DataRow resumen = dsValidacion.Tables[0].Rows[0];

        bool valido = Convert.ToBoolean(resumen["VALIDO"]);

        if (!valido)
        {
            hdPermisoValidado.Value = "0";
            btnGuardarPermiso.Enabled = false;

            MostrarMensajePermiso(Convert.ToString(resumen["MENSAJE"]));
            return;
        }

        // Recuperar los datos calculados por la validación.
        decimal dias = Convert.ToDecimal(resumen["DIAS_PERMISO"]);

        DateTime? horaInicio = null;
        DateTime? horaTermino = null;

        // Para permisos parciales, utilizar las horas calculadas por SQL.
        if (esParcial)
        {
            DataTable detalle = dsValidacion.Tables[1];

            if (detalle.Rows.Count == 0)
            {
                MostrarMensajePermiso("La validación no entregó el detalle horario del permiso.");
                return;
            }

            DataRow primeraFila = detalle.Rows[0];

            if (primeraFila["HORA_PERMISO_INI"] == DBNull.Value ||  primeraFila["HORA_PERMISO_FIN"] == DBNull.Value)
            {
                MostrarMensajePermiso("No se pudieron obtener las horas calculadas del permiso.");
                return;
            }

            TimeSpan horaIni = (TimeSpan)primeraFila["HORA_PERMISO_INI"];
            TimeSpan horaFin = (TimeSpan)primeraFila["HORA_PERMISO_FIN"];

            horaInicio = fechaInicio.Date.Add(horaIni);
            horaTermino = fechaInicio.Date.Add(horaFin);
        }

        // Preparar datos para guardar.
        per.li_idpermiso = string.IsNullOrEmpty(hdIdPermiso.Value) ? 0 : Convert.ToInt32(hdIdPermiso.Value);

        per.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
        per.li_idtipopermiso = Convert.ToInt32(ddlTipoPermiso.SelectedValue);

        per.ld_fecha_ini = fechaInicio;
        per.ld_fecha_fin = fechaFin;
        per.ld_hinicio = horaInicio;
        per.ld_htermino = horaTermino;
        per.ld_dias = dias;

        DataSet ds = per.mfGuardarPermiso();

        if (per.lb_error)
        {
            MostrarMensajePermiso(per.ls_mensaje);
            return;
        }

        // Recuperar el identificador del permiso.
        int idPermiso = per.li_idpermiso;

        if (ds != null && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0 && ds.Tables[0].Columns.Contains("IDPERMISO"))
        {
            idPermiso = Convert.ToInt32(ds.Tables[0].Rows[0]["IDPERMISO"]);
        }

        if (idPermiso <= 0)
        {
            MostrarMensajePermiso("El permiso fue procesado, pero no se recibió su identificador.");
            return;
        }

        // Guardar documento solamente si el usuario adjuntó uno.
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
                MostrarMensajePermiso( "El permiso quedó guardado, pero ocurrió un error al guardar el documento: " + per.ls_mensaje);
                return;
            }
        }

        MostrarMensajePermiso("Permiso guardado correctamente.");

        LimpiarFormulario();
        CargarPermisos();
    }
    protected void btnValidarHorario_Click(object sender, EventArgs e)
    {
        hdPermisoValidado.Value = "0";
        btnGuardarPermiso.Enabled = false;
        pnlResultadoValidacion.Visible = false;

        dgDetalleValidacion.DataSource = null;
        dgDetalleValidacion.DataBind();

        if (string.IsNullOrEmpty(hdIdUsuario.Value))
        {
            MostrarMensajePermiso("Primero debe seleccionar un trabajador.");
            return;
        }

        if (ddlTipoPermiso.SelectedValue == "0")
        {
            MostrarMensajePermiso("Debe seleccionar un tipo de permiso.");
            return;
        }

        DateTime fechaInicio, fechaFin;

        if (!DateTime.TryParseExact(txtFechaInicio.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaInicio))
        {
            MostrarMensajePermiso("Debe ingresar una fecha de inicio válida.");
            return;
        }

        if (!DateTime.TryParseExact(txtFechaFin.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaFin))
        {
            MostrarMensajePermiso("Debe ingresar una fecha de término válida.");
            return;
        }

        if (fechaFin < fechaInicio)
        {
            MostrarMensajePermiso("La fecha de término no puede ser anterior a la fecha de inicio.");
            return;
        }

        string jornada = ddlJornadaPermiso.SelectedValue;
        bool esParcial = jornada == "M" || jornada == "T";

        per.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
        per.li_idtipopermiso = Convert.ToInt32(ddlTipoPermiso.SelectedValue);
        per.li_idpermiso = string.IsNullOrEmpty(hdIdPermiso.Value) ? 0 : Convert.ToInt32(hdIdPermiso.Value);
        per.ld_fecha_ini = fechaInicio;
        per.ld_fecha_fin = fechaFin;
        per.lb_es_parcial = esParcial;
        per.ls_jornada = esParcial ? jornada : null;

        DataSet ds = per.mfValidarHorarioPermiso();

        if (per.lb_error)
        {
            MostrarMensajePermiso(per.ls_mensaje);
            return;
        }

        if (ds == null || ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
        {
            MostrarMensajePermiso("No se obtuvo respuesta de la validación del permiso.");
            return;
        }

        DataRow resumen = ds.Tables[0].Rows[0];

        bool valido = Convert.ToBoolean(resumen["VALIDO"]);

        lblMinutosPermiso.Text = resumen["MINUTOS_PERMISO"].ToString();
        lblDiasPermiso.Text = Convert.ToDecimal(resumen["DIAS_PERMISO"]).ToString("N1");

        lblResultadoValidacion.Text = resumen["MENSAJE"].ToString();
        lblResultadoValidacion.ForeColor = valido ? System.Drawing.Color.Green : System.Drawing.Color.Red;

        dgDetalleValidacion.DataSource = ds.Tables[1];
        dgDetalleValidacion.DataBind();

        if (ds.Tables[1].Rows.Count > 0)
        {
            DataRow detalle = ds.Tables[1].Rows[0];
            txtHoraInicio.Text = ((TimeSpan)detalle["HORA_PERMISO_INI"]).ToString(@"hh\:mm");
            txtHoraTermino.Text = ((TimeSpan)detalle["HORA_PERMISO_FIN"]).ToString(@"hh\:mm");
        }
        pnlResultadoValidacion.Visible = true;

        hdPermisoValidado.Value = valido ? "1" : "0";
        btnGuardarPermiso.Enabled = valido;

        if (!valido)
            MostrarMensajePermiso(resumen["MENSAJE"].ToString());
        else
        {
            lblMensajePermiso.Text = "";
            lblMensajePermiso.Visible = false;
        }
    }
    protected void btnAnularPermiso_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(hdIdPermiso.Value))
        {
            MostrarMensajePermiso("No hay un permiso seleccionado.");
            return;
        }

        per.li_idpermiso = Convert.ToInt32(hdIdPermiso.Value);
        per.li_idusuario_web = Convert.ToInt32(Session["user"].ToString());

        DataSet ds = per.mfAnularPermisos();

        if (per.lb_error)
        {
            MostrarMensajePermiso(per.ls_mensaje);
            return;
        }

        if (ds == null || ds.Tables.Count == 0 ||
            ds.Tables[0].Rows.Count == 0)
        {
            MostrarMensajePermiso("No se pudo confirmar la anulación.");
            return;
        }

        bool exito = Convert.ToInt32(ds.Tables[0].Rows[0]["EXITO"]) == 1;
        string mensaje = ds.Tables[0].Rows[0]["MENSAJE"].ToString();

        MostrarMensajePermiso(mensaje);

        if (exito)
        {
            LimpiarFormulario();
            CargarPermisos();
            TC_1.ActiveTabIndex = 0;
        }
    }
    #endregion

    #region grid y documentos
    protected void dgPermisos_RowCommand(object sender, System.Web.UI.WebControls.GridViewCommandEventArgs e)
    {
        if (e.CommandName == "EditarPermiso")
        {
            int idPermiso = Convert.ToInt32(e.CommandArgument);
            CargarPermisoEdicion(idPermiso);
            TC_1.ActiveTabIndex = 1;
        }
        else if (e.CommandName == "VerDocumentos")
        {
            int idPermiso = Convert.ToInt32(e.CommandArgument);
            hdIdPermisoDocumentos.Value = idPermiso.ToString();
            per.li_idpermiso = idPermiso;
            DataSet ds = per.mfBuscarDocumentos();
            if (per.lb_error)
            {
                mens.mensaje(Page, per.ls_mensaje);
                return;
            }
            rpDocumentosPermiso.DataSource = null;
            rpDocumentosPermiso.DataBind();
            lblIdPermisoDocumentos.Text = "Permiso N° " + idPermiso;
            bool tieneDocumentos = ds != null && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0;

            if (tieneDocumentos)
            {
                rpDocumentosPermiso.DataSource = ds.Tables[0];
                rpDocumentosPermiso.DataBind();
            }
            lblSinDocumentos.Visible = !tieneDocumentos;
            pnlModalDocumentos.Visible = true;
        }
    }
    protected void btnCerrarDocumentos_Click(object sender, EventArgs e)
    {
        pnlModalDocumentos.Visible = false;
    }
    protected void rpDocumentosPermiso_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "DescargarDocumento")
        {
            int idDocumento = Convert.ToInt32(e.CommandArgument);
            int idPermiso = Convert.ToInt32(hdIdPermisoDocumentos.Value);

            per.li_idpermiso = idPermiso;
            per.li_idpermisodoc = idDocumento;

            DataSet ds = per.mfBuscarDocumentos();

            if (per.lb_error)
            {
                mens.mensaje(Page, per.ls_mensaje);
                return;
            }

            if (ds == null || ds.Tables.Count == 0 ||
                ds.Tables[0].Rows.Count == 0)
            {
                mens.mensaje(Page, "No se encontró el documento solicitado.");
                return;
            }

            DataRow fila = ds.Tables[0].Rows[0];
            if (fila["DOCUMENTO"] == DBNull.Value)
            {
                mens.mensaje(Page, "El documento no contiene información.");
                return;
            }
            try
            {
                string base64 = Convert.ToString(fila["DOCUMENTO"]);
                byte[] archivo = Convert.FromBase64String(base64);

                string tipo = fila["TIPO"] == DBNull.Value ? "" : Convert.ToString(fila["TIPO"]);

                string extension = ".bin";
                string contentType = "application/octet-stream";

                switch (tipo.ToLower())
                {
                    case "application/pdf":
                        extension = ".pdf";
                        contentType = "application/pdf";
                        break;

                    case "image/jpeg":
                        extension = ".jpg";
                        contentType = "image/jpeg";
                        break;

                    case "application/msword":
                        extension = ".doc";
                        contentType = "application/msword";
                        break;

                    case "application/vnd.openxmlformats-officedocument.wordprocessingml.document":
                        extension = ".docx";
                        contentType = tipo;
                        break;

                    case "application/vnd.ms-excel":
                        extension = ".xls";
                        contentType = tipo;
                        break;

                    case "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet":
                        extension = ".xlsx";
                        contentType = tipo;
                        break;
                }

                string nombreArchivo = "Documento_" + idDocumento + extension;

                Response.Clear();
                Response.ContentType = contentType;
                Response.AddHeader("Content-Disposition",
                    "attachment; filename=\"" + nombreArchivo + "\"");
                Response.AddHeader("Content-Length", archivo.Length.ToString());
                Response.BinaryWrite(archivo);
                Response.Flush();

                HttpContext.Current.ApplicationInstance.CompleteRequest();
            }
            catch (FormatException)
            {
                mens.mensaje(Page, "El documento almacenado no tiene un formato Base64 válido.");
            }
        }
    }
    protected string ObtenerTipoArchivo(object tipo)
    {
        if (tipo == null || tipo == DBNull.Value)
            return "Archivo";

        string mime = tipo.ToString().ToLower().Trim();

        switch (mime)
        {
            case "application/pdf":
                return "Archivo PDF";

            case "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet":
                return "Archivo Excel (.xlsx)";

            case "application/vnd.ms-excel":
                return "Archivo Excel (.xls)";

            case "application/vnd.openxmlformats-officedocument.wordprocessingml.document":
                return "Archivo Word (.docx)";

            case "application/msword":
                return "Archivo Word (.doc)";

            case "image/jpeg":
                return "Archivo Imagen JPG";

            case "image/png":
                return "Archivo Imagen PNG";

            default:
                return mime;
        }
    }
    #endregion

    #region MENSAJES
    private void MostrarMensajePermiso(string mensaje)
    {
        mens.mensaje(Page, mensaje);
        lblMensajePermiso.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> " + mensaje;
        lblMensajePermiso.Visible = true;
    }

    #endregion

    #region carga Excel masivo
    protected void btnCargar_Click(object sender, EventArgs e)
    {
        if (fuExcel.HasFile)////corregir
        {
            mens.mensaje(Page, "Debe seleccionar un archivo...");
            return;
        }

        string extension = Path.GetExtension(fuExcel.FileName).ToLower();
        if (extension != ".xlsx")
        {
            mens.mensaje(Page, "Sólo se permiten archivos Excel 2007 en adelante (.xlsx)");
            return;
        }

        string archivo = Server.MapPath("~/TempExcel/");

        if (!Directory.Exists(archivo))
        {
            Directory.CreateDirectory(archivo);
        }

        string ruta = Path.Combine(archivo, Guid.NewGuid().ToString() + extension);
        fuExcel.SaveAs(ruta);


        DataTable dt = excel.LeerExcel(ruta);

        string[] columnas = { "RUT_C", "NOMBRES", "CODIGO" }; //VALIDAR CONTENIDO COLUMNAS
        string val = excel.ValidarColumnas(dt, columnas);

        if (val != "")
        {
            mens.mensaje(Page, "Hay un Inconveniente con el archivo: " + val);
            this.lblResultado.Text = "Error al cargar el archivo: " + fuExcel.FileName + " (" + val + ")";
            return;
        }

        //List<string> erroresExcel = excel.ValidarDatosTurnos(dt);
        //if (erroresExcel.Count > 0)
        //{
        //    this.lblResultado.Text = "";
        //    dgData.DataSource = null;
        //    dgData.DataBind();
        //    this.lbMensaje.Text = "Se han encontrado los siguientes errores en el archivo Excel: <br/>";
        //    foreach (string error in erroresExcel)
        //    {
        //        this.lbMensaje.Text += "• " + error + "<br/>";
        //    }
        //    return;
        //}

        //List<string> erroresBD = excel.ValidarDatosBD(dt);
        //if (erroresBD.Count > 0)
        //{
        //    this.lblResultado.Text = "";
        //    dgData.DataSource = null;
        //    dgData.DataBind();
        //    this.lbMensaje.Text = "Se han encontrado los siguientes errores en los Datos del Archivo: <br/>";
        //    foreach (string error in erroresBD)
        //    {
        //        this.lbMensaje.Text += "• " + error + "<br/>";
        //    }
        //    return;
        //}
        //tur.ls_iduselim = Session["user"].ToString();
        ////string lsInsert = tur.mfCargaTurnos(dt);
        //if (lsInsert != "")
        //{
        //    mens.mensaje(Page, "Hubo un error al insertar los registros: " + lsInsert);
        //    this.lblResultado.Text = "Error al cargar el archivo: " + fuExcel.FileName + " (" + lsInsert + ")";
        //    return;
        //}
        dgData.DataSource = dt;
        dgData.DataBind();
        this.lblResultado.Text = "Archivo cargado correctamente: " + fuExcel.FileName;
        this.lbMensaje.Text = "";
        File.Delete(ruta);
    }

    protected void btnPlantilla_Click(object sender, EventArgs e)
    {
        string ruta = Server.MapPath("~/contenido/Plantillas/Plantilla_Permisos.xlsx");

        if (!System.IO.File.Exists(ruta))
        {
            mens.mensaje(Page, "No se encontró la plantilla de Permisos.");
            return;
        }
        Response.Clear();
        Response.ClearHeaders();
        Response.ClearContent();
        Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        Response.AddHeader("Content-Disposition", "attachment; filename=Plantilla_Permisos.xlsx");
        Response.WriteFile(ruta);

        Response.End();
    }
    #endregion

}
