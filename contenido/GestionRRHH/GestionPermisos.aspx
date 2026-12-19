<%@ Page Language="C#" AutoEventWireup="true" CodeFile="GestionPermisos.aspx.cs" Inherits="contenido_GestionRRHH_GestionPermisos" %>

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
        <script type="text/javascript">
            function invalidarValidacionPermiso() {
                var validado = document.getElementById('<%= hdPermisoValidado.ClientID %>');
            var guardar = document.getElementById('<%= btnGuardarPermiso.ClientID %>');
            var resultado = document.getElementById('<%= pnlResultadoValidacion.ClientID %>');
                if (validado) validado.value = '0';
                if (guardar) guardar.disabled = true;
                if (resultado) resultado.style.display = 'none';
            }

            function configurarJornadasPermiso(invalidar) {
                var ddlTipo = document.getElementById('<%= ddlTipoPermiso.ClientID %>');
            var ddlJornada = document.getElementById('<%= ddlJornadaPermiso.ClientID %>');
                if (!ddlTipo || !ddlJornada) return;
                var opcionTipo = ddlTipo.options[ddlTipo.selectedIndex];
                var tipoDuracion = opcionTipo ? opcionTipo.getAttribute("data-tipo-duracion") : null;

                var jornadasPermitidas = [];

                switch (tipoDuracion) {
                    case "1":
                        jornadasPermitidas = ["C"];
                        break;
                    case "2":
                        jornadasPermitidas = ["C", "M", "T"];
                        break;
                    case "3":
                        jornadasPermitidas = ["H"];
                        break;
                }

                for (var i = 0; i < ddlJornada.options.length; i++) {

                    var valor = ddlJornada.options[i].value;
                    ddlJornada.options[i].disabled = jornadasPermitidas.indexOf(valor) === -1;
                }

                if (jornadasPermitidas.length > 0 &&
                    jornadasPermitidas.indexOf(ddlJornada.value) === -1) {
                    ddlJornada.value = jornadasPermitidas[0];
                }

                // Invalidar solamente cuando el usuario cambia el tipo.
                if (invalidar === true) {
                    invalidarValidacionPermiso();
                }
            }
        </script>
        <ajaxToolkit:TabContainer runat="server" ID="TC_1" Height="100%" Width="100%" ScrollBars="Auto" ActiveTabIndex="0">
            <ajaxToolkit:TabPanel runat="server" ID="TabPanel1">
                <HeaderTemplate>Gestión Permisos</HeaderTemplate>
                <ContentTemplate>
                    <div class="bloque">
                        <div class="titulo-seccion">
                            Gestión de Permisos de Trabajadores
                        </div>
                        <div class="filtros-grid">
                            <div class="campo">
                                <label>Centro / Unidad:</label>
                                <asp:DropDownList ID="ddlCentro" runat="server" CssClass="form-control"
                                    AutoPostBack="true" Width="300px"
                                    OnSelectedIndexChanged="ddlCentro_SelectedIndexChanged" onchange="mostrarSpinner();">
                                </asp:DropDownList>
                            </div>
                            <div class="campo">
                                <label>RUT:</label>
                                <asp:TextBox ID="txtBuscarRut" runat="server"
                                    CssClass="form-control"
                                    Width="150px"
                                    MaxLength="20"
                                    TextMode="Search" />
                            </div>
                            <div class="campo">
                                <label>Trabajador:</label>
                                <asp:TextBox ID="txtBuscarNombre" runat="server"
                                    CssClass="form-control"
                                    Width="250px"
                                    MaxLength="100"
                                    TextMode="Search" />
                            </div>
                        </div>
                        <div class="filtros-grid">
                            <div class="campo">
                                <label>Tipo de permiso:</label>
                                <asp:DropDownList ID="ddlBuscarTipo" runat="server"
                                    CssClass="form-control"
                                    Width="300px">
                                </asp:DropDownList>
                            </div>
                            <div class="campo">
                                <label>Desde:</label>
                                <asp:TextBox ID="txtFechaDesde" runat="server"
                                    CssClass="form-control"
                                    TextMode="Date"
                                    Width="150px" />
                            </div>
                            <div class="campo">
                                <label>Hasta:</label>
                                <asp:TextBox ID="txtFechaHasta" runat="server"
                                    CssClass="form-control"
                                    TextMode="Date"
                                    Width="150px" />
                            </div>
                            <div class="campo">
                                <label>Estado:</label>
                                <asp:DropDownList ID="ddlBuscarEstado" runat="server"
                                    CssClass="form-control"
                                    Width="140px">
                                    <asp:ListItem Value="0">Todos</asp:ListItem>
                                    <asp:ListItem Value="1">Activos</asp:ListItem>
                                    <asp:ListItem Value="3">Anulados</asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="campo">
                                <asp:Button ID="btnBuscar" runat="server"
                                    Text="Buscar"
                                    CssClass="BotonPortalAzul"
                                    OnClick="btnBuscar_Click"
                                    OnClientClick="mostrarSpinner();" />
                            </div>
                            <div class="campo">
                                <asp:Button ID="btnLimpiar" runat="server"
                                    Text="Limpiar"
                                    CssClass="BotonPortalGris"
                                    CausesValidation="false"
                                    OnClick="btnLimpiar_Click"
                                    OnClientClick="mostrarSpinner();" />
                            </div>
                            <asp:Label ID="lblMensajeBusqueda" runat="server" Visible="false" />
                        </div>
                    </div>
                    <br />
                    <div class="bloque">
                        <div class="titulo-seccion">
                            Permisos registrados:                           
                        (<asp:Label ID="lblTotal" runat="server" Text="0" />)
                        </div>
                        <div class="campo">
                            <asp:GridView ID="dgPermisos" runat="server"
                                AutoGenerateColumns="False"
                                Width="100%"
                                GridLines="None"
                                CssClass="grid-reloj"
                                DataKeyNames="IDPERMISO"
                                AllowPaging="True"
                                PageSize="20"
                                EmptyDataText="No se encontraron permisos."
                                EmptyDataRowStyle-CssClass="textoEmpty"
                                OnPageIndexChanging="dgPermisos_PageIndexChanging"
                                OnRowCommand="dgPermisos_RowCommand"
                                OnRowDataBound="dgPermisos_RowDataBound">
                                <Columns>
                                    <asp:BoundField DataField="IDPERMISO" HeaderText="N°" />
                                    <asp:BoundField DataField="RUT_C" HeaderText="RUT" />
                                    <asp:BoundField DataField="TRABAJADOR" HeaderText="Trabajador" ItemStyle-Font-Bold="true" />
                                    <asp:BoundField DataField="TIPO_PERMISO" HeaderText="Tipo de permiso" />
                                    <asp:BoundField DataField="FECHA_INI" HeaderText="Fecha Inicio" DataFormatString="{0:dd/MM/yyyy}" />
                                    <asp:BoundField DataField="HINICIO" HeaderText="Hora inicio" DataFormatString="{0:HH:mm}" />
                                    <asp:BoundField DataField="FECHA_FIN" HeaderText="Fecha Fin" DataFormatString="{0:dd/MM/yyyy}" />
                                    <asp:BoundField DataField="HTERMINO" HeaderText="Hora término" DataFormatString="{0:HH:mm}" />
                                    <asp:BoundField DataField="DIAS" HeaderText="Dias" DataFormatString="{0:N2}" ItemStyle-Font-Bold="true" />
                                    <asp:BoundField DataField="ESTADO" HeaderText="Estado" />
                                    <asp:TemplateField HeaderText="Acciones">
                                        <ItemTemplate>
                                            <asp:ImageButton ID="btnEditar" runat="server"
                                                ImageUrl="~/imagenes/edit.png" ToolTip="Editar permiso"
                                                CommandName="EditarPermiso"
                                                CommandArgument='<%# Eval("IDPERMISO") %>'
                                                CausesValidation="false"
                                                Visible='<%# PuedeEditarPermisos %>' />&nbsp;&nbsp;
                                            <asp:ImageButton ID="btnDocumentos" runat="server"
                                                ImageUrl="~/imagenes/document.png" ToolTip="Ver documentos"
                                                CommandName="VerDocumentos"
                                                CommandArgument='<%# Eval("IDPERMISO") %>'
                                                CausesValidation="false" />
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                                <PagerStyle CssClass="GridPager" HorizontalAlign="Center" />
                            </asp:GridView>
                        </div>
                        <asp:Panel ID="pnlModalDocumentos" runat="server" Visible="false" CssClass="modal-documentos-overlay">
                            <div class="modal-documentos-contenido">
                                <div class="modal-documentos-header">
                                    <div>
                                        <h3>Documentación del permiso</h3>
                                        <asp:Label ID="lblIdPermisoDocumentos" runat="server" />
                                    </div>
                                    <asp:LinkButton ID="btnCerrarDocumentos" runat="server"
                                        CssClass="modal-documentos-cerrar"
                                        Text="✕"
                                        OnClick="btnCerrarDocumentos_Click"
                                        CausesValidation="false" />
                                </div>
                                <div class="modal-documentos-body">
                                    <asp:Label ID="lblSinDocumentos" runat="server"
                                        Text="Este permiso no tiene documentos adjuntos."
                                        CssClass="textoEmpty"
                                        Visible="false" />
                                    <asp:Repeater ID="rpDocumentosPermiso" runat="server"
                                        OnItemCommand="rpDocumentosPermiso_ItemCommand">
                                        <ItemTemplate>
                                            <div class="documento-item">
                                                <div class="documento-info">
                                                    <asp:Label runat="server" Text='<%# Eval("DESCRIPCION") %>' Font-Bold="true" />
                                                    <div class="documento-detalle">
                                                        <asp:Label runat="server" Text='<%# ObtenerTipoArchivo(Eval("TIPO")) %>' ForeColor="Gray" />
                                                        <span>| </span>
                                                        <asp:Label runat="server" Text='<%# Eval("F_H_CREACION", "{0:dd/MM/yyyy HH:mm}") %>' />
                                                    </div>
                                                </div>
                                                <asp:LinkButton ID="btnDescargarDocumento" runat="server"
                                                    Text="⬇ Descargar"
                                                    CssClass="btn-descargar-documento"
                                                    CommandName="DescargarDocumento"
                                                    CommandArgument='<%# Eval("IDPERMISODOC") %>'
                                                    CausesValidation="false" />
                                            </div>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                    <asp:HiddenField ID="hdIdPermisoDocumentos" runat="server" />
                                </div>
                                <div class="modal-documentos-footer">
                                    <asp:Button ID="btnCerrarDocumentos2" runat="server"
                                        Text="Cerrar"
                                        CssClass="BotonPortalGris"
                                        OnClick="btnCerrarDocumentos_Click"
                                        CausesValidation="false" />
                                </div>
                            </div>
                        </asp:Panel>
                    </div>
                </ContentTemplate>
            </ajaxToolkit:TabPanel>

            <ajaxToolkit:TabPanel ID="TabPanel2" runat="server">
                <HeaderTemplate>Agregar / Editar Permiso</HeaderTemplate>
                <ContentTemplate>
                    <div class="bloque">
                        <div class="titulo-seccion-violeta">
                            <asp:Label ID="lblTituloPermiso" runat="server" Text="Registrar Permiso" />
                        </div>
                        <asp:HiddenField ID="hdIdPermiso" runat="server" />
                        <asp:HiddenField ID="hdIdUsuario" runat="server" />
                        <asp:HiddenField ID="hdPermisoValidado" runat="server" Value="0" />
                        <asp:Panel ID="pnlRut" runat="server" DefaultButton="btnBuscarTrabajador">
                            <div class="filtros-grid">
                                <div class="campo">
                                    <label>RUT trabajador:</label>
                                    <asp:TextBox ID="txtRutTrabajador" runat="server" CssClass="form-control" Width="150px" MaxLength="20" />
                                </div>
                                <div class="campo">
                                    <label>&nbsp;</label>
                                    <asp:Button ID="btnBuscarTrabajador" runat="server" Text="Buscar trabajador" CssClass="BotonPortalAzul" CausesValidation="false" OnClick="btnBuscarTrabajador_Click" />
                                </div>
                                <div class="campo">
                                    <label>Trabajador seleccionado:</label>
                                    <asp:Label ID="lblTrabajador" runat="server" Text="Sin trabajador seleccionado" Font-Bold="true" />
                                </div>
                                <div class="campo">
                                    <label>&nbsp;</label>
                                    <asp:Label ID="lblMensajePermiso" runat="server" Visible="false" ForeColor="Red" Font-Bold="true" />
                                </div>
                            </div>
                        </asp:Panel>
                    </div>
                    <div class="bloque">
                        <div class="titulo-seccion-violeta">Datos del permiso</div>
                        <div class="filtros-grid">
                            <div class="campo">
                                <label>Tipo de permiso:</label>
                                <asp:DropDownList ID="ddlTipoPermiso" runat="server"
                                    CssClass="form-control" Width="280px"
                                    onchange="configurarJornadasPermiso(true);" />
                            </div>
                            <div class="campo">
                                <label>Jornada del permiso:</label>
                                <asp:DropDownList ID="ddlJornadaPermiso" runat="server"
                                    CssClass="form-control" Width="160px"
                                    onchange="invalidarValidacionPermiso();">
                                    <asp:ListItem Text="Día completo" Value="C" />
                                    <asp:ListItem Text="Mañana" Value="M" />
                                    <asp:ListItem Text="Tarde" Value="T" />
                                    <asp:ListItem Text="Por Horas" Value="H" />
                                </asp:DropDownList>
                            </div>
                            <div class="campo">
                                <label>Fecha inicio:</label>
                                <asp:TextBox ID="txtFechaInicio" runat="server"
                                    CssClass="form-control"
                                    TextMode="Date" Width="160px"
                                    onchange="invalidarValidacionPermiso();" />
                            </div>
                            <div class="campo">
                                <label>Fecha término:</label>
                                <asp:TextBox ID="txtFechaFin" runat="server"
                                    CssClass="form-control"
                                    TextMode="Date" Width="160px"
                                    onchange="invalidarValidacionPermiso();" />
                            </div>
                            <div class="campo">
                                <label>Hora inicio:</label>
                                <asp:TextBox ID="txtHoraInicio" runat="server"
                                    CssClass="form-control"
                                    TextMode="Time" Width="140px"
                                    onchange="invalidarValidacionPermiso();" />
                            </div>
                            <div class="campo">
                                <label>Hora término:</label>
                                <asp:TextBox ID="txtHoraTermino" runat="server"
                                    CssClass="form-control"
                                    TextMode="Time" Width="140px"
                                    onchange="invalidarValidacionPermiso();" />
                            </div>
                        </div>

                        <div class="campo">
                            <asp:Label ID="lblInfoTurno" runat="server" ForeColor="Gray" />
                        </div>

                        <div class="botones-form">
                            <asp:Button ID="btnValidarHorario" runat="server"
                                Text="Validar horario" CssClass="BotonPortalAzul"
                                CausesValidation="false"
                                OnClick="btnValidarHorario_Click"
                                OnClientClick="mostrarSpinner();" />
                        </div>

                        <asp:Panel ID="pnlResultadoValidacion" runat="server" Visible="false">
                            <div class="bloque">
                                <div class="titulo-seccion-violeta">
                                    Resultado de validación
                                </div>
                                <div class="filtros-grid">
                                    <div class="campo">
                                        <label>Minutos autorizados:</label>
                                        <asp:Label ID="lblMinutosPermiso" runat="server" Font-Bold="true" />
                                    </div>
                                    <div class="campo">
                                        <label>Días equivalentes:</label>
                                        <asp:Label ID="lblDiasPermiso" runat="server" Font-Bold="true" />
                                    </div>
                                    <div class="campo">
                                        <label>Observaciones:</label>
                                        <asp:Label ID="lblResultadoValidacion" runat="server" Font-Bold="true" />
                                    </div>
                                </div>
                                <asp:GridView ID="dgDetalleValidacion"
                                    runat="server"
                                    AutoGenerateColumns="false"
                                    Width="100%"
                                    GridLines="None"
                                    CssClass="grid-reloj"
                                    EmptyDataText="Sin detalle de validación.">
                                    <Columns>
                                        <asp:BoundField DataField="FECHA" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                        <asp:BoundField DataField="HORA_TURNO_INI" HeaderText="Entrada turno" DataFormatString="{0:hh\:mm}" />
                                        <asp:BoundField DataField="HORA_TURNO_FIN" HeaderText="Salida turno" DataFormatString="{0:hh\:mm}" />
                                        <asp:BoundField DataField="MINUTOS_PERMISO" HeaderText="Minutos permiso" />
                                        <asp:BoundField DataField="DIAS_PERMISO" HeaderText="Días" DataFormatString="{0:N3}" />
                                        <asp:BoundField DataField="MENSAJE" HeaderText="Resultado" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </asp:Panel>
                    </div>
                    <br />
                    <div class="bloque">
                        <div class="titulo-seccion-violeta">Documentación adjunta</div>
                        <asp:Panel ID="pnlDocumentosActuales" runat="server" Visible="false">
                            <div class="filtros-grid">
                                <div class="campo">
                                    <label>
                                        Documentos registrados:
                                            <asp:Label ID="cntDoc" runat="server" /></label>
                                    <asp:Repeater ID="rpDocumentosActuales" runat="server">
                                        <ItemTemplate>
                                            <div class="campo">
                                                <img src='../../imagenes/document.png' width="20" height="20" />
                                                <asp:Label ID="lblNombreDocumento" runat="server" Text='<%# Eval("DESCRIPCION") %>' Font-Bold="true" />
                                                <asp:Label ID="lblTipoDocumento" runat="server" Text='<%# ObtenerTipoArchivo(Eval("TIPO")) %>' ForeColor="Gray" />
                                            </div>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                </div>
                            </div>
                        </asp:Panel>

                        <div class="filtros-grid">
                            <div class="campo">
                                <label>Nuevo archivo:</label>
                                <div class="archivo-personalizado">
                                    <label for="<%= fuDocumento.ClientID %>" class="btn-archivo" title="Adjuntar documento de respaldo">
                                        <span style="font-size: 14px;">📎 Seleccionar archivo</span>
                                    </label>
                                    <asp:FileUpload ID="fuDocumento" runat="server" CssClass="input-archivo-oculto" accept=".pdf,.doc,.docx,.xls,.xlsx,.jpg" onchange="mostrarNombreArchivo(this);" />
                                    <span id="nombreArchivoResp" class="nombre-archivo">Ningún archivo seleccionado</span>
                                </div>
                            </div>
                            <div class="campo">
                                <label>Descripción:</label>
                                <asp:TextBox ID="txtDescripcionDoc" runat="server" CssClass="form-control" Width="250px" MaxLength="100" />
                            </div>
                        </div>
                    </div>

                    <div class="botones-form">
                        <asp:Button ID="btnGuardarPermiso" runat="server"
                            Text="Guardar permiso" CssClass="BotonPortalVerde"
                            Enabled="false"
                            OnClick="btnGuardarPermiso_Click"
                            OnClientClick="mostrarSpinner();" />
                        <asp:Button ID="btnCancelarPermiso" runat="server"
                            Text="Cancelar" CssClass="BotonPortalGris"
                            CausesValidation="false"
                            OnClick="btnCancelarPermiso_Click" />
                        <asp:Button ID="btnAnularPermiso" runat="server"
                            Text="Anular permiso"
                            CssClass="BotonPortalRojo"
                            CausesValidation="false"
                            Visible="false"
                            OnClick="btnAnularPermiso_Click"
                            OnClientClick="return confirm('¿Está seguro de que desea anular este permiso? Esta acción cambiará su estado.');" />
                    </div>
                    </div>
                </ContentTemplate>
            </ajaxToolkit:TabPanel>
            <ajaxToolkit:TabPanel ID="TabPanel3" runat="server">
                <HeaderTemplate>Carga Masiva Excel</HeaderTemplate>
                <ContentTemplate>
                    <div class="bloque">
                        <div class="titulo-seccion">
                            Gestión Permisos Excel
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
                        <div style="margin-top: 30px;">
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
                                    <asp:BoundField DataField="rut" HeaderText="RUT" ItemStyle-Font-Bold="true" />
                                    <asp:BoundField DataField="vrut" HeaderText="DV" ItemStyle-Font-Bold="true" />
                                    <asp:BoundField DataField="nombre" HeaderText="Trabajador" />
                                    <asp:BoundField DataField="codtipoausencia" HeaderText="Código Ausencia" />
                                    <asp:BoundField DataField="IDTIPOPERMISO" HeaderText="ID Tipo RRHH" />
                                    <asp:BoundField DataField="FECHA_INI_VALIDADA" HeaderText="Fecha Inicio" DataFormatString="{0:dd-MM-yyyy}" ItemStyle-Width="100px" />
                                    <asp:BoundField DataField="FECHA_FIN_VALIDADA" HeaderText="Fecha Término" DataFormatString="{0:dd-MM-yyyy}" ItemStyle-Width="100px" />
                                    <asp:BoundField DataField="dias_ausencia" HeaderText="Días Excel" />
                                    <asp:BoundField DataField="DIAS_VALIDOS" HeaderText="Días Calculados" />
                                    <asp:TemplateField HeaderText="Jornada">
                                        <ItemTemplate>
                                            <asp:DropDownList
                                                ID="ddlJornada" runat="server" AutoPostBack="true" Width="100px"
                                                OnSelectedIndexChanged="ddlJornada_SelectedIndexChanged"
                                                AppendDataBoundItems="true"
                                                CssClass="form-control"
                                                onchange="guardarScroll();mostrarSpinner();">
                                                <asp:ListItem Value="">Elija</asp:ListItem>
                                                <asp:ListItem Value="M">Mañana</asp:ListItem>
                                                <asp:ListItem Value="T">Tarde</asp:ListItem>
                                            </asp:DropDownList>
                                        </ItemTemplate>
                                        <ItemStyle HorizontalAlign="Center" />
                                    </asp:TemplateField>
                                    <asp:BoundField DataField="ESTADO_VALIDACION" HeaderText="Estado" ItemStyle-Font-Bold="true" />
                                    <asp:BoundField DataField="OBSERVACION" HeaderText="Observación" />
                                </Columns>
                                <HeaderStyle CssClass="GridGralHeader" />
                                <RowStyle CssClass="GridGralRow" />
                                <AlternatingRowStyle CssClass="GridGralAltRow" />
                            </asp:GridView>
                        </div>
                        <br />
                        <div class="campo">
                            <asp:Label ID="lblResultado" runat="server" CssClass="textoNormLeft" />
                        </div>
                        <br />
                        <asp:Panel ID="pnlBtn" runat="server" Visible="false">
                            <div class="botones-form">
                                <asp:Button
                                    ID="btnGuardarPermisos"
                                    runat="server"
                                    Text="Guardar permisos validados"
                                    CssClass="BotonPortalAzul"
                                    OnClick="btnGuardarPermisos_Click"
                                    OnClientClick="if (!confirm('¿Desea guardar los permisos validados?')) return false; mostrarSpinner(); return true;" />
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
</html>

