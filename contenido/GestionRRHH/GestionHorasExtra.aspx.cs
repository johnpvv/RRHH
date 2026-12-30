using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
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
    ClassExcelExportar excel = new ClassExcelExportar();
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
        ddlMesHoras.SelectedValue = ddlMes.SelectedValue;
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
                txtHorasAutorizadas.Text = "";
                lblTituloHorasExtra.Text = "Registrar Horas Extras";
                btnAnularHorasExtra.Visible = false;

                lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> El trabajador no tiene horas extras asignadas para este período.";
                return;
            }

            DataRow dr = ds.Tables[0].Rows[0];

            hdIdHorasExtra.Value = dr["IDHEXTRAS"].ToString();

            txtHorasAutorizadas.Text = dr["MONTO"] == DBNull.Value ? "" : dr["MONTO"].ToString();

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
        txtHorasAutorizadas.Text = "";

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

            int horas;

            if (!int.TryParse(txtHorasAutorizadas.Text.Trim(), out horas) || horas <= 0)
            {
                lblResultadoHorasExtra.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> Ingrese una cantidad de horas mayor que cero.";
                return;
            }

            hext.li_idusuario = Convert.ToInt32(hdIdUsuario.Value);
            hext.li_mes = Convert.ToInt32(ddlMesHoras.SelectedValue);
            hext.li_anio = Convert.ToInt32(ddlAnioHoras.SelectedValue);
            hext.li_monto = horas;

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

    }

    protected void btnGuardarHoras_Click(object sender, EventArgs e)
    {

    }


    protected void dgData_RowDataBound(object sender, GridViewRowEventArgs e)
    {

    }
    #endregion
    #region Exportar excel
    protected void btnExportarExcel_Click(object sender, EventArgs e)
    {

    }

    protected void btnPlantilla_Click(object sender, EventArgs e)
    {

    }
    #endregion
}