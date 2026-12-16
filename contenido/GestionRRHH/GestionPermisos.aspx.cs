using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Web;
using System.Web.Caching;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class contenido_GestionRRHH_GestionPermisos : System.Web.UI.Page
{
    Mensaje mens = new Mensaje();
    ClassPermisos per = new ClassPermisos();
    ClassTrabajadores usr = new ClassTrabajadores();
    ClassTurnos tur = new ClassTurnos();
    ClassExcel excel = new ClassExcel();
    ClassExcelExportar exc = new ClassExcelExportar();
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

            if (primeraFila["HORA_PERMISO_INI"] == DBNull.Value || primeraFila["HORA_PERMISO_FIN"] == DBNull.Value)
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
                MostrarMensajePermiso("El permiso quedó guardado, pero ocurrió un error al guardar el documento: " + per.ls_mensaje);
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
    protected void dgPermisos_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        // 1. Colorear observación cuando el registro esta anulado
        string estado = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "ESTADO"));

        if (estado == "ANULADA")
        {
            e.Row.BackColor = System.Drawing.Color.LightPink;
            e.Row.Cells[9].Font.Bold = true;
            ImageButton btn = e.Row.FindControl("btnEditar") as ImageButton;
            if (btn != null)
            {
                btn.Enabled = false;
                btn.CssClass = "Disable";
            }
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

    protected void dgData_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        // 1. Colorear observación cuando el registro no está validado
        string estado = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "ESTADO_VALIDACION"));

        if (estado != "VALIDADO" && estado != "GUARDADO")
        {
            // Celda 12: observación (mantener el índice de GridView actual)
            e.Row.Cells[12].ForeColor = System.Drawing.Color.Red;
            e.Row.Cells[12].Font.Bold = true;
        }
        if (estado == "GUARDADO")
        {
            e.Row.BackColor = System.Drawing.Color.LightGreen;
            e.Row.Cells[12].Font.Bold = true;
        }
        bool jornadaModificada = false;

        object valorModificado = DataBinder.Eval(e.Row.DataItem, "JORNADA_MODIFICADA");

        if (valorModificado != null && valorModificado != DBNull.Value)
            jornadaModificada = Convert.ToBoolean(valorModificado);

        // Colorear filas cuya jornada fue modificada
        if (jornadaModificada && estado != "GUARDADO")
        {
            e.Row.BackColor = System.Drawing.Color.LightYellow;
        }

        // 2. Determinar si corresponde mostrar el selector de jornada
        int idTipo = 0;
        int.TryParse(Convert.ToString(DataBinder.Eval(e.Row.DataItem, "IDTIPOPERMISO")), out idTipo);

        object valorDias = DataBinder.Eval(e.Row.DataItem, "DIAS_VALIDOS");

        decimal dias = 0;
        bool tieneDias = valorDias != null && valorDias != DBNull.Value && decimal.TryParse(Convert.ToString(valorDias), out dias);

        bool esAdministrativoParcial = idTipo == 3 && tieneDias && dias == 0.5m;
        // 3. Mostrar y restaurar el DropDownList
        DropDownList ddl = e.Row.FindControl("ddlJornada") as DropDownList;
        if (ddl != null)
        {
            ddl.Visible = esAdministrativoParcial;
            if (esAdministrativoParcial)
            {
                string jornada = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "JORNADA_PERMISO")).Trim();

                ddl.ClearSelection();
                if (!string.IsNullOrEmpty(jornada))
                {
                    ListItem item = ddl.Items.FindByValue(jornada);
                    if (item != null)
                        item.Selected = true;
                }
                // Bloquear jornada cuando el permiso ya fue guardado
                ddl.Enabled = estado != "GUARDADO";
            }
        }
    }
    private string ClaveCargaExcel
    {
        get
        {
            return Convert.ToString(ViewState["CLAVE_CARGA_EXCEL"]);
        }
        set
        {
            ViewState["CLAVE_CARGA_EXCEL"] = value;
        }
    }

    private string ObtenerClaveCache()
    {
        if (string.IsNullOrEmpty(ClaveCargaExcel))
            return null;

        return "PERMISOS_EXCEL_" + ClaveCargaExcel;
    }

    private void GuardarDataTableTemporal(DataTable dt)
    {
        string identificador = Guid.NewGuid().ToString("N");

        ClaveCargaExcel = identificador;

        HttpRuntime.Cache.Insert(
            ObtenerClaveCache(),
            dt,
            null,
            DateTime.Now.AddMinutes(30),
            Cache.NoSlidingExpiration
        );
    }

    private DataTable ObtenerDataTableTemporal()
    {
        string clave = ObtenerClaveCache();

        if (string.IsNullOrEmpty(clave))
            return null;

        return HttpRuntime.Cache[clave] as DataTable;
    }
    private void GuardarDataTableEnCache(DataTable dt)
    {
        string clave = ObtenerClaveCache();

        if (string.IsNullOrEmpty(clave))
            return;

        HttpRuntime.Cache.Insert(
            clave,
            dt,
            null,
            DateTime.Now.AddMinutes(30),
            Cache.NoSlidingExpiration
        );
    }

    private void ActualizarResumenCarga(DataTable dt)
    {
        int validados = dt.Select("ESTADO_VALIDACION = 'VALIDADO'").Length;
        int errores = dt.Select("ESTADO_VALIDACION = 'ERROR'").Length;
        int pendientes = dt.Select("ESTADO_VALIDACION = 'PENDIENTE JORNADA' OR " + "ESTADO_VALIDACION = 'PENDIENTE BD'").Length;
        lblResultado.Text =
            "Registros: " + dt.Rows.Count +
            " | Validados: " + validados +
            " | Errores: " + errores +
            " | Pendientes: " + pendientes;
    }
    protected void ddlJornada_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            DropDownList ddl = (DropDownList)sender;
            GridViewRow row = (GridViewRow)ddl.NamingContainer;
            DataTable dt = ObtenerDataTableTemporal();

            if (dt == null)
            {
                mens.mensaje(Page, "La carga temporal expiró. Debe procesar nuevamente el Excel.");
                return;
            }

            int indice = row.RowIndex;
            if (indice < 0 || indice >= dt.Rows.Count)
                return;

            DataRow fila = dt.Rows[indice];
            string jornada = ddl.SelectedValue;
            if (jornada != "M" && jornada != "T")
            {
                fila["JORNADA_PERMISO"] = "";
                fila["ESTADO_VALIDACION"] = "PENDIENTE JORNADA";
                fila["OBSERVACION"] = "Debe seleccionar mañana o tarde.";
            }
            else
            {
                fila["JORNADA_PERMISO"] = jornada;
                // Marcar que el usuario modificó la jornada
                fila["JORNADA_MODIFICADA"] = true;
                // Volver a validar el permiso contra SQL
                per.ValidarFilaPermisoExcel(fila);
            }
            // Mantener el DataTable actualizado en Cache
            GuardarDataTableEnCache(dt);

            dgData.DataSource = dt;
            dgData.DataBind();

            ActualizarResumenCarga(dt);
            pnlBtn.Visible = true;
        }
        catch (Exception ex)
        {
            mens.mensaje(Page, "Error al actualizar la jornada: " + ex.Message);
            pnlBtn.Visible = false;
        }
    }
    protected void btnCargar_Click(object sender, EventArgs e)
    {
        // Validar que se haya seleccionado un archivo
        if (!fuExcel.HasFile)
        {
            mens.mensaje(Page, "Debe seleccionar un archivo Excel.");
            return;
        }

        string extension = Path.GetExtension(fuExcel.FileName).ToLower();

        if (extension != ".xlsx")
        {
            mens.mensaje(Page, "Sólo se permiten archivos Excel 2007 en adelante (.xlsx)");
            return;
        }

        string carpeta = Server.MapPath("~/TempExcel/");
        string ruta = "";

        try
        {
            if (!Directory.Exists(carpeta)) Directory.CreateDirectory(carpeta);
            ruta = Path.Combine(carpeta, Guid.NewGuid().ToString() + extension);
            fuExcel.SaveAs(ruta);
            // Leer archivo Excel
            DataTable dt = excel.LeerExcel(ruta);

            if (dt == null || dt.Rows.Count == 0)
            {
                mens.mensaje(Page, "El archivo Excel no contiene registros.");
                return;
            }

            // Validar estructura de columnas
            string[] columnas =
            {
                "rut",
                "vrut",
                "codtipoausencia",
                "fechainicio",
                "fechatermino",
                "glosaausencia",
                "dias_ausencia"
            };

            string val = excel.ValidarColumnas(dt, columnas);

            if (!string.IsNullOrEmpty(val))
            {
                lblResultado.Text = "Error al cargar el archivo: " + val;
                lbMensaje.Text = "";
                dgData.DataSource = null;
                dgData.DataBind();

                mens.mensaje(Page, "Hay un inconveniente con el archivo: " + val);
                return;
            }
            // Agregar columnas auxiliares
            excel.AgrColAuxPermisos(dt);

            List<string> errores = excel.ValidarDatosPermisos(dt);

            foreach (DataRow fila in dt.Rows)
            {
                if (Convert.ToString(fila["ESTADO_VALIDACION"]) == "PENDIENTE BD")
                {
                    per.ValidarFilaPermisoExcel(fila);
                }
            }
            // Conservar el DataTable para los siguientes postbacks
            GuardarDataTableTemporal(dt);

            dgData.DataSource = dt;
            dgData.DataBind();
            ActualizarResumenCarga(dt);
            pnlBtn.Visible = true;

            if (errores.Count > 0)
            {
                lbMensaje.Text = "Se encontraron registros con errores, debe revisar para que se puedan cargar al sistema.";
            }
            else
            {
                lbMensaje.Text = "Validación inicial completada. " + "Pendiente validación contra la base de datos.";
            }

        }
        catch (Exception ex)
        {
            lblResultado.Text = "Error al procesar el archivo: Revise que las columnas sean las correctas.";
            mens.mensaje(Page, "Error al leer el Excel: " + ex.Message);
            pnlBtn.Visible = false;
        }
        finally
        {
            // Eliminar archivo temporal
            if (!string.IsNullOrEmpty(ruta) && File.Exists(ruta))
                File.Delete(ruta);
        }
    }
    protected void btnGuardarPermisos_Click(object sender, EventArgs e)
    {
        DataTable dt = ObtenerDataTableTemporal();

        if (dt == null || dt.Rows.Count == 0)
        {
            lbMensaje.Text = "La información de Excel ya no está disponible. Debe cargar nuevamente el archivo.";
            return;
        }

        int guardados = 0;
        int rechazados = 0;
        int pendientes = 0;

        try
        {
            foreach (DataRow fila in dt.Rows)
            {
                string estado = Convert.ToString(fila["ESTADO_VALIDACION"]);

                // Procesar solamente registros validados
                if (estado != "VALIDADO")
                    continue;

                try
                {
                    // 1. Revalidar contra la base de datos
                    per.ValidarFilaPermisoExcel(fila);
                    estado = Convert.ToString(fila["ESTADO_VALIDACION"]);
                    if (estado != "VALIDADO")
                    {
                        rechazados++;
                        continue;
                    }
                    // 2. Preparar datos para guardar
                    per.li_idtipopermiso = Convert.ToInt32(fila["IDTIPOPERMISO"]);
                    per.li_idusuario = Convert.ToInt32(fila["IDUSUARIO"]);
                    per.ld_fecha_ini = Convert.ToDateTime(fila["FECHA_INI_VALIDADA"]).Date;
                    per.ld_fecha_fin = Convert.ToDateTime(fila["FECHA_FIN_VALIDADA"]).Date;
                    per.ld_dias = Convert.ToDecimal(fila["DIAS_VALIDOS"]);
                    per.ld_hinicio = fila["HINICIO_VALIDADO"] == DBNull.Value
                        ? (DateTime?)null
                        : Convert.ToDateTime(fila["HINICIO_VALIDADO"]);

                    per.ld_htermino = fila["HTERMINO_VALIDADO"] == DBNull.Value
                        ? (DateTime?)null
                        : Convert.ToDateTime(fila["HTERMINO_VALIDADO"]);

                    // 3. Insertar permiso
                    DataSet ds = per.mfGuardarPermisoExcel();

                    if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                    {
                        throw new Exception("No se recibió el ID del permiso generado.");
                    }

                    // 4. Recuperar ID generado
                    int idPermiso = Convert.ToInt32(ds.Tables[0].Rows[0]["IDPERMISO"]);
                    fila["IDPERMISO_GENERADO"] = idPermiso;
                    fila["ESTADO_VALIDACION"] = "GUARDADO";
                    fila["OBSERVACION"] = "Permiso guardado correctamente. ID: " + idPermiso;
                    guardados++;
                }
                catch (Exception exFila)
                {
                    fila["ESTADO_VALIDACION"] = "ERROR";
                    fila["OBSERVACION"] = "Error al guardar: " + exFila.Message;
                    rechazados++;
                }
            }
            // Contar registros que quedaron pendientes
            pendientes = dt.Select("ESTADO_VALIDACION = 'PENDIENTE JORNADA' OR ESTADO_VALIDACION = 'PENDIENTE BD'").Length;

            // Actualizar Cache
            GuardarDataTableEnCache(dt);
            // Actualizar GridView
            dgData.DataSource = dt;
            dgData.DataBind();
            // Mostrar resumen
            lbMensaje.Text = "Proceso finalizado. " + "Guardados: " + guardados + " | Rechazados: " + rechazados + " | Pendientes: " + pendientes;
            CargarPermisos();
        }
        catch (Exception ex)
        {
            lbMensaje.Text = "Error durante el proceso de guardado: " + ex.Message;
        }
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

    #region exportar excel
    protected void btnExportarExcel_Click(object sender, EventArgs e)
    {
        DataTable dt = ObtenerDataTableTemporal();
        if (dt == null || dt.Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para exportar.");
            return;
        }

        //excluir columnas
        //exc.ColumnasExcluir.Add("IDUSUARIO");
        //exc.ColumnasExcluir.Add("IDTURNOS");
        //exc.ColumnasExcluir.Add("EXIGE_JORNADA");

        ////solo formato hora
        //exc.ColumnasSoloHora.Add("HORA_ENTRADA_TURNO");
        //exc.ColumnasSoloHora.Add("HORA_SALIDA_TURNO");
        //exc.ColumnasSoloHora.Add("ENTRADA_REAL");
        //exc.ColumnasSoloHora.Add("SALIDA_REAL");
        //exc.ColumnasSoloFecha.Add("FECHA");

        exc.Exportar(dt, "Resultado_Importar_Permisos");
    }
    #endregion

}
