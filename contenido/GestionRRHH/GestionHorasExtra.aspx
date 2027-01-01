<%@ Page Language="C#" AutoEventWireup="true" CodeFile="GestionHorasExtra.aspx.cs" Inherits="contenido_GestionRRHH_GestionHorasExtra" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <title>Gestión de Permisos</title>
    <link href="~/css/EstiloRRHH.css" rel="stylesheet" />
    <script type="text/javascript">
        function mostrarSpinner() {
            var spinner = document.getElementById('spinnerCarga');
            if (spinner) {
                spinner.style.display = 'flex';
            }
        }
        function mostrarNombreArchivoExcel(input) {
            var etiqueta = document.getElementById('nombreArchivoExcel');

            if (input.files && input.files.length > 0) {
                etiqueta.innerText = input.files[0].name;
            } else {
                etiqueta.innerText = 'Ningún archivo seleccionado';
            }
        }
        function mostrarNombreArchivo(input) {
            var etiqueta = document.getElementById('nombreArchivoResp');

            if (input.files && input.files.length > 0) {
                etiqueta.innerText = input.files[0].name;
            } else {
                etiqueta.innerText = 'Ningún archivo seleccionado';
            }
        }
        function guardarScroll() {
            sessionStorage.setItem('scrollPantalla', window.scrollY);
        }
        var pdfEnProceso = false;
        function iniciarExportacion(boton) {
            // Evitar múltiples clics
            if (pdfEnProceso) {
                return false;
            }
            pdfEnProceso = true;
            boton.style.opacity = "0.5";
            // No deshabilitamos físicamente el botón. Dejamos que WebForms ejecute el postback.
            return true;
        }
        window.addEventListener('load', function () {
            var p = sessionStorage.getItem('scrollPantalla');
            if (p) {
                window.scrollTo(0, parseInt(p));
                sessionStorage.removeItem('scrollPantalla');
            }
        });
    </script>
</head>
<body>
    <form id="form1" runat="server">
        <asp:ScriptManager ID="TS_1" runat="server" EnableScriptGlobalization="True"></asp:ScriptManager>
        <ajaxToolkit:TabContainer runat="server" ID="TC_1" Height="100%" Width="100%" ActiveTabIndex="0">
            <ajaxToolkit:TabPanel runat="server" ID="TabPanel1">
                <HeaderTemplate>Gestión Horas Extras</HeaderTemplate>
                <ContentTemplate>
                    <div class="bloque">
                        <div class="titulo-seccion">
                            Gestión de Horas Extras de Trabajadores           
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
                                <asp:DropDownList ID="ddlCentro" runat="server"
                                    CssClass="form-control"
                                    Width="300px"
                                    AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlCentro_SelectedIndexChanged"
                                    onchange="mostrarSpinner();">
                                </asp:DropDownList>
                            </div>
                            <div class="campo">
                                <label>RUT trabajador:</label>
                                <asp:TextBox ID="txtBuscarRut" runat="server"
                                    CssClass="form-control"
                                    Width="150px" TextMode="Search"
                                    MaxLength="20" />
                            </div>
                            <div class="campo">
                                <label>Nombre trabajador:</label>
                                <asp:TextBox ID="txtBuscarNombre" runat="server"
                                    CssClass="form-control" TextMode="Search"
                                    Width="220px" />
                            </div>
                        </div>
                        <div class="botones-form">
                            <asp:Button ID="btnBuscar" runat="server"
                                Text="Buscar"
                                CssClass="BotonPortalAzul"
                                OnClick="btnBuscar_Click"
                                OnClientClick="mostrarSpinner();" />
                            <asp:Button ID="btnLimpiar" runat="server"
                                Text="Limpiar"
                                CssClass="BotonPortalGris"
                                CausesValidation="false"
                                OnClick="btnLimpiar_Click" />
                            <asp:Button ID="btnNuevo" runat="server"
                                Text="Registrar Horas Extras"
                                CssClass="BotonPortalVerde"
                                CausesValidation="false"
                                OnClick="btnNuevo_Click" />
                        </div>
                        <div style="margin-top: 25px;">
                            <asp:Label ID="lblMensaje" runat="server"
                                CssClass="textoNormLeft"
                                ForeColor="Red" />
                        </div>
                        <div class="campo" style="margin-top: 15px;">
                            <asp:GridView ID="dgHorasExtra" runat="server"
                                AutoGenerateColumns="False"
                                CssClass="grid-reloj"
                                Width="100%"
                                GridLines="None"
                                DataKeyNames="IDUSUARIO,IDHEXTRAS"
                                EmptyDataText="No se encontraron trabajadores para los filtros seleccionados."
                                OnRowCommand="dgHorasExtra_RowCommand">
                                <Columns>
                                    <asp:BoundField DataField="RUT" HeaderText="RUT" ItemStyle-Font-Bold="true" />
                                    <asp:BoundField DataField="NOMBRE" HeaderText="Trabajador" />
                                    <asp:BoundField DataField="CENTROS" HeaderText="Centros / Unidades" />
                                    <asp:BoundField DataField="MES_NOMBRE" HeaderText="Mes" />
                                    <asp:BoundField DataField="ANIO" HeaderText="Año" />
                                    <asp:BoundField DataField="HEXT_DIURNA" HeaderText="Horas Diurnas" ItemStyle-HorizontalAlign="Center" />
                                    <asp:BoundField DataField="HEXT_FESTIVA" HeaderText="Horas Festivas" ItemStyle-HorizontalAlign="Center" />
                                    <asp:TemplateField HeaderText="Acciones">
                                        <ItemTemplate>
                                            <asp:ImageButton ID="btnEditar" runat="server"
                                                ImageUrl="~/imagenes/edit.png"
                                                ToolTip="Editar horas extras"
                                                Width="22px"
                                                Height="22px"
                                                CommandName="Editar"
                                                CommandArgument='<%# Container.DataItemIndex %>'
                                                CausesValidation="false" />
                                            &nbsp;&nbsp;
                                            <asp:ImageButton ID="btnAnular" runat="server"
                                                ImageUrl="~/imagenes/close.png"
                                                ToolTip="Anular horas extras"
                                                Width="22px"
                                                Height="22px"
                                                CommandName="Anular"
                                                CommandArgument='<%# Container.DataItemIndex %>'
                                                CausesValidation="false"
                                                OnClientClick="return confirm('¿Está seguro de que desea anular este registro de horas extras?');" />
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>
                        </div>
                    </div>
                </ContentTemplate>
            </ajaxToolkit:TabPanel>

            <ajaxToolkit:TabPanel ID="TabPanel2" runat="server">
                <HeaderTemplate>Agregar / Editar Horas Extras</HeaderTemplate>
                <ContentTemplate>
                    <div class="bloque">
                        <div class="titulo-seccion-violeta">
                            <asp:Label ID="lblTituloHorasExtra" runat="server"
                                Text="Registrar Horas Extras" />
                        </div>
                        <asp:HiddenField ID="hdIdUsuario" runat="server" />
                        <asp:HiddenField ID="hdIdHorasExtra" runat="server" />
                        <asp:Panel ID="pnlRut" runat="server" DefaultButton="btnBuscarTrabajador">
                            <div class="filtros-grid">
                                <div class="campo">
                                    <label>RUT trabajador:</label>
                                    <asp:TextBox ID="txtRutTrabajador" runat="server"
                                        CssClass="form-control"
                                        Width="160px"
                                        MaxLength="20" />
                                </div>
                                <div class="campo">
                                    <label>&nbsp;</label>
                                    <asp:Button ID="btnBuscarTrabajador" runat="server"
                                        Text="Buscar trabajador"
                                        CssClass="BotonPortalAzul"
                                        CausesValidation="false"
                                        OnClick="btnBuscarTrabajador_Click"
                                        OnClientClick="mostrarSpinner();" />
                                </div>
                                <div class="campo">
                                    <label>Trabajador seleccionado:</label>
                                    <asp:Label ID="lblTrabajador" runat="server"
                                        Text="Sin trabajador seleccionado" Font-Bold="true" />
                                </div>
                                <div class="campo">
                                    <label>Centros / Unidades:</label>
                                    <asp:Label ID="lblCentroTrabajador" runat="server" Text="-" Font-Bold="true" />
                                </div>
                                <div class="campo">
                                    <asp:Label ID="lblMensajeHorasExtra" runat="server" ForeColor="Red" Font-Bold="true" />
                                </div>
                            </div>
                        </asp:Panel>
                        <br />
                        <div class="bloque">
                            <div class="titulo-seccion-violeta">
                                Datos de las Horas Extras               
                            </div>
                            <div class="filtros-grid">
                                <div class="campo">
                                    <label>Mes:</label>
                                    <asp:DropDownList ID="ddlMesHoras" runat="server"
                                        CssClass="form-control" Width="160px"
                                        AutoPostBack="true"
                                        OnSelectedIndexChanged="ddlMesHoras_SelectedIndexChanged">
                                    </asp:DropDownList>
                                </div>
                                <div class="campo">
                                    <label>Año:</label>
                                    <asp:DropDownList ID="ddlAnioHoras" runat="server"
                                        CssClass="form-control" Width="120px"
                                        AutoPostBack="true"
                                        OnSelectedIndexChanged="ddlAnioHoras_SelectedIndexChanged">
                                    </asp:DropDownList>
                                </div>
                                <div class="campo">
                                    <label>Horas extras Diurnas autorizadas:</label>
                                    <asp:TextBox ID="txtHorasDiurnas" runat="server"
                                        CssClass="form-control"
                                        Width="100px"
                                        TextMode="Number"
                                        min="0"
                                        MaxLength="5" />
                                </div>
                                <div class="campo">
                                    <label>Horas extras Festivas autorizadas:</label>
                                    <asp:TextBox ID="txtHorasFestivas" runat="server"
                                        CssClass="form-control"
                                        Width="100px"
                                        TextMode="Number"
                                        min="0"
                                        MaxLength="5" />
                                </div>
                                <div class="campo">
                                    <asp:Label ID="lblResultadoHorasExtra" runat="server"
                                        CssClass="textoNormLeft" ForeColor="Red" />
                                </div>
                            </div>
                        </div>
                        <div class="botones-form">
                            <asp:Button ID="btnGuardarHorasExtra" runat="server"
                                Text="Guardar Horas Extras"
                                CssClass="BotonPortalVerde"
                                OnClick="btnGuardarHorasExtra_Click"
                                OnClientClick="return validarHorasAntesDeGuardar();" />
                            <asp:Button ID="btnCancelarHorasExtra" runat="server"
                                Text="Cancelar"
                                CssClass="BotonPortalGris"
                                CausesValidation="false"
                                OnClick="btnCancelarHorasExtra_Click" />
                            <asp:Button ID="btnAnularHorasExtra" runat="server"
                                Text="Anular registro"
                                CssClass="BotonPortalRojo"
                                CausesValidation="false"
                                Visible="false"
                                OnClick="btnAnularHorasExtra_Click"
                                OnClientClick="return confirm('¿Está seguro de que desea anular este registro de horas extras?');" />
                        </div>
                    </div>
                </ContentTemplate>
            </ajaxToolkit:TabPanel>
            <ajaxToolkit:TabPanel ID="TabPanel3" runat="server">
                <HeaderTemplate>Carga Masiva Excel</HeaderTemplate>
                <ContentTemplate>
                    <div class="bloque">
                        <div class="titulo-seccion">
                            Gestión Horas Extra Excel
                        </div>
                        <div style="margin-top: 30px; margin-left:10px;">
                            <label><b>Nota: Solo se cargarán los trabajadores que sean de su mismo Centro, o Centros asociados.</b></label>
                        </div>
                        <div class="filtros-grid">
                            <div class="campo" style="grid-column: 1 / -1;">
                                <label>Elegir archivo Excel a cargar:</label>
                                <div class="archivo-personalizado">
                                    <label for="<%= fuExcel.ClientID %>" class="btn-archivo">
                                        <span style="font-size: 14px;">📎 Seleccionar archivo</span>
                                    </label>
                                    <asp:FileUpload
                                        ID="fuExcel" runat="server"
                                        CssClass="input-archivo-oculto"
                                        onchange="mostrarNombreArchivoExcel(this);"
                                        accept=".xlsx" />
                                    <span id="nombreArchivoExcel" class="nombre-archivo">Ningún archivo seleccionado            
                                    </span>
                                </div>
                            </div>
                        </div>
                        <div class="botones-form">
                            <asp:Button ID="btnCargar" runat="server"
                                Text="Procesar Excel"
                                CssClass="BotonPortalVerde"
                                OnClick="btnCargar_Click"
                                OnClientClick="mostrarSpinner();" />
                            <asp:Button ID="btnPlantilla" runat="server"
                                Text="Descargar Plantilla Ejemplo"
                                CssClass="BotonPortalAmarillo"
                                OnClick="btnPlantilla_Click" />
                        </div>
                        <div style="margin-top: 30px; margin-left:10px;">
                            <asp:Label ID="lbMensaje" runat="server" CssClass="textoNormLeft" ForeColor="Red" />
                        </div>
                        <div class="campo">
                            <asp:GridView ID="dgData"
                                runat="server"
                                AutoGenerateColumns="False"
                                Width="100%"
                                CssClass="grid-reloj"
                                GridLines="None"
                                CellPadding="6"
                                EmptyDataText="No se ha cargado ningún dato al sistema"
                                EmptyDataRowStyle-CssClass="textoEmpty"
                                OnRowDataBound="dgData_RowDataBound">
                                <Columns>
                                    <asp:BoundField DataField="FILA_EXCEL" HeaderText="Fila Excel" ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />
                                    <asp:BoundField DataField="RUT" HeaderText="RUT" ItemStyle-Font-Bold="true" />
                                    <asp:BoundField DataField="DV" HeaderText="DV" ItemStyle-Font-Bold="true" />
                                    <asp:BoundField DataField="NOMBRE" HeaderText="Trabajador" />
                                    <asp:BoundField DataField="HEXT_DIURNA" HeaderText="Horas Extra Diurnas" />
                                    <asp:BoundField DataField="HEXT_FESTIVA" HeaderText="Horas Extra Festivas" />
                                    <asp:BoundField DataField="MES_NOMBRE" HeaderText="Mes" />
                                    <asp:BoundField DataField="ANIO" HeaderText="Año" />
                                    <asp:BoundField DataField="ESTADO_VALIDACION" HeaderText="Estado" ItemStyle-Font-Bold="true" />
                                    <asp:BoundField DataField="OBSERVACION" HeaderText="Observación" />
                                </Columns>
                                <HeaderStyle CssClass="GridGralHeader" />
                                <RowStyle CssClass="GridGralRow" />
                                <AlternatingRowStyle CssClass="GridGralAltRow" />
                            </asp:GridView>
                        </div>
                        <br />
                        <div style="margin-top: 30px; margin-left:10px;">
                            <asp:Label ID="lblResultado" runat="server" CssClass="textoNormLeft" />
                        </div>
                        <br />
                        <asp:Panel ID="pnlBtn" runat="server" Visible="false">
                            <div class="botones-form">
                                <asp:Button
                                    ID="btnGuardarHoras"
                                    runat="server"
                                    Text="Guardar Horas Extra"
                                    CssClass="BotonPortalAzul"
                                    OnClick="btnGuardarHoras_Click"
                                    OnClientClick="if (!confirm('¿Desea guardar las Horas validadas?')) return false; mostrarSpinner(); return true;" />
                                <asp:Button ID="btnExportarExcel" runat="server"
                                    Text="Generar Excel de Resultados"
                                    CssClass="BotonPortalVerde"
                                    OnClick="btnExportarExcel_Click" />
                            </div>
                        </asp:Panel>
                    </div>
                </ContentTemplate>
            </ajaxToolkit:TabPanel>
        </ajaxToolkit:TabContainer>
        <div id="spinnerCarga" class="spinner-overlay" style="display: none;">
            <div class="spinner"></div>
            <div class="spinner-text">
                Cargando Datos, Favor Espere...
            </div>
        </div>
    </form>
</body>
<script type="text/javascript">
    function validarHorasAntesDeGuardar() {
        var diurnas = document.getElementById('<%= txtHorasDiurnas.ClientID %>').value;
        var festivas = document.getElementById('<%= txtHorasFestivas.ClientID %>').value;

        diurnas = parseInt(diurnas, 10);
        festivas = parseInt(festivas, 10);

        if (isNaN(diurnas) || isNaN(festivas)) {
            alert('Ingrese cantidades válidas para ambos tipos de horas.');
            return false;
        }

        if (diurnas < 0 || festivas < 0) {
            alert('Las horas no pueden ser negativas.');
            return false;
        }

        if (diurnas === 0 && festivas === 0) {
            alert('Debe ingresar al menos una hora diurna o festiva.');
            return false;
        }
        // Solo si todo está correcto mostramos el spinner.
        mostrarSpinner();
        return true;
    }
</script>
</html>
