using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Caching;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class contenido_GestionRRHH_GestionHorasExtra : System.Web.UI.Page
{
    ClassHorasExtra hext = new ClassHorasExtra();
    Mensaje mens = new Mensaje();
    ClassTrabajadores usr = new ClassTrabajadores();
    ClassTurnos tur = new ClassTurnos();
    ClassHorarios hor = new ClassHorarios();
    ClassReloj rlj = new ClassReloj();
    ClassFeriado fer = new ClassFeriado();
    ClassExcel excel = new ClassExcel();
    ClassExcelExportar exc = new ClassExcelExportar();
    ClassPDF pdf = new ClassPDF();
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            CargarCentrosAdmin();
            CargarFechasBusqueda();
            //mfBuscarHorasExtra();
            CargarFechasEditar();
        }
    }
    #region General
    private void CargarFechasBusqueda()
    {
        //meses
        DataSet ds = tur.mfGenerarMeses();
        DataSet ds1 = tur.mfGenerarAnios();
        ddlMes.DataSource = ds.Tables[0];
        ddlMes.DataTextField = "MES";
        ddlMes.DataValueField = "IDMES";
        ddlMes.DataBind();
        ddlMes.Items.Insert(0, new ListItem("-- Todos --", "0"));
        ddlMes.SelectedValue = DateTime.Now.Month.ToString();

        //años
        ddlAnio.Items.Clear();
        ddlAnio.DataSource = ds1.Tables[0];
        ddlAnio.DataTextField = "ANIO";
        ddlAnio.DataValueField = "ID";
        ddlAnio.DataBind();
        ddlAnio.SelectedValue = DateTime.Now.Year.ToString();
    }

    private void CargarFechasEditar()
    {
        //año combo
        ddlAnioHoras.Items.Clear();
        DataSet ds = tur.mfGenerarAnios();
        DataSet ds1 = tur.mfGenerarMeses();
        ddlAnioHoras.DataSource = ds.Tables[0];
        ddlAnioHoras.DataTextField = "ANIO";
        ddlAnioHoras.DataValueField = "ID";
        ddlAnioHoras.DataBind();
        ddlAnioHoras.SelectedValue = DateTime.Now.Year.ToString();

        //mes combo
        ddlMesHoras.DataSource = ds1.Tables[0];
        ddlMesHoras.DataTextField = "MES";
        ddlMesHoras.DataValueField = "IDMES";
        ddlMesHoras.DataBind();
        ddlMesHoras.SelectedValue = DateTime.Now.Month.ToString();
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
        mfBuscarHorasExtra();
    }
    protected void btnBuscar_Click(object sender, EventArgs e)
    {
        mfBuscarHorasExtra();
    }
    protected void ddlMes_SelectedIndexChanged(object sender, EventArgs e)
    {
        mfBuscarHorasExtra();
    }

    protected void ddlAnio_SelectedIndexChanged(object sender, EventArgs e)
    {
        mfBuscarHorasExtra();
    }
    protected void btnLimpiar_Click(object sender, EventArgs e)
    {
        txtBuscarRut.Text = "";
        txtBuscarNombre.Text = "";
        CargarCentrosAdmin();
        CargarFechasBusqueda();
        CargarFechasEditar();
        dgHorasExtra.DataSource = null;
        dgHorasExtra.DataBind();
        lblMensaje.Text = "";
        lblMensajeHorasExtra.Text = "";
        lblResultadoHorasExtra.Text = "";
        mfLimpiarFormularioHorasExtra();
    }
    protected void ddlMesHoras_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (!string.IsNullOrEmpty(hdIdUsuario.Value))
        {
            // Cambió el período: ya no estamos editando el registro anterior.
            hdIdHorasExtra.Value = "0";
            mfCargarDetalleHorasExtra();
        }
    }

    protected void ddlAnioHoras_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (!string.IsNullOrEmpty(hdIdUsuario.Value))
        {
            // Cambió el período: buscar si existe un registro.
            hdIdHorasExtra.Value = "0";
            mfCargarDetalleHorasExtra();
        }
    }
    #endregion

    #region Busqueda
    private void mfBuscarHorasExtra()
    {
        try
        {
            hext.li_coduniop = Convert.ToInt32(ddlCentro.SelectedValue);
            hext.li_mes = Convert.ToInt32(ddlMes.SelectedValue);
            hext.li_anio = Convert.ToInt32(ddlAnio.SelectedValue);
            hext.li_idusuario_sesion = Convert.ToInt32(Session["user"].ToString());

            if (hext.li_coduniop == 0)
            {
                mens.mensaje(Page, "Debe Seleccionar un Centro.");
                lblMensaje.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Debe Seleccionar un Centro.";
                dgHorasExtra.DataSource = null;
                dgHorasExtra.DataBind();
                return;
            }

            DataSet ds = hext.mfBuscarHorasExtra();

            if (ds != null && ds.Tables.Count > 0)
            {
                DataTable dt = ds.Tables[0];

                // Filtros adicionales por RUT y nombre
                string rut = txtBuscarRut.Text.Trim().Replace("'", "''");
                string nombre = txtBuscarNombre.Text.Trim().Replace("'", "''");

                string filtro = "";

                if (rut != "")
                    filtro += "RUT LIKE '%" + rut + "%'";

                if (nombre != "")
                {
                    if (filtro != "")
                        filtro += " AND ";

                    filtro += "NOMBRE LIKE '%" + nombre + "%'";
                }

                if (filtro != "")
                    dt.DefaultView.RowFilter = filtro;

                dgHorasExtra.DataSource = dt.DefaultView;
                dgHorasExtra.DataBind();

                lblMensaje.Text = "Trabajadores encontrados: " + dt.DefaultView.Count.ToString();
            }
            else
            {
                dgHorasExtra.DataSource = null;
                dgHorasExtra.DataBind();
                lblMensaje.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> No se encontraron registros.";
            }
        }
        catch (Exception ex)
        {
            lblMensaje.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Error al buscar horas extras: " + ex.Message;
        }
    }

    protected void btnNuevo_Click(object sender, EventArgs e)
    {
        mfLimpiarFormularioHorasExtra();
        // Tomar inicialmente el período seleccionado en el listado.
        if (ddlMes.SelectedValue == "0")
        {
            ddlMesHoras.SelectedValue = DateTime.Now.Month.ToString();
        }
        else
        {
            ddlMesHoras.SelectedValue = ddlMes.SelectedValue;
        }
        ddlAnioHoras.SelectedValue = ddlAnio.SelectedValue;
        lblTituloHorasExtra.Text = "Registrar Horas Extras";
        TC_1.ActiveTabIndex = 1;
    }

    protected void dgHorasExtra_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        int indice = Convert.ToInt32(e.CommandArgument);

        if (indice < 0 || indice >= dgHorasExtra.Rows.Count)
            return;

        int idUsuario = Convert.ToInt32(
            dgHorasExtra.DataKeys[indice].Values["IDUSUARIO"]);

        int idHorasExtra = Convert.ToInt32(
            dgHorasExtra.DataKeys[indice].Values["IDHEXTRAS"]);

        if (e.CommandName == "Editar")
        {
            if (idHorasExtra == 0)
            {
                lblMensaje.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Este trabajador todavía no tiene horas extras autorizadas para el período seleccionado.";
                return;
            }

            // Preparar edición
            TC_1.ActiveTabIndex = 1;

            // En el siguiente paso cargaremos los datos del trabajador.
            mfPrepararEdicion(idUsuario, idHorasExtra);
        }
        else if (e.CommandName == "Anular")
        {
            if (idHorasExtra == 0)
            {
                lblMensaje.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> No existe un registro de horas extras para anular.";
                return;
            }

            hext.li_idhextras = idHorasExtra;

            if (hext.mfEliminarHorasExtra())
            {
                lblMensaje.ForeColor = System.Drawing.Color.Green;
                lblMensaje.Text = "<img src='../../imagenes/check.png' width='16px' height='16px'/> Registro de horas extras anulado correctamente.";

                mfBuscarHorasExtra();
            }
            else
            {
                lblMensaje.ForeColor = System.Drawing.Color.Red;
                lblMensaje.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> No fue posible anular el registro.";
            }
        }
    }
    private void mfPrepararEdicion(int idUsuario, int idHorasExtra)
    {
        // Guardar identificadores
        hdIdUsuario.Value = idUsuario.ToString();
        hdIdHorasExtra.Value = idHorasExtra.ToString();

        // Obtener fila seleccionada
        GridViewRow fila = dgHorasExtra.Rows.Cast<GridViewRow>().FirstOrDefault(r => Convert.ToInt32(dgHorasExtra.DataKeys[r.RowIndex].Values["IDUSUARIO"]) == idUsuario);

        if (fila != null)
        {
            // Recuperar datos desde el GridView
            lblTrabajador.Text = fila.Cells[1].Text;
            lblCentroTrabajador.Text = fila.Cells[2].Text;

            // Recuperar RUT
            txtRutTrabajador.Text = fila.Cells[0].Text;
        }

        // Título y botones
        lblTituloHorasExtra.Text = "Editar Horas Extras";
        btnAnularHorasExtra.Visible = true;

        // Cargar detalle del registro
        mfCargarDetalleHorasExtra();

        // Cambiar a la segunda pestaña
        TC_1.ActiveTabIndex = 1;
    }
    private void mfCargarDetalleHorasExtra()
    {
        try
        {
            hext.li_idhextras = Convert.ToInt32(hdIdHorasExtra.Value);
            hext.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
            hext.li_mes = Convert.ToInt32(ddlMesHoras.SelectedValue);
            hext.li_anio = Convert.ToInt32(ddlAnioHoras.SelectedValue);

            DataSet ds = hext.mfBuscarDetalleHorasExtra();

            if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            {
                hdIdHorasExtra.Value = "0";
                txtHorasDiurnas.Text = "0";
                txtHorasFestivas.Text = "0";
                lblTituloHorasExtra.Text = "Registrar Horas Extras";
                btnAnularHorasExtra.Visible = false;

                lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> El trabajador no tiene horas extras asignadas para este período.";
                return;
            }

            DataRow dr = ds.Tables[0].Rows[0];

            hdIdHorasExtra.Value = dr["IDHEXTRAS"].ToString();

            //txtHorasAutorizadas.Text = dr["MONTO"] == DBNull.Value ? "" : dr["MONTO"].ToString();
            txtHorasDiurnas.Text = dr["HEXT_DIURNA"] == DBNull.Value ? "0" : dr["HEXT_DIURNA"].ToString();
            txtHorasFestivas.Text = dr["HEXT_FESTIVA"] == DBNull.Value ? "0" : dr["HEXT_FESTIVA"].ToString();

            ddlMesHoras.SelectedValue = dr["MES"].ToString();
            ddlAnioHoras.SelectedValue = dr["ANIO"].ToString();

            lblTituloHorasExtra.Text = "Editar Horas Extras";
            btnAnularHorasExtra.Visible = true;
            lblResultadoHorasExtra.Text = "";
        }
        catch (Exception ex)
        {
            lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Error al cargar detalle: " + ex.Message;
        }
    }
    #endregion

    #region Buscar Trabajador
    protected void btnBuscarTrabajador_Click(object sender, EventArgs e)
    {
        try
        {
            hdIdUsuario.Value = "";
            hdIdHorasExtra.Value = "0";

            lblTrabajador.Text = "";
            lblCentroTrabajador.Text = "";
            lblMensajeHorasExtra.Text = "";

            if (string.IsNullOrWhiteSpace(txtRutTrabajador.Text))
            {
                lblMensajeHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Debe ingresar el RUT del trabajador.";
                return;
            }

            // Normalizar RUT.
            string rutCompleto = txtRutTrabajador.Text.Trim().Replace(".", "").Replace(" ", "").ToUpper();

            string[] partes = rutCompleto.Split('-');

            if (partes.Length != 2)
            {
                lblMensajeHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Ingrese un RUT válido. Ejemplo: 12345678-9.";
                return;
            }

            int rut;

            if (!int.TryParse(partes[0], out rut))
            {
                lblMensajeHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> La parte numérica del RUT no es válida.";
                return;
            }

            string dvIngresado = partes[1];

            if (dvIngresado.Length != 1)
            {
                lblMensajeHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> El dígito verificador no es válido.";
                return;
            }

            // Validar dígito verificador.
            string dvCalculado = usr.CalcularDV(rut).ToString().ToUpper();

            if (dvIngresado != dvCalculado)
            {
                lblMensajeHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> El RUT ingresado no es válido.";
                return;
            }

            // Consultar trabajador.
            usr.ls_rut = rut.ToString();
            DataSet ds = usr.ConsultarID();
            if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            {
                lblMensajeHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> No se encontró un trabajador con ese RUT.";
                return;
            }

            DataRow dr = ds.Tables[0].Rows[0];
            hdIdUsuario.Value = dr["IDUSUARIO"].ToString();
            txtRutTrabajador.Text = dr["RUT"].ToString() + "-" + dr["DV"].ToString();
            lblTrabajador.Text = (dr["NOMBRE"].ToString() + " " + dr["AP_PATERNO"].ToString() + " " + dr["AP_MATERNO"].ToString()).Trim();

            lblCentroTrabajador.Text = dr.Table.Columns.Contains("CENTRO") ? dr["CENTRO"].ToString() : "";

            lblMensajeHorasExtra.Text = "";

            // Mantener el mes y año seleccionados en el formulario.
            mfCargarDetalleHorasExtra();
            btnBuscarTrabajador.Enabled = false;
            txtRutTrabajador.Enabled = false;
        }
        catch (Exception ex)
        {
            lblMensajeHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Error al buscar trabajador: " + ex.Message;
        }
    }
    #endregion

    #region Edicion y Guardado
    private void mfLimpiarFormularioHorasExtra()
    {
        hdIdUsuario.Value = "";
        hdIdHorasExtra.Value = "0";

        txtRutTrabajador.Text = "";
        txtHorasDiurnas.Text = "0";
        txtHorasFestivas.Text = "0";

        lblTrabajador.Text = "Sin trabajador seleccionado";
        lblCentroTrabajador.Text = "-";

        lblMensajeHorasExtra.Text = "";
        lblResultadoHorasExtra.Text = "";

        lblTituloHorasExtra.Text = "Registrar Horas Extras";

        btnAnularHorasExtra.Visible = false;
        btnBuscarTrabajador.Enabled = true;
        txtRutTrabajador.Enabled = true;
    }
    protected void btnGuardarHorasExtra_Click(object sender, EventArgs e)
    {
        try
        {
            if (string.IsNullOrEmpty(hdIdUsuario.Value))
            {
                lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Primero debe seleccionar un trabajador.";
                return;
            }

            int horasDiurnas;
            int horasFest;

            if (!int.TryParse(txtHorasDiurnas.Text.Trim(), out horasDiurnas) || !int.TryParse(txtHorasFestivas.Text.Trim(), out horasFest))
            {
                lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Ingrese cantidades numéricas válidas para ambos tipos de horas.";
                return;
            }

            if (horasDiurnas < 0 || horasFest < 0)
            {
                lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Las horas no pueden ser negativas.";
                return;
            }

            if (horasDiurnas == 0 && horasFest == 0)
            {
                lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Debe ingresar al menos una hora diurna o festiva.";
                return;
            }

            hext.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
            hext.li_mes = Convert.ToInt32(ddlMesHoras.SelectedValue);
            hext.li_anio = Convert.ToInt32(ddlAnioHoras.SelectedValue);
            //hext.li_monto = horas;
            hext.li_hext_diurna = horasDiurnas;
            hext.li_hext_festiva = horasFest;

            if (hext.mfGuardarHorasExtra())
            {
                lblResultadoHorasExtra.ForeColor = System.Drawing.Color.Green;
                lblResultadoHorasExtra.Text = "<img src='../../imagenes/check.png' width='16px' height='16px'/> Horas extras guardadas correctamente.";

                // Actualizar listado principal.
                mfBuscarHorasExtra();
            }
            else
            {
                lblResultadoHorasExtra.ForeColor = System.Drawing.Color.Red;
                lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> No fue posible guardar las horas extras.";
            }
        }
        catch (Exception ex)
        {
            lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Error al guardar: " + ex.Message;
        }
    }
    protected void btnCancelarHorasExtra_Click(object sender, EventArgs e)
    {
        mfLimpiarFormularioHorasExtra();
        TC_1.ActiveTabIndex = 0;
    }

    protected void btnAnularHorasExtra_Click(object sender, EventArgs e)
    {
        try
        {
            if (string.IsNullOrEmpty(hdIdHorasExtra.Value) ||
                hdIdHorasExtra.Value == "0")
            {
                lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> No existe un registro para anular.";
                return;
            }

            hext.li_idhextras = Convert.ToInt32(hdIdHorasExtra.Value);

            if (hext.mfEliminarHorasExtra())
            {
                mfLimpiarFormularioHorasExtra();
                mfBuscarHorasExtra();

                TC_1.ActiveTabIndex = 0;
            }
            else
            {
                lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> No fue posible anular el registro.";
            }
        }
        catch (Exception ex)
        {
            lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Error al anular: " + ex.Message;
        }
    }
    #endregion

    #region Importar Excel
    protected void btnCargar_Click(object sender, EventArgs e)
    {
        PrepararExcel();
    }
    protected void PrepararExcel()
    {
        if (!fuExcel.HasFile)
        {
            lbMensaje.Text = "Debe seleccionar un archivo Excel.";
            return;
        }

        string extension = Path.GetExtension(fuExcel.FileName).ToLower();

        if (extension != ".xlsx")
        {
            lbMensaje.Text = "Solo se permiten archivos Excel .xlsx.";
            return;
        }

        string carpeta = Server.MapPath("~/TempExcel/");
        string ruta = "";

        try
        {
            if (!Directory.Exists(carpeta))
                Directory.CreateDirectory(carpeta);

            ruta = Path.Combine(carpeta, Guid.NewGuid().ToString() + extension);
            fuExcel.SaveAs(ruta);

            DataTable dt = excel.LeerExcel(ruta);
            if (dt == null || dt.Rows.Count == 0)
            {
                lbMensaje.Text = "El archivo Excel no contiene registros.";
                return;
            }

            string[] columnas =
            {
                "RUT",
                "DV",
                "NOMBRE",
                "HEXT_DIURNA",
                "HEXT_FESTIVA",
                "MES",
                "ANIO"
            };

            string validacion = excel.ValidarColumnas(dt, columnas);

            if (!string.IsNullOrEmpty(validacion))
            {
                lbMensaje.Text = "Estructura incorrecta: " + validacion;
                return;
            }

            excel.mfAgregarColumnasAuxiliaresHoras(dt);

            List<string> errores = excel.mfValidarDatosHorasExtra(dt);

            hext.li_idusuario_sesion = Convert.ToInt32(Session["user"]);

            foreach (DataRow fila in dt.Rows)
            {
                if (Convert.ToString(fila["ESTADO_VALIDACION"]) == "PENDIENTE BD")
                {
                    hext.ValidarFilaHorasExtraExcel(fila);
                }
            }
            // Conservar temporalmente los resultados.
            GuardarDataTableTemporal(dt);

            dgData.DataSource = dt;
            dgData.DataBind();

            pnlBtn.Visible = true;
            ActualizarResumenCarga(dt, 0, 0);
            lbMensaje.Text = errores.Count > 0
                ? "Se encontraron errores. Revise las observaciones antes de guardar."
                : "Validación inicial completada. Pendiente validación contra la base de datos.";
        }
        catch (Exception ex)
        {
            lbMensaje.Text = "Error al procesar Excel: " + ex.Message;
            pnlBtn.Visible = false;
        }
        finally
        {
            if (!string.IsNullOrEmpty(ruta) && File.Exists(ruta))
                File.Delete(ruta);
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

        return "HORAS_EXTRAS_EXCEL_" + ClaveCargaExcel;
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

    private void ActualizarResumenCarga(DataTable dt, int insertados = 0, int actualizados = 0)
    {
        if (dt == null)
        {
            lblResultado.Text = "No existen datos de carga.";
            return;
        }

        int total = dt.Rows.Count;
        int validados = 0;
        int guardados = 0;
        int errores = 0;
        int pendientes = 0;

        foreach (DataRow fila in dt.Rows)
        {
            string estado = Convert.ToString(fila["ESTADO_VALIDACION"]).Trim().ToUpper();

            switch (estado)
            {
                case "VALIDADO":
                    validados++;
                    break;

                case "GUARDADO":
                    guardados++;
                    break;

                case "ERROR":
                    errores++;
                    break;

                case "PENDIENTE BD":
                    pendientes++;
                    break;
            }
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        sb.Append("<p>");
        sb.Append("<b>Total registros:</b> <label class='form-label'>" + total + "</label>,&nbsp;&nbsp;");
        sb.Append("<b>Validados:</b> <label class='form-label'>" + validados + "</label>,&nbsp;&nbsp;");
        sb.Append("<b>Insertados:</b> <label class='form-label'>" + insertados + "</label>,&nbsp;&nbsp;");
        sb.Append("<b>Actualizados:</b> <label class='form-label'>" + actualizados + "</label>,&nbsp;&nbsp;");
        sb.Append("<b>Guardados:</b> <label class='form-label'>" + guardados + "</label>,&nbsp;&nbsp;");
        sb.Append("<b>Con errores:</b> <label class='form-label'>" + errores + "</label>,&nbsp;&nbsp;");
        sb.Append("<b>Pendientes:</b> <label class='form-label'>" + pendientes + "</label>.");
        sb.Append("</p>");
        lblResultado.Text = sb.ToString();
    }
    protected void btnGuardarHoras_Click(object sender, EventArgs e)
    {
        DataTable dt = ObtenerDataTableTemporal();
        if (dt == null || dt.Rows.Count == 0)
        {
            lbMensaje.Text = "La información temporal expiró. Debe cargar nuevamente el Excel.";
            pnlBtn.Visible = false;
            return;
        }

        int guardados = 0;
        int rechazados = 0;
        int pendientes = 0;
        int nuevos = 0;
        int actualizados = 0;

        try
        {
            hext.li_idusuario_sesion = Convert.ToInt32(Session["user"]);
            foreach (DataRow fila in dt.Rows)
            {
                string estado = Convert.ToString(fila["ESTADO_VALIDACION"]);

                // Procesar solamente registros validados.
                if (estado != "VALIDADO")
                    continue;

                try
                {
                    // 1. Revalidar antes de guardar.
                    hext.ValidarFilaHorasExtraExcel(fila);
                    estado = Convert.ToString(fila["ESTADO_VALIDACION"]);
                    if (estado != "VALIDADO")
                    {
                        rechazados++;
                        continue;
                    }
                    // 2. Preparar datos.
                    int idExistente = Convert.ToInt32(fila["IDHEXTRAS"]);
                    hext.li_idhextras = idExistente;
                    hext.li_idusuario = Convert.ToInt32(fila["IDUSUARIO"]);
                    hext.li_hext_diurna = Convert.ToInt32(fila["HEXT_DIURNA"]);
                    hext.li_hext_festiva = Convert.ToInt32(fila["HEXT_FESTIVA"]);
                    hext.li_mes = Convert.ToInt32(fila["MES"]);
                    hext.li_anio = Convert.ToInt32(fila["ANIO"]);
                    // 3. Guardar.
                    int idGenerado = hext.mfGuardarHorasExtraExcel();
                    if (idGenerado <= 0)
                        throw new Exception("No se obtuvo el ID del registro guardado.");
                    // 4. Actualizar resultado.
                    fila["IDHEXTRAS"] = idGenerado;
                    fila["ESTADO_VALIDACION"] = "GUARDADO";
                    if (idExistente > 0)
                    {
                        fila["OBSERVACION"] = "Horas extras actualizadas correctamente. ID: " + idGenerado;

                        actualizados++;
                    }
                    else
                    {
                        fila["OBSERVACION"] = "Horas extras registradas correctamente. ID: " + idGenerado;

                        nuevos++;
                    }
                    guardados++;
                }
                catch (Exception exFila)
                {
                    fila["ESTADO_VALIDACION"] = "ERROR";
                    fila["OBSERVACION"] = "Error al guardar: " + exFila.Message;
                    rechazados++;
                }
            }

            // 5. Contar registros pendientes y errores previos.
            pendientes = dt.Select("ESTADO_VALIDACION = 'PENDIENTE BD'").Length;

            int erroresTotales = dt.Select("ESTADO_VALIDACION = 'ERROR'").Length;

            // 6. Actualizar caché.
            GuardarDataTableEnCache(dt);
            // 7. Actualizar grilla.
            dgData.DataSource = dt;
            dgData.DataBind();
            // 8. Mostrar resumen.
            ActualizarResumenCarga(dt, nuevos, actualizados);

            lbMensaje.Text = "Proceso de carga finalizado.";
            // No permitir guardar nuevamente los registros ya procesados.
            btnGuardarHoras.Enabled = guardados == 0;
        }
        catch (Exception ex)
        {
            lbMensaje.Text = "Error durante el proceso de guardado: " + ex.Message;
        }
    }
    protected void dgData_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        string estado = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "ESTADO_VALIDACION"));

        int indiceObservacion = 8;
        if (estado == "ERROR")
        {
            e.Row.Cells[indiceObservacion].ForeColor = System.Drawing.Color.Red;
            e.Row.Cells[indiceObservacion].Font.Bold = true;
        }
        else if (estado == "GUARDADO")
        {
            e.Row.BackColor = System.Drawing.Color.LightGreen;
        }
    }
    #endregion

    #region Exportar excel
    protected void btnExportarExcel_Click(object sender, EventArgs e)
    {
        DataTable dt = ObtenerDataTableTemporal();
        if (dt == null || dt.Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para exportar.");
            return;
        }

        //excluir columnas
        exc.ColumnasExcluir.Add("IDUSUARIO");
        exc.ColumnasExcluir.Add("IDHEXTRAS");

        //solo formato hora
        //exc.ColumnasSoloFecha.Add("FECHA");

        exc.Exportar(dt, "Resultado_Importar_HH.EE");
    }

    protected void btnPlantilla_Click(object sender, EventArgs e)
    {
        string ruta = Server.MapPath("~/contenido/Plantillas/Plantilla_Horas_Extra.xlsx");

        if (!System.IO.File.Exists(ruta))
        {
            mens.mensaje(Page, "No se encontró la plantilla de Permisos.");
            return;
        }
        Response.Clear();
        Response.ClearHeaders();
        Response.ClearContent();
        Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        Response.AddHeader("Content-Disposition", "attachment; filename=Plantilla_Horas_Extra.xlsx");
        Response.WriteFile(ruta);

        Response.End();
    }
    #endregion
}
