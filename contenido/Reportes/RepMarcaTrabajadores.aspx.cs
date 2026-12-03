using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class contenido_Reportes_RepMarcaTrabajadores : System.Web.UI.Page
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
    //private void CargarTrabajadoresMarcas()
    //{
    //    rlj.ls_mes = this.ddlMes.SelectedValue;
    //    rlj.ls_anio = this.ddlAnio.SelectedValue;
    //    rlj.ls_nombre = this.txtBuscarTrab.Text.Trim();
    //    rlj.ls_unidad = this.ddlCentro.SelectedValue;
    //    // Validar que se haya seleccionado un centro
    //    if (string.IsNullOrEmpty(ddlCentro.SelectedValue) || ddlCentro.SelectedValue == "0")
    //    {
    //        mens.mensaje(Page, "Debe seleccionar un centro antes de buscar las marcaciones.");
    //        return;
    //    }
    //    DataSet ds = rlj.mfBuscarTrabajadoresMarcas();
    //    if (ds != null && ds.Tables.Count > 0)
    //    {
    //        DataView dv = ds.Tables[0].DefaultView;
    //        dv.Sort = OrdenTrabajadores;
    //        dgTrabajadores.DataSource = dv;
    //        dgTrabajadores.DataBind();
    //        lblTotalTrab.Text = ds.Tables[0].Rows.Count.ToString();
    //        //divDetalleMarcas.Visible = false;
    //    }
    //    else
    //    {
    //        dgTrabajadores.DataSource = null;
    //        dgTrabajadores.DataBind();
    //        //divDetalleMarcas.Visible = false;
    //    }
    //}
    private void CargarTrabajadoresMarcas()
    {
        if (string.IsNullOrEmpty(ddlCentro.SelectedValue) || ddlCentro.SelectedValue == "0")
        {
            mens.mensaje(Page, "Debe seleccionar un centro antes de buscar las marcaciones.");
            return;
        }

        DataTable dt = ObtenerTrabajadoresMarcas();

        if (dt != null && dt.Rows.Count > 0)
        {
            dgTrabajadores.DataSource = dt;
            dgTrabajadores.DataBind();

            lblTotalTrab.Text = dt.Rows.Count.ToString();
        }
        else
        {
            dgTrabajadores.DataSource = null;
            dgTrabajadores.DataBind();

            lblTotalTrab.Text = "0";
        }
    }
    private DataTable ObtenerTrabajadoresMarcas()
    {
        rlj.ls_mes = this.ddlMes.SelectedValue;
        rlj.ls_anio = this.ddlAnio.SelectedValue;
        rlj.ls_nombre = this.txtBuscarTrab.Text.Trim();
        rlj.ls_unidad = this.ddlCentro.SelectedValue;

        DataSet ds = rlj.mfBuscarTrabajadoresMarcas();

        if (ds != null && ds.Tables.Count > 0)
        {
            DataView dv = ds.Tables[0].DefaultView;
            dv.Sort = OrdenTrabajadores;

            return dv.ToTable();
        }

        return new DataTable();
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

    protected void dgTrabajadores_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        dgTrabajadores.PageIndex = e.NewPageIndex;
        CargarTrabajadoresMarcas();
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
    #endregion

    #region PDF
    protected void btnExportarPDFLista_Click(object sender, EventArgs e)
    {
        generaPDFLista();
    }
    private void generaPDFLista()
    {
        // Limpiar colecciones para evitar acumular datos de exportaciones anteriores
        pdf.TablasAdicionales.Clear();
        pdf.TitulosTablasAdicionales.Clear();
        pdf.ColumnasExcluir.Clear();
        pdf.ColumnasSoloHora.Clear();
        pdf.AnchosColumnas.Clear();
        pdf.InformacionAdicional.Clear();
        int i = 1;
        List<string> trabajadoresConError = new List<string>();
        bool hayDatos = false;

        DataTable dtTrabajadores = ObtenerTrabajadoresMarcas();

        if (dtTrabajadores == null || dtTrabajadores.Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen trabajadores para generar el reporte.");
            return;
        }
        // Recorrer trabajadores del listado
        foreach (DataRow fila in dtTrabajadores.Rows)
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
                DataSet ds = rlj.mfCalcularHorasTrabajador();
                if (ds == null || ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
                    continue;

                pdf.TablasAdicionales.Add(ds.Tables[0]);
                pdf.TitulosTablasAdicionales.Add(i +".1) Detalle diario: " + nombre + " - RUT: " + rut);

                pdf.TablasAdicionales.Add(ds.Tables[1]);
                pdf.TitulosTablasAdicionales.Add(i +".2) Resumen del Período: " + nombre + " - RUT: " + rut);

                hayDatos = true;
                i++;
            }
            catch (Exception ex)
            {
                trabajadoresConError.Add("- "+nombre + " - " + rut + ": " + ex.Message);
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
            pdf.InformacionAdNeg.Add("TRABAJADORES NO CALCULADOS:");
            foreach (string error in trabajadoresConError)
            {
                pdf.InformacionAdicional.Add(error);
            }
        }
        //setear variables para informe
        pdf.Titulo = "Reporte Detallado de Horas por Trabajador";
        pdf.Subtitulo = "Período: " + ddlMes.SelectedItem + " " + ddlAnio.SelectedValue;

        // Configuración del informe
        pdf.MostrarFecha = true;
        pdf.MostrarNumeracion = true;
        pdf.OrientacionHorizontal = true;
        pdf.MostrarTablaPrincipal = false;//para ocultar tabla de detalle principal, y dejar listado por trabajador
        pdf.MargenInferior = 35f;

        // Columnas a excluir
        pdf.ColumnasExcluir.Add("IDUSUARIO");
        pdf.ColumnasExcluir.Add("RUT");
        pdf.ColumnasExcluir.Add("EXIGE_JORNADA");
        pdf.ColumnasExcluir.Add("MINUTOS_TRABAJADOS");
        pdf.ColumnasExcluir.Add("MINUTOS_ATRASO");
        pdf.ColumnasExcluir.Add("MINUTOS_EXTRAS_DIURNAS");
        pdf.ColumnasExcluir.Add("MINUTOS_EXTRAS_FESTIVAS");
        pdf.ColumnasExcluir.Add("IDTURNOS");

        pdf.ColumnasExcluir.Add("TOTAL_MINUTOS_TRABAJADOS");
        pdf.ColumnasExcluir.Add("TOTAL_HORAS_TRABAJADAS");
        pdf.ColumnasExcluir.Add("TOTAL_MINUTOS_ATRASO");
        pdf.ColumnasExcluir.Add("TOTAL_MINUTOS_EXTRAS");
        pdf.ColumnasExcluir.Add("TOTAL_MINUTOS_EXTRAS_DIURNAS");
        pdf.ColumnasExcluir.Add("TOTAL_MINUTOS_EXTRAS_FESTIVAS");

        // Formato fecha y hora
        pdf.ColumnasSoloHora.Add("HORA_ENTRADA_TURNO");
        pdf.ColumnasSoloHora.Add("HORA_SALIDA_TURNO");
        pdf.ColumnasSoloHora.Add("ENTRADA_REAL");
        pdf.ColumnasSoloHora.Add("SALIDA_REAL");

        // Ancho columnas
        pdf.AnchosColumnas.Add("DIA", 15f);
        pdf.AnchosColumnas.Add("FECHA", 18f);

        // Generar PDF
        pdf.ExportarDataTable(Response, pdf.TablasAdicionales[0], "Listado_Calculo_Horas_" + ddlMes.SelectedValue + "_" + ddlAnio.SelectedValue);

    }
    #endregion
}