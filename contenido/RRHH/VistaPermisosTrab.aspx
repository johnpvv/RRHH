<%@ Page Language="C#" AutoEventWireup="true" CodeFile="VistaPermisosTrab.aspx.cs" Inherits="contenido_RRHH_VistaPermisosTrab" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <link href="../../css/EstiloRRHH.css" rel="stylesheet" />
    <title>Mis Permisos</title>
    <script type="text/javascript">
        function mostrarSpinner() {
            var spinner = document.getElementById('spinnerCarga');
            if (spinner) spinner.style.display = 'flex';
        }
    </script>
</head>
<body>
    <form id="form1" runat="server">
        <p class="textoTitLeft">Mis Permisos</p>
        <table style="width: 100%; margin-bottom: 10px;" class="no-imprimir">
            <tr>
                <td style="width: 70px;" class="textoNorm">Desde:</td>
                <td style="width: 100px;">
                    <asp:TextBox ID="txtFechaDesde" runat="server"
                        CssClass="form-control"
                        TextMode="Date"
                        Width="150px" />
                </td>
                <td style="width: 70px;" class="textoNorm">Hasta:</td>
                <td style="width: 120px;">
                    <asp:TextBox ID="txtFechaHasta" runat="server"
                        CssClass="form-control"
                        TextMode="Date"
                        Width="150px" />
                </td>
                <td>
                    <asp:Button ID="btnBuscar" runat="server"
                        Text="Buscar"
                        CssClass="BotonPortalAzul"
                        OnClick="btnBuscar_Click"
                        OnClientClick="mostrarSpinner();" />
                </td>
            </tr>
        </table>
        <div>
            <asp:GridView ID="dgData" runat="server"
                AutoGenerateColumns="False"
                Width="100%"
                CssClass="GridGral"
                GridLines="None"
                CellPadding="6"
                EmptyDataText="No existen permisos registrados para el período seleccionado."
                EmptyDataRowStyle-CssClass="textoEmpty">
                <Columns>
                    <asp:BoundField DataField="TIPO_PERMISO"
                        HeaderText="Tipo de permiso"
                        ItemStyle-CssClass="textoGrid" />
                    <asp:BoundField DataField="FECHA_INI"
                        HeaderText="Desde"
                        DataFormatString="{0:dd/MM/yyyy}"
                        ItemStyle-CssClass="textoGridBold" />
                    <asp:BoundField DataField="FECHA_FIN"
                        HeaderText="Hasta"
                        DataFormatString="{0:dd/MM/yyyy}"
                        ItemStyle-CssClass="textoGridBold" />
                    <asp:BoundField DataField="HINICIO"
                        HeaderText="Hora inicio"
                        DataFormatString="{0:HH:mm}"
                        ItemStyle-CssClass="textoGrid" />
                    <asp:BoundField DataField="HTERMINO"
                        HeaderText="Hora término"
                        DataFormatString="{0:HH:mm}"
                        ItemStyle-CssClass="textoGrid" />
                    <asp:BoundField DataField="DIAS"
                        HeaderText="Días"
                        DataFormatString="{0:N1}"
                        ItemStyle-CssClass="textoGridBold" />
                    <asp:BoundField DataField="ESTADO"
                        HeaderText="Estado"
                        ItemStyle-CssClass="textoGrid" />
                    <asp:BoundField DataField="F_H_CREACION"
                        HeaderText="Fecha registro"
                        DataFormatString="{0:dd/MM/yyyy}"
                        ItemStyle-CssClass="textoGrid" />
                </Columns>
                <HeaderStyle CssClass="GridGralHeader" />
                <RowStyle CssClass="GridGralRow" />
                <AlternatingRowStyle CssClass="GridGralAltRow" />
            </asp:GridView>
        </div>
        <br />
        <table style="width: 100%; margin-bottom: 10px;" class="no-imprimir">
            <tr>
                <td align="center">
                    <asp:Button ID="btnExportar"
                        runat="server"
                        Text="Exportar Excel"
                        CssClass="BotonPortalVerde"
                        OnClick="btnExportar_Click" />
                    &nbsp;
                    <asp:Button ID="btnGenerarPDF"
                        runat="server"
                        Text="Generar PDF Permisos"
                        CssClass="BotonPortalAmarillo"
                        OnClick="btnGenerarPDF_Click" />
                    &nbsp;       
                    <asp:Button ID="btnVolver" runat="server"
                        Text="Volver"
                        CssClass="BotonPortalGris"
                        OnClick="btnVolver_Click" />
                </td>
            </tr>
        </table>
        <div id="spinnerCarga" class="spinner-overlay"
            style="display: none;">
            <div class="spinner"></div>
            <div class="spinner-text">
                Cargando Datos, Favor Espere...           
            </div>
        </div>
    </form>
</body>
</html>
