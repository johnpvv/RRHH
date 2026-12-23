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
            // Tipos de permiso
            ddlTipoPermiso.DataSource = ds.Tables[0];
            ddlTipoPermiso.DataTextField = "DESCRIPCION";
            ddlTipoPermiso.DataValueField = "IDTIPOPERMISO";
            ddlTipoPermiso.DataBind();

            // Agregar atributo según la duración del permiso.
            foreach (DataRow fila in ds.Tables[0].Rows)
            {
                string idTipo = fila["IDTIPOPERMISO"].ToString();
                ListItem item = ddlTipoPermiso.Items.FindByValue(idTipo);

                if (item != null)
                {
                    item.Attributes["data-tipo-duracion"] = fila["TIPO_DURACION"].ToString();
                }
            }

            ddlTipoPermiso.Items.Insert(0, new ListItem("-- Seleccione --", "0"));

            // Búsqueda global de permisos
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
        CargarTiposPermiso();
        hdPermisoValidado.Value = "0";
        btnGuardarPermiso.Enabled = false;
        pnlResultadoValidacion.Visible = false;

        hdIdUsuario.Value = "";
        lblTrabajador.Text = "";

        if (string.IsNullOrWhiteSpace(txtRutTrabajador.Text))
        {
            MostrarMensajePermiso("Debe ingresar el RUT del trabajador.");
            return;
        }

        // Normalizar RUT.
        string rutCompleto = txtRutTrabajador.Text.Trim().Replace(".", "").Replace(" ", "").ToUpper();
        string[] partes = rutCompleto.Split('-');

        if (partes.Length != 2)
        {
            MostrarMensajePermiso("Ingrese un RUT válido. Ejemplo: 12345678-9.");
            return;
        }

        int rut;

        if (!int.TryParse(partes[0], out rut))
        {
            MostrarMensajePermiso("La parte numérica del RUT no es válida.");
            return;
        }

        string dvIngresado = partes[1];

        if (dvIngresado.Length != 1)
        {
            MostrarMensajePermiso("El dígito verificador no es válido.");
            return;
        }

        // Validar dígito verificador utilizando el método existente.
        string dvCalculado = usr.CalcularDV(rut).ToString().ToUpper();

        if (dvIngresado != dvCalculado)
        {
            MostrarMensajePermiso("El RUT ingresado no es válido. Verifique el dígito verificador.");
            return;
        }

        // Consultar utilizando solamente la parte numérica.
        usr.ls_rut = rut.ToString();
        DataSet ds = usr.ConsultarID();

        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            lblTrabajador.Text = "Trabajador no encontrado.";
            MostrarMensajePermiso("No se encontró un trabajador con ese RUT.");
            return;
        }

        DataRow dr = ds.Tables[0].Rows[0];
        hdIdUsuario.Value = dr["IDUSUARIO"].ToString();
        txtRutTrabajador.Text = dr["RUT"].ToString() + "-" + dr["DV"].ToString();
        txtRutTrabajador.Enabled = false;
        lblTrabajador.Text = (dr["NOMBRE"].ToString() + " " + dr["AP_PATERNO"].ToString() + " " + dr["AP_MATERNO"].ToString()).Trim() + "&nbsp;<img src='../../imagenes/check.png' width='16px' height='16px' Title='Trabajador Cargado Correctamente.'/>";
        lblMensajePermiso.Text = "";
        lblMensajePermiso.Visible = false;
    }
    #endregion

    #region GUARDAR / EDITAR PERMISOS

    private void CargarPermisoEdicion(int idPermiso)
    {
        CargarTiposPermiso();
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

        hdIdPermiso.Value = fila["IDPERMISO"].ToString();
        hdIdUsuario.Value = fila["IDUSUARIO"].ToString();
        txtRutTrabajador.Text = fila["RUT_C"].ToString();
        btnBuscarTrabajador.Enabled = false;
        txtRutTrabajador.Enabled = false;
        lblTrabajador.Text = fila["TRABAJADOR"].ToString() + "&nbsp;<img src='../../imagenes/check.png' width='16px' height='16px' Title='Trabajador Cargado Correctamente.'/>";

        // Tipo de permiso.
        ddlTipoPermiso.SelectedValue = fila["IDTIPOPERMISO"].ToString();

        // Fechas.
        DateTime fechaInicio = Convert.ToDateTime(fila["FECHA_INI"]);
        DateTime fechaFin = Convert.ToDateTime(fila["FECHA_FIN"]);

        txtFechaInicio.Text = fechaInicio.ToString("yyyy-MM-dd");
        txtFechaFin.Text = fechaFin.ToString("yyyy-MM-dd");

        // Horas.
        bool tieneHoras = fila["HINICIO"] != DBNull.Value && fila["HTERMINO"] != DBNull.Value;

        if (tieneHoras)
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

        // Recuperar modalidad original del permiso.
        string jornada = fila["JORNADA"] != DBNull.Value ? fila["JORNADA"].ToString().Trim() : "";

        if (jornada == "C" || jornada == "M" || jornada == "T" || jornada == "H")
        {
            ddlJornadaPermiso.SelectedValue = jornada;
        }
        else
        {
            // Compatibilidad con permisos históricos sin modalidad.
            decimal dias = fila["DIAS"] != DBNull.Value ? Convert.ToDecimal(fila["DIAS"]) : 1m;
            if (!tieneHoras || dias >= 1m)
                ddlJornadaPermiso.SelectedValue = "C";
            else
                ddlJornadaPermiso.SelectedValue = "H";
        }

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
            cntDoc.Text = "0";
        }

        // Siempre debe volver a validar antes de guardar.
        hdPermisoValidado.Value = "0";
        btnGuardarPermiso.Enabled = false;
        pnlResultadoValidacion.Visible = false;
        btnAnularPermiso.Visible = true;

        //actualizar configuracion del ddltipopermiso al editar
        string script = "configurarJornadasPermiso(false);";
        ScriptManager.RegisterStartupScript(this, this.GetType(), "ConfigurarJornadaEdicion", script, true);
    }

    protected void btnValidarHorario_Click(object sender, EventArgs e)
    {
        ValidarPermiso(false);
    }

    private bool ValidarPermiso(bool esGuardado)
    {
        hdPermisoValidado.Value = "0";
        btnGuardarPermiso.Enabled = false;
        pnlResultadoValidacion.Visible = false;

        dgDetalleValidacion.DataSource = null;
        dgDetalleValidacion.DataBind();

        if (string.IsNullOrEmpty(hdIdUsuario.Value))
        {
            MostrarMensajePermiso("Primero debe seleccionar un trabajador.");
            return false;
        }

        if (ddlTipoPermiso.SelectedValue == "0")
        {
            MostrarMensajePermiso("Debe seleccionar un tipo de permiso.");
            return false;
        }

        DateTime fechaInicio;
        DateTime fechaFin;

        if (!DateTime.TryParseExact(txtFechaInicio.Text, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaInicio))
        {
            MostrarMensajePermiso("Debe ingresar una fecha de inicio válida.");
            return false;
        }

        if (!DateTime.TryParseExact(txtFechaFin.Text, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaFin))
        {
            MostrarMensajePermiso("Debe ingresar una fecha de término válida.");
            return false;
        }

        if (fechaFin < fechaInicio)
        {
            MostrarMensajePermiso("La fecha de término no puede ser anterior a la fecha de inicio.");
            return false;
        }

        string jornada = ddlJornadaPermiso.SelectedValue;
        bool esParcial = jornada == "M" || jornada == "T";
        bool esPorHoras = jornada == "H";

        TimeSpan horaInicio = TimeSpan.Zero;
        TimeSpan horaTermino = TimeSpan.Zero;

        if (esParcial || esPorHoras)
        {
            if (fechaInicio.Date != fechaFin.Date)
            {
                MostrarMensajePermiso("Los permisos parciales o por horas deben corresponder a un solo día.");
                return false;
            }
        }

        if (esPorHoras)
        {
            if (!TimeSpan.TryParse(txtHoraInicio.Text, out horaInicio) ||
                !TimeSpan.TryParse(txtHoraTermino.Text, out horaTermino))
            {
                MostrarMensajePermiso("Debe ingresar una hora de inicio y término válidas.");
                return false;
            }

            if (horaTermino <= horaInicio)
            {
                MostrarMensajePermiso("La hora de término debe ser posterior a la hora de inicio.");
                return false;
            }
        }

        // Preparar parámetros para validar.
        per.li_idpermiso = string.IsNullOrEmpty(hdIdPermiso.Value) ? 0 : Convert.ToInt32(hdIdPermiso.Value);

        per.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
        per.li_idtipopermiso = Convert.ToInt32(ddlTipoPermiso.SelectedValue);

        per.ld_fecha_ini = fechaInicio;
        per.ld_fecha_fin = fechaFin;

        per.lb_es_parcial = esParcial;
        per.ls_jornada = jornada;

        // Para modalidad H, enviar las horas ingresadas.
        // Para las demás modalidades, dejar los parámetros vacíos.
        per.li_hora_permiso_ini = esPorHoras ? (TimeSpan?)horaInicio : null;
        per.li_hora_permiso_fin = esPorHoras ? (TimeSpan?)horaTermino : null;
        DataSet ds = per.mfValidarHorarioPermiso();

        if (per.lb_error)
        {
            lblResultadoValidacion.Text = per.ls_mensaje;
            lblResultadoValidacion.ForeColor = System.Drawing.Color.Red;
            pnlResultadoValidacion.Visible = true;
            MostrarMensajePermiso(per.ls_mensaje);
            return false;
        }

        if (ds == null || ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
        {
            MostrarMensajePermiso("No se obtuvo respuesta de la validación del permiso.");
            return false;
        }

        DataRow resumen = ds.Tables[0].Rows[0];
        bool valido = Convert.ToBoolean(resumen["VALIDO"]);
        decimal dias = Convert.ToDecimal(resumen["DIAS_PERMISO"]);
        lblMinutosPermiso.Text = resumen["MINUTOS_PERMISO"].ToString();

        // No redondear los días calculados por SQL.
        lblDiasPermiso.Text = dias.ToString("0.####");
        lblResultadoValidacion.Text = resumen["MENSAJE"].ToString();
        lblResultadoValidacion.ForeColor = valido ? System.Drawing.Color.Green : System.Drawing.Color.Red;
        dgDetalleValidacion.DataSource = ds.Tables[1];
        dgDetalleValidacion.DataBind();

        if (ds.Tables[1].Rows.Count > 0)
        {
            DataRow detalle = ds.Tables[1].Rows[0];

            if (detalle["HORA_PERMISO_INI"] != DBNull.Value &&
                detalle["HORA_PERMISO_FIN"] != DBNull.Value)
            {
                TimeSpan horaIni = (TimeSpan)detalle["HORA_PERMISO_INI"];
                TimeSpan horaFin = (TimeSpan)detalle["HORA_PERMISO_FIN"];

                // En modalidad H mantenemos lo ingresado por el usuario.
                // En C, M y T mostramos el horario calculado por SQL.
                if (!esPorHoras)
                {
                    txtHoraInicio.Text = horaIni.ToString(@"hh\:mm");
                    txtHoraTermino.Text = horaFin.ToString(@"hh\:mm");
                }
            }
        }

        pnlResultadoValidacion.Visible = true;
        hdPermisoValidado.Value = valido ? "1" : "0";
        btnGuardarPermiso.Enabled = valido;

        if (!valido)
        {
            MostrarMensajePermiso(Convert.ToString(resumen["MENSAJE"]));
            return false;
        }

        lblMensajePermiso.Text = "";
        lblMensajePermiso.Visible = false;

        return true;
    }

    protected void btnGuardarPermiso_Click(object sender, EventArgs e)
    {
        // Validar nuevamente antes de guardar.
        if (!ValidarPermiso(true))
            return;

        DateTime fechaInicio = DateTime.ParseExact(txtFechaInicio.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        DateTime fechaFin = DateTime.ParseExact(txtFechaFin.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        string jornada = ddlJornadaPermiso.SelectedValue;
        bool esPorHoras = jornada == "H";

        // Recuperar horas.
        DateTime? horaInicio = null;
        DateTime? horaTermino = null;

        if (esPorHoras)
        {
            TimeSpan horaIni = TimeSpan.Parse(txtHoraInicio.Text);
            TimeSpan horaFin = TimeSpan.Parse(txtHoraTermino.Text);

            horaInicio = fechaInicio.Date.Add(horaIni);
            horaTermino = fechaInicio.Date.Add(horaFin);
        }
        else
        {
            // Para C, M y T, utilizar las horas calculadas por SQL.
            // Se vuelve a obtener el resultado de la validación para no depender de valores redondeados o de controles visuales.
            per.li_idpermiso = string.IsNullOrEmpty(hdIdPermiso.Value) ? 0 : Convert.ToInt32(hdIdPermiso.Value);
            per.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
            per.li_idtipopermiso = Convert.ToInt32(ddlTipoPermiso.SelectedValue);
            per.ld_fecha_ini = fechaInicio;
            per.ld_fecha_fin = fechaFin;
            per.lb_es_parcial = jornada == "M" || jornada == "T";
            per.ls_jornada = jornada;

            DataSet dsValidacion = per.mfValidarHorarioPermiso();

            if (per.lb_error || dsValidacion == null ||
                dsValidacion.Tables.Count < 2 ||
                dsValidacion.Tables[0].Rows.Count == 0 ||
                !Convert.ToBoolean(dsValidacion.Tables[0].Rows[0]["VALIDO"]))
            {
                MostrarMensajePermiso("No fue posible confirmar nuevamente la validación del permiso.");
                return;
            }

            if (dsValidacion.Tables[1].Rows.Count == 0)
            {
                MostrarMensajePermiso("La validación no entregó el detalle horario del permiso.");
                return;
            }

            DataRow detalle = dsValidacion.Tables[1].Rows[0];

            if (detalle["HORA_PERMISO_INI"] != DBNull.Value &&
                detalle["HORA_PERMISO_FIN"] != DBNull.Value)
            {
                TimeSpan horaIni = (TimeSpan)detalle["HORA_PERMISO_INI"];
                TimeSpan horaFin = (TimeSpan)detalle["HORA_PERMISO_FIN"];

                horaInicio = fechaInicio.Date.Add(horaIni);
                horaTermino = fechaInicio.Date.Add(horaFin);
            }

            // Recuperar los días calculados nuevamente por SQL.
            per.ld_dias = Convert.ToDecimal(dsValidacion.Tables[0].Rows[0]["DIAS_PERMISO"]);
        }

        // Para H, también necesitamos recuperar el cálculo de días.
        if (esPorHoras)
        {
            per.li_idpermiso = string.IsNullOrEmpty(hdIdPermiso.Value) ? 0 : Convert.ToInt32(hdIdPermiso.Value);
            per.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
            per.li_idtipopermiso = Convert.ToInt32(ddlTipoPermiso.SelectedValue);
            per.ld_fecha_ini = fechaInicio;
            per.ld_fecha_fin = fechaFin;
            per.lb_es_parcial = false;
            per.ls_jornada = jornada;
            per.li_hora_permiso_ini = TimeSpan.Parse(txtHoraInicio.Text);
            per.li_hora_permiso_fin = TimeSpan.Parse(txtHoraTermino.Text);

            DataSet dsValidacion = per.mfValidarHorarioPermiso();

            if (per.lb_error || dsValidacion == null ||
                dsValidacion.Tables.Count < 1 ||
                dsValidacion.Tables[0].Rows.Count == 0 ||
                !Convert.ToBoolean(dsValidacion.Tables[0].Rows[0]["VALIDO"]))
            {
                MostrarMensajePermiso("No fue posible confirmar nuevamente la validación del permiso por horas.");
                return;
            }

            per.ld_dias = Convert.ToDecimal(dsValidacion.Tables[0].Rows[0]["DIAS_PERMISO"]);
        }

        // Preparar datos para guardar.
        per.li_idpermiso = string.IsNullOrEmpty(hdIdPermiso.Value) ? 0 : Convert.ToInt32(hdIdPermiso.Value);
        per.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
        per.li_idtipopermiso = Convert.ToInt32(ddlTipoPermiso.SelectedValue);
        per.ld_fecha_ini = fechaInicio;
        per.ld_fecha_fin = fechaFin;
        per.ld_hinicio = horaInicio;
        per.ld_htermino = horaTermino;
        per.ls_jornada = jornada;

        DataSet ds = per.mfGuardarPermiso();

        if (per.lb_error)
        {
            MostrarMensajePermiso(per.ls_mensaje);
            return;
        }

        // Recuperar identificador del permiso.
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
                MostrarMensajePermiso("El permiso quedó guardado, pero ocurrió un error al guardar el documento: " + per.ls_mensaje);
                return;
            }
        }

        MostrarMensajePermiso("Permiso guardado correctamente.");

        LimpiarFormulario();
        CargarPermisos();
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
                    per.ls_jornada = Convert.ToString(fila["JORNADA_PERMISO"]);
                    if (string.IsNullOrWhiteSpace(per.ls_jornada))
                        per.ls_jornada = "C";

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
