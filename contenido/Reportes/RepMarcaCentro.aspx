<%@ Page Language="C#" AutoEventWireup="true" CodeFile="RepMarcaCentro.aspx.cs" Inherits="contenido_Reportes_RepMarcaCentro" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <title>Reporte de Marcas por Centro</title>
    <link href="~/css/EstiloRRHH.css" rel="stylesheet" />

    <script type="text/javascript">
        function mostrarSpinner() {
            var spinner = document.getElementById('spinnerCarga');
            if (spinner) {
                spinner.style.display = 'flex';
            }
        }

        var pdfEnProceso = false;
        function iniciarExportacionPDF(boton) {

            // Evitar múltiples clics
            if (pdfEnProceso) {
                return false;
            }

            pdfEnProceso = true;

            // Informar al usuario
            boton.style.opacity = "0.5";

            // No deshabilitamos físicamente el botón. Dejamos que WebForms ejecute el postback.
            return true;
        }
    </script>
</head>
<body>
    <form id="form1" runat="server">
        <asp:ScriptManager ID="TS_1" runat="server" EnableScriptGlobalization="True">
        </asp:ScriptManager>
        <div class="bloque">
            <div class="titulo-seccion">
                Reporte de Marcaciones por Centro           
            </div>
            <div class="filtros-grid">
                <div class="campo">
                    <label>Año:</label>
                    <asp:DropDownList ID="ddlAnio" runat="server" Width="100px"
                        CssClass="form-control"
                        AutoPostBack="true"
                        OnSelectedIndexChanged="ddlAnio_SelectedIndexChanged"
                        onchange="mostrarSpinner();">
                    </asp:DropDownList>
                </div>
                <div class="campo">
                    <label>Mes:</label>
                    <asp:DropDownList ID="ddlMes" runat="server" Width="150px"
                        CssClass="form-control"
                        AutoPostBack="true"
                        OnSelectedIndexChanged="ddlMes_SelectedIndexChanged"
                        onchange="mostrarSpinner();">
                    </asp:DropDownList>
                </div>
                <div class="campo">
                    <label>Centro / Unidad:</label>
                    <asp:DropDownList ID="ddlCentro" runat="server" CssClass="form-control"
                        AutoPostBack="true" Width="350px"
                        OnSelectedIndexChanged="ddlCentro_SelectedIndexChanged" onchange="mostrarSpinner();">
                    </asp:DropDownList>
                </div>
                <div class="campo">
                    <label>Reloj:</label>
                    <asp:DropDownList ID="ddlReloj" runat="server"
                        CssClass="form-control"
                        Width="250px" AutoPostBack="true"
                        OnSelectedIndexChanged="ddlReloj_SelectedIndexChanged" onchange="mostrarSpinner();">
                    </asp:DropDownList>
                </div>
            </div>
            <div class="filtros-grid">
                <div class="campo">
                    <label>RUT:</label>
                    <asp:TextBox ID="txtRut" runat="server"
                        CssClass="form-control"
                        Width="150px"
                        MaxLength="20" />
                </div>
                <div class="campo">
                    <label>Trabajador:</label>
                    <asp:TextBox ID="txtNombre" runat="server"
                        CssClass="form-control"
                        Width="200px"
                        MaxLength="100" />
                </div>
                <div class="campo">
                    <label>Código reloj:</label>
                    <asp:TextBox ID="txtCodigoReloj" runat="server"
                        CssClass="form-control"
                        Width="150px"
                        MaxLength="50" />
                </div>
                <div class="campo">
                    <label>Ordenar por:</label>
                    <asp:DropDownList ID="ddlOrden" runat="server"
                        CssClass="form-control"
                        AutoPostBack="true" Width="180px"
                        OnSelectedIndexChanged="ddlOrden_SelectedIndexChanged" onchange="mostrarSpinner();">
                        <asp:ListItem Value="FECHA">Fecha y hora</asp:ListItem>
                        <asp:ListItem Value="TRABAJADOR">Trabajador</asp:ListItem>
                        <asp:ListItem Value="RUT">RUT</asp:ListItem>
                        <asp:ListItem Value="CODIGO_RELOJ">Código reloj</asp:ListItem>
                        <asp:ListItem Value="IDRELOJ">Reloj</asp:ListItem>
                        <asp:ListItem Value="TIPO">Tipo de marca</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div class="campo">
                    <label>&nbsp;</label>
                    <asp:Button ID="btnBuscar" runat="server"
                        Text="Buscar"
                        CssClass="BotonPortalAzul"
                        OnClick="btnBuscar_Click"
                        OnClientClick="mostrarSpinner();" />
                </div>
                <div class="campo">
                    <label>&nbsp;</label>
                    <asp:Button ID="btnLimpiar" runat="server"
                        Text="Limpiar"
                        CssClass="BotonPortalGris"
                        CausesValidation="false"
                        OnClick="btnLimpiar_Click" />
                </div>
            </div>
            <div class="campo">
                <asp:Label ID="lblMensaje" runat="server" Visible="false" CssClass="titulo-seccion" />
            </div>
        </div>
        <asp:Panel ID="pnlResultado" runat="server" Visible="false">
            <div class="bloque">
                <div class="titulo-seccion">
                    Marcaciones Encontradas:
                (<asp:Label ID="lblTotal" runat="server" Text="0" />)           
                </div>
                <div class="campo">
                    <asp:GridView ID="dgReporte" runat="server"
                        AutoGenerateColumns="False"
                        Width="100%"
                        CssClass="grid-reloj"
                        GridLines="None"
                        AllowPaging="True"
                        PageSize="30"
                        EmptyDataText="No se han encontrado marcaciones con los filtros aplicados"
                        EmptyDataRowStyle-CssClass="textoEmpty"
                        OnPageIndexChanging="dgReporte_PageIndexChanging">
                        <Columns>
                            <%--<asp:BoundField DataField="N°"
                            HeaderText="N°"
                            ItemStyle-Width="60px" />--%>
                            <asp:BoundField DataField="RUT"
                                HeaderText="RUT"
                                ItemStyle-CssClass="textoGridBoldLeft"
                                ItemStyle-Width="110px" />
                            <asp:BoundField DataField="Trabajador"
                                HeaderText="Trabajador" />
                            <asp:BoundField DataField="Fecha y hora"
                                HeaderText="Fecha y hora"
                                DataFormatString="{0:dd/MM/yyyy HH:mm:ss}"
                                ItemStyle-Width="150px" />
                            <asp:BoundField DataField="Tipo de marca"
                                HeaderText="Tipo de marca"
                                ItemStyle-Width="120px"
                                ItemStyle-Font-Bold="true" />
                            <asp:BoundField DataField="Centro"
                                HeaderText="Centro" />
                            <asp:BoundField DataField="Reloj"
                                HeaderText="Reloj"
                                ItemStyle-Width="70px" />
                            <asp:BoundField DataField="Código en reloj"
                                HeaderText="Código en reloj"
                                ItemStyle-Width="110px" />
                            <asp:BoundField DataField="Observaciones"
                                HeaderText="Observaciones" />
                            <asp:BoundField DataField="Marca en otro centro"
                                HeaderText="Marca en otro centro"
                                ItemStyle-Font-Bold="true"
                                ItemStyle-Width="130px" />
                        </Columns>
                        <PagerStyle CssClass="GridPager" HorizontalAlign="Center" />

                    </asp:GridView>
                </div>
                <div class="botones-form">
                    <asp:Button ID="btnExportarExcel" runat="server"
                        Text="Exportar Reporte Excel"
                        CssClass="BotonPortalVerde"
                        OnClick="btnExportarExcel_Click" />
                    <asp:Button ID="btnExportarPDF" runat="server"
                        Text="Exportar Reporte PDF"
                        CssClass="BotonPortalAmarillo"
                        OnClick="btnExportarPDF_Click"
                        OnClientClick="return iniciarExportacionPDF(this);" />
                </div>
            </div>
        </asp:Panel>
        <br />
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
