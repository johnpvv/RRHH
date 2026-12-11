using System;
using System.Data;
using System.Web.UI;

public partial class contenido_RRHH_VistaPermisosTrab : System.Web.UI.Page
{
    ClassPermisos per = new ClassPermisos();
    ClassTurnos tur = new ClassTurnos();
    ClassTrabajadores usr = new ClassTrabajadores();
    Mensaje mens = new Mensaje();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            IniciarFechas();
            CargarPermisos();
        }
    }
    protected void IniciarFechas()
    {
        txtFechaDesde.Text = new DateTime(DateTime.Now.Year, 1, 1).ToString("yyyy-MM-dd");
        txtFechaHasta.Text = new DateTime(DateTime.Now.Year, 12, 31).ToString("yyyy-MM-dd");
    }
    private void CargarPermisos()
    {
        // Identificar al trabajador conectado.
        usr.ls_rut = Session["rut"].ToString();
        int idUsuario = Convert.ToInt32(usr.mfDevuelveID());
        // Configurar búsqueda usando ClassPermisos.
        per.li_idpermiso = 0;
        per.li_idusuario = idUsuario;
        per.li_idusuario_web = Convert.ToInt32(Session["user"].ToString());
        per.li_idtipopermiso = 0;
        per.li_idcentro = 0;
        per.li_idestado = null;
        per.ls_rut = "";
        per.ls_nombre = "";
        per.ld_fecha_ini = string.IsNullOrEmpty(txtFechaDesde.Text) ? (DateTime?)null : Convert.ToDateTime(txtFechaDesde.Text);
        per.ld_fecha_fin = string.IsNullOrEmpty(txtFechaHasta.Text) ? (DateTime?)null : Convert.ToDateTime(txtFechaHasta.Text);

        DataSet ds = per.mfBuscarPermisos();

        if (per.lb_error)
        {
            dgData.DataSource = null;
            dgData.DataBind();

            mens.mensaje(Page, per.ls_mensaje);
            return;
        }

        if (ds != null && ds.Tables.Count > 0)
        {
            dgData.DataSource = ds.Tables[0];
            dgData.DataBind();
        }
        else
        {
            dgData.DataSource = null;
            dgData.DataBind();
        }
    }

    protected void btnBuscar_Click(object sender, EventArgs e)
    {
        CargarPermisos();
    }

    protected void ddlMes_SelectedIndexChanged(object sender, EventArgs e)
    {
        CargarPermisos();
    }

    protected void ddlAnio_SelectedIndexChanged(object sender, EventArgs e)
    {
        CargarPermisos();
    }

    protected void btnVolver_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/contenido/frmblksiab.aspx");
    }
    #region Exportar
    protected void btnExportar_Click(object sender, EventArgs e)
    {
        ClassExcelExportar excel = new ClassExcelExportar();
        usr.ls_rut = Session["rut"].ToString();
        int idUsuario = Convert.ToInt32(usr.mfDevuelveID());
        // Configurar búsqueda usando ClassPermisos.
        per.li_idpermiso = 0;
        per.li_idusuario = idUsuario;
        per.li_idusuario_web = Convert.ToInt32(Session["user"].ToString());
        per.li_idtipopermiso = 0;
        per.li_idcentro = 0;
        per.li_idestado = null;
        per.ls_rut = "";
        per.ls_nombre = "";
        per.ld_fecha_ini = string.IsNullOrEmpty(txtFechaDesde.Text) ? (DateTime?)null : Convert.ToDateTime(txtFechaDesde.Text);
        per.ld_fecha_fin = string.IsNullOrEmpty(txtFechaHasta.Text) ? (DateTime?)null : Convert.ToDateTime(txtFechaHasta.Text);

        DataSet ds = per.mfBuscarPermisos();

        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para exportar.");
            return;
        }
        //excluir columnas
        excel.ColumnasExcluir.Add("IDPERMISO");
        excel.ColumnasExcluir.Add("IDUSUARIO");
        excel.ColumnasExcluir.Add("RUT");
        excel.ColumnasExcluir.Add("DV");
        excel.ColumnasExcluir.Add("CENTRO");
        excel.ColumnasExcluir.Add("IDTIPOPERMISO");
        excel.ColumnasExcluir.Add("IDESTADO");
        //solo formato hora
        excel.ColumnasSoloHora.Add("HINICIO");
        excel.ColumnasSoloHora.Add("HTERMINO");
        excel.ColumnasSoloFecha.Add("FECHA_INI");
        excel.ColumnasSoloFecha.Add("FECHA_FIN");

        excel.Exportar(ds, "Listado_Permisos_" + Session["rut"].ToString());
    }
    protected void btnGenerarPDF_Click(object sender, EventArgs e)
    {
        ClassPDF pdf = new ClassPDF();
        usr.ls_rut = Session["rut"].ToString();
        int idUsuario = Convert.ToInt32(usr.mfDevuelveID());
        // Configurar búsqueda usando ClassPermisos.
        per.li_idpermiso = 0;
        per.li_idusuario = idUsuario;
        per.li_idusuario_web = Convert.ToInt32(Session["user"].ToString());
        per.li_idtipopermiso = 0;
        per.li_idcentro = 0;
        per.li_idestado = null;
        per.ls_rut = "";
        per.ls_nombre = "";
        per.ld_fecha_ini = string.IsNullOrEmpty(txtFechaDesde.Text) ? (DateTime?)null : Convert.ToDateTime(txtFechaDesde.Text);
        per.ld_fecha_fin = string.IsNullOrEmpty(txtFechaHasta.Text) ? (DateTime?)null : Convert.ToDateTime(txtFechaHasta.Text);

        DataSet ds = per.mfBuscarPermisos();
        if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            mens.mensaje(Page, "No existen datos para exportar.");
            return;
        }

        //setear variables para informe
        pdf.Titulo = "Permisos por Trabajador";
        pdf.Subtitulo = "Nombre: " + Session["nombre"].ToString() + "\nRUT: " + Session["rut"].ToString();
        pdf.SubtituloNeg = "Periodo: " + Convert.ToDateTime(txtFechaDesde.Text).ToString("dd/MM/yyyy") + " al " + Convert.ToDateTime(txtFechaHasta.Text).ToString("dd/MM/yyyy");
        pdf.OrientacionHorizontal = false;
        pdf.MostrarFecha = true;
        pdf.MostrarNumeracion = true;
        //columnas excluir
        pdf.ColumnasExcluir.Add("IDPERMISO");
        pdf.ColumnasExcluir.Add("IDUSUARIO");
        pdf.ColumnasExcluir.Add("RUT");
        pdf.ColumnasExcluir.Add("DV");
        pdf.ColumnasExcluir.Add("CENTRO");
        pdf.ColumnasExcluir.Add("IDTIPOPERMISO");
        pdf.ColumnasExcluir.Add("IDESTADO");
        //solo formato hora
        pdf.ColumnasSoloHora.Add("HINICIO");
        pdf.ColumnasSoloHora.Add("HTERMINO");

        //configurar ancho columnas
        pdf.AnchosColumnas.Add("RUT_C", 18f);
        pdf.AnchosColumnas.Add("TIPO_PERMISO", 20f);
        pdf.AnchosColumnas.Add("ESTADO", 16f);
        pdf.AnchosColumnas.Add("HINICIO", 14f);
        pdf.AnchosColumnas.Add("HTERMINO", 14f);
        pdf.AnchosColumnas.Add("F_H_CREACION", 16f);

        //generar nombre archivo y descargar
        pdf.ExportarDataTable(Response, ds.Tables[0], "Listado_Permisos" + "_" + Session["rut"].ToString());
    }
    #endregion
}

