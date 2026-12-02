using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class contenido_Reportes_RepMarcaCentro : System.Web.UI.Page
{
    Mensaje mens = new Mensaje();
    ClassTrabajadores usr = new ClassTrabajadores();
    ClassTurnos tur = new ClassTurnos();
    ClassReportes rep = new ClassReportes();
    //ClassHorarios hor = new ClassHorarios();
    ClassReloj rlj = new ClassReloj();
    //ClassFeriado fer = new ClassFeriado();
    ClassExcelExportar excel = new ClassExcelExportar();
    ClassPDF pdf = new ClassPDF();
    //private HashSet<DateTime> feriados = new HashSet<DateTime>();
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            CargarMeses();
            CargarAnios();
            CargarCentrosAdmin();
            //InicializarRelojAdmin();
            ddlOrden.SelectedValue = "FECHA";
            dgReporte.DataSource = null;
            dgReporte.DataBind();
            lblTotal.Text = "0";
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
    //private void CargarFeriados()
    //{
    //    fer.ls_anio = ddlAnio.SelectedValue;
    //    DataSet ds = fer.mfBuscar();
    //    feriados.Clear();
    //    if (ds == null || ds.Tables.Count == 0) return;
    //    foreach (DataRow dr in ds.Tables[0].Rows)
    //    {
    //        DateTime fechaVal;
    //        if (DateTime.TryParse(dr["FECHA"].ToString(), out fechaVal))
    //            feriados.Add(fechaVal.Date);
    //    }
    //}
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
    private void CargarRelojesCentro()
    {
        rlj.ls_unidad = ddlCentro.SelectedValue;

        ddlReloj.DataSource = rlj.mfBuscarRelojesCentro();
        ddlReloj.DataTextField = "DESCRIPCION";
        ddlReloj.DataValueField = "IDRELOJ";
        ddlReloj.DataBind();

        ddlReloj.Items.Insert(0, new ListItem("-- Todos los relojes --", "0"));
    }
    private void MostrarMensaje(string mensaje)
    {
        lblMensaje.Text = "<img src='../../imagenes/exclam.png' width='16px' height='16px'/> " + mensaje;
        lblMensaje.Visible = true;
        VaciarGrid();
    }

    private void LimpiarMensaje()
    {
        lblMensaje.Text = "";
        lblMensaje.Visible = false;
    }

    protected void ddlCentro_SelectedIndexChanged(object sender, EventArgs e)
    {
        CargarRelojesCentro();
        BuscarReporte();
    }
    protected void btnVolver_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/contenido/frmblksiab.aspx");
    }
    protected void ddlMes_SelectedIndexChanged(object sender, EventArgs e)
    {
        BuscarReporte();
    }
    protected void ddlOrden_SelectedIndexChanged(object sender, EventArgs e)
    {
        BuscarReporte();
    }

    protected void ddlAnio_SelectedIndexChanged(object sender, EventArgs e)
    {
        BuscarReporte();
    }
    protected void ddlReloj_SelectedIndexChanged(object sender, EventArgs e)
    {
        BuscarReporte();
    }
    #endregion

    #region Reporte Marcas Centro
    private void BuscarReporte()
    {
        LimpiarMensaje();
        if (ddlCentro.SelectedValue == "0")
        {
            MostrarMensaje("Debe seleccionar un centro.");
            return;
        }

        if (string.IsNullOrEmpty(ddlMes.SelectedValue) || string.IsNullOrEmpty(ddlAnio.SelectedValue))
        {
            MostrarMensaje("Debe seleccionar el mes y año del reporte.");
            return;
        }

        try
        {
            DataTable dt = ObtenerDatosReporte();
            dgReporte.PageIndex = 0;
            CargarGrid(dt);
            lblTotal.Text = dt.Rows.Count.ToString();

            if (dt.Rows.Count == 0)
            {
                MostrarMensaje("No se encontraron marcaciones con los filtros aplicados.");
                VaciarGrid();
            }
        }
        catch (Exception ex)
        {
            VaciarGrid();
            lblTotal.Text = "0";
            MostrarMensaje(ex.Message);
        }
    }
    private DataTable ObtenerDatosReporte()
    {
        rep.li_centro = Convert.ToInt32(ddlCentro.SelectedValue);
        rep.li_mes = Convert.ToInt32(ddlMes.SelectedValue);
        rep.li_anio = Convert.ToInt32(ddlAnio.SelectedValue);
        rep.ls_rut = txtRut.Text.Trim();
        rep.ls_nombre = txtNombre.Text.Trim();
        rep.ls_codigo_reloj = txtCodigoReloj.Text.Trim();
        rep.li_idreloj = null;
        if (ddlReloj.SelectedValue != "0" && !string.IsNullOrEmpty(ddlReloj.SelectedValue))
        {
            rep.li_idreloj = Convert.ToInt32(ddlReloj.SelectedValue);
        }
        rep.ls_orden = ddlOrden.SelectedValue;
        DataSet ds = rep.mfRepMarcaCentro();
        if (rep.lb_error)
            throw new Exception(rep.ls_mensaje);

        if (ds == null || ds.Tables.Count == 0)
            return new DataTable();
        return ds.Tables[0];
    }
    private void CargarGrid(DataTable dt)
    {
        dgReporte.DataSource = dt;
        dgReporte.DataBind();
        pnlResultado.Visible = true;
    }
    private void VaciarGrid()
    {
        dgReporte.DataSource = null;
        dgReporte.DataBind();
        pnlResultado.Visible = false;
    }

    protected void btnBuscar_Click(object sender, EventArgs e)
    {
        BuscarReporte();
    }

    protected void dgReporte_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        try
        {
            DataTable dt = ObtenerDatosReporte();
            dgReporte.PageIndex = e.NewPageIndex;
            CargarGrid(dt);
        }
        catch (Exception ex)
        {
            MostrarMensaje(ex.Message);
        }
    }
    protected void btnLimpiar_Click(object sender, EventArgs e)
    {
        LimpiarMensaje();

        txtRut.Text = "";
        txtNombre.Text = "";
        txtCodigoReloj.Text = "";

        if (ddlCentro.Items.FindByValue("0") != null)
            ddlCentro.SelectedValue = "0";

        ddlMes.SelectedValue = DateTime.Now.Month.ToString();
        ddlAnio.SelectedValue = DateTime.Now.Year.ToString();
        ddlOrden.SelectedValue = "FECHA";
        if (ddlReloj.Items.FindByValue("0") != null)
            ddlReloj.SelectedValue = "0";

        Session["dtRepMarcaCentro"] = null;
        dgReporte.DataSource = null;
        dgReporte.DataBind();
        dgReporte.PageIndex = 0;
        lblTotal.Text = "0";
    }
    #endregion
    #region Exportar Excel
    protected void btnExportarExcel_Click(object sender, EventArgs e)
    {
        LimpiarMensaje();

        if (ddlCentro.SelectedValue == "0" || string.IsNullOrEmpty(ddlMes.SelectedValue) || string.IsNullOrEmpty(ddlAnio.SelectedValue))
        {
            MostrarMensaje("Debe seleccionar centro, mes y año.");
            return;
        }
        try
        {
            DataTable dt = ObtenerDatosReporte();
            if (dt.Rows.Count == 0)
            {
                MostrarMensaje("No existen registros para exportar.");
                return;
            }
            excel.Exportar(dt, "reporte_Marcas_" + ddlMes.SelectedValue + "_" + ddlAnio.SelectedValue);
        }
        catch (Exception ex)
        {
            MostrarMensaje(ex.Message);
        }
    }
    #endregion

    #region PDF
    protected void btnExportarPDF_Click(object sender, EventArgs e)
    {
        LimpiarMensaje();

        if (ddlCentro.SelectedValue == "0" || string.IsNullOrEmpty(ddlMes.SelectedValue) || string.IsNullOrEmpty(ddlAnio.SelectedValue))
        {
            MostrarMensaje("Debe seleccionar centro, mes y año.");
            return;
        }
        try
        {
            DataTable dt = ObtenerDatosReporte();
            if (dt.Rows.Count == 0)
            {
                MostrarMensaje("No existen registros para exportar.");
                return;
            }
            //setear variables para informe
            pdf.Titulo = "Listado de Marcaciones por Centro";
            pdf.Subtitulo = "Nombre: " + txtNombre.Text.ToUpper() + "\nRUT: " + txtRut.Text.ToUpper() + "\nPeríodo: " + ddlMes.SelectedItem + " " + ddlAnio.SelectedValue + "\n----------------------------";
            pdf.SubtituloNeg = "Filtros Adicionales:";
            pdf.OrientacionHorizontal = false;
            pdf.MostrarFecha = true;
            pdf.MostrarNumeracion = true;
            pdf.MargenInferior = 32f;

            //configurar columnas formato fecha hora
            pdf.ColumnasFechaHora.Add("Fecha y hora");

            //configurar ancho columnas
            pdf.AnchosColumnas.Add("Trabajador", 30f);
            pdf.AnchosColumnas.Add("Observaciones", 24f);
            pdf.AnchosColumnas.Add("Fecha y hora", 14f);
            pdf.AnchosColumnas.Add("RUT", 16f);
            pdf.AnchosColumnas.Add("Código reloj", 16f);
            pdf.AnchosColumnas.Add("Centro", 25f);
            pdf.AnchosColumnas.Add("Marca en otro centro", 11f);

            //generar nombre archivo y descargar
            pdf.ExportarDataTable(Response, dt, "Reporte_Marcas_" + ddlMes.SelectedValue + "_" + ddlAnio.SelectedValue);
        }
        catch (Exception ex)
        {
            MostrarMensaje(ex.Message);
        }
    }
    #endregion
}