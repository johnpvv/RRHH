<%@ Page Language="C#" AutoEventWireup="true" CodeFile="GestionMarcaciones.aspx.cs" Inherits="contenido_GestionRRHH_GestionMarcaciones" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <title>Gestion Marcas</title>
    <link href="~/css/EstiloRRHH.css" rel="stylesheet" />
    <script type="text/javascript">
        function mostrarSpinner() {
            var spinner = document.getElementById('spinnerCarga');
            if (spinner) {
                spinner.style.display = 'flex';
            }
        }
        function mostrarNombreArchivo(input) {
            var etiqueta = document.getElementById('nombreArchivoSeleccionado');

            if (input.files && input.files.length > 0) {
                etiqueta.innerText = input.files[0].name;
            } else {
                etiqueta.innerText = 'Ningún archivo seleccionado';
            }
        }
        function guardarScroll() {
            sessionStorage.setItem('scrollMarcas', window.scrollY);
        }
        var pdfEnProceso = false;
        function iniciarExportacionPDF(boton) {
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
            var p = sessionStorage.getItem('scrollMarcas');
            if (p) {
                window.scrollTo(0, parseInt(p));
                sessionStorage.removeItem('scrollMarcas');
            }
        });
    </script>
</head>
<body>
    <form id="form1" runat="server">
        <asp:ScriptManager ID="TS_1" runat="server" EnableScriptGlobalization="True"></asp:ScriptManager>
        <div class="bloque">
            <div class="titulo-seccion">
                Filtro de Marcas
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
                        AutoPostBack="true" Width="250px"
                        OnSelectedIndexChanged="ddlCentro_SelectedIndexChanged" onchange="mostrarSpinner();">
                    </asp:DropDownList>
                </div>
                <div class="campo">
                    <label>Nombre, ID o RUN a Buscar:</label>
                    <asp:TextBox ID="txtBuscarTrab"
                        runat="server"
                        CssClass="form-control"
                        Width="200px"
                        MaxLength="100"
                        TextMode="Search" />
                </div>
                <div class="campo">
                    <label>&nbsp;</label>
                    <asp:Button ID="btnBuscarMarcas"
                        runat="server"
                        Text="Buscar"
                        CssClass="BotonPortalAzul"
                        OnClick="btnBuscarMarcas_Click"
                        OnClientClick="mostrarSpinner();" />
                </div>
                <div class="campo">
                    <label>&nbsp;</label>
                    <asp:Button ID="btnVolver"
                        runat="server"
                        Text="Volver"
                        CausesValidation="false"
                        CssClass="BotonPortalGris"
                        OnClick="btnVolver_Click" />
                </div>
            </div>
        </div>
        <div class="bloque">
            <div class="titulo-seccion">
                Trabajadores Encontrados:
                (<asp:Label ID="lblTotalTrab" runat="server" Text="0" />)
            </div>
            <div class="campo">
                <asp:GridView ID="dgTrabajadores"
                    runat="server"
                    AutoGenerateColumns="False"
                    Width="100%"
                    CssClass="grid-reloj"
                    GridLines="None"
                    AllowPaging="True"
                    PageSize="20"
                    DataKeyNames="ID_SELECCION"
                    EmptyDataText="No se han encontrado registros con los filtros aplicados"
                    EmptyDataRowStyle-CssClass="textoEmpty"
                    OnSelectedIndexChanged="dgTrabajadores_SelectedIndexChanged"
                    OnPageIndexChanging="dgTrabajadores_PageIndexChanging"
                    AllowSorting="True"
                    OnSorting="dgTrabajadores_Sorting">
                    <Columns>
                        <asp:BoundField DataField="RUT_C" HeaderText="R.U.N." SortExpression="RUT" ItemStyle-CssClass="textoGridBoldLeft" HeaderStyle-Width="100px" />
                        <asp:BoundField DataField="CODIGO_EMP_RELOJ" HeaderText="ID en Reloj" SortExpression="CODIGO_EMP_RELOJ" />
                        <asp:BoundField DataField="NOMBRE" HeaderText="Trabajador" SortExpression="NOMBRE" />
                        <asp:BoundField DataField="CANT_MARCAS" HeaderText="Marcas" SortExpression="CANT_MARCAS" />
                        <asp:BoundField DataField="CANT_DIAS" HeaderText="Días" SortExpression="CANT_DIAS" />
                        <asp:BoundField DataField="CANT_RELOJES" HeaderText="Relojes" SortExpression="CANT_RELOJES" />
                        <asp:BoundField DataField="CANT_PROBLEMAS" HeaderText="Posibles Problemas" SortExpression="CANT_PROBLEMAS" ItemStyle-ForeColor="Blue" ItemStyle-Font-Bold="true" HeaderStyle-Width="100px" />
                        <asp:BoundField DataField="CANT_MARCAS_OTRO_CENTRO" HeaderText="Cant. Marcas en Otros Centros" SortExpression="CANT_MARCAS_OTRO_CENTRO" ItemStyle-Font-Bold="true" HeaderStyle-Width="100px" />
                        <asp:BoundField DataField="ANOMALIA_CENTRO" HeaderText="Marcas en diferentes Centros" SortExpression="ANOMALIA_CENTRO" ItemStyle-Font-Bold="true" HeaderStyle-Width="100px" />
                        <asp:BoundField DataField="ESTADO_RRHH" HeaderText="Estado" SortExpression="ESTADO_RRHH" />
                        <asp:TemplateField HeaderText="Revisar">
                            <ItemTemplate>
                                <asp:ImageButton
                                    ID="btn_Revisar"
                                    runat="server"
                                    ImageUrl="~/imagenes/check.png"
                                    CommandName="Select"
                                    ToolTip="Revisar marcas"
                                    OnClientClick="mostrarSpinner();" />
                            </ItemTemplate>
                            <HeaderStyle Width="60px" CssClass="textoGridBoldLeft" />
                            <ItemStyle Width="60px" HorizontalAlign="Center" VerticalAlign="Middle" />
                        </asp:TemplateField>
                    </Columns>
                    <PagerStyle CssClass="GridPager" HorizontalAlign="Center" />
                    <SelectedRowStyle BackColor="#D1DDF1" Font-Bold="True" ForeColor="#333333" />
                </asp:GridView>
            </div>
            <div class="botones-form">
                <asp:Button ID="btnExportarTrab"
                    runat="server"
                    Text="Exportar Listado a Excel"
                    CssClass="BotonPortalVerde"
                    OnClick="btnExportarTrab_Click" />
                <asp:Button ID="btnExportarPDFLista"
                    runat="server"
                    Text="Exportar Listado a PDF"
                    CssClass="BotonPortalAmarillo"
                    OnClick="btnExportarPDFLista_Click"
                    OnClientClick="return iniciarExportacionPDF(this);"/>
            </div>
        </div>
        <br />
        <div class="bloque" id="divDetalleMarcas" runat="server" visible="false">
            <div class="titulo-seccion">
                Marcas del Trabajador(a):
                <label>&nbsp;</label>
                <asp:Label ID="lblTituloMarcas" runat="server" />
            </div>
            <div class="campo">
                <asp:GridView ID="dgMarcas"
                    runat="server"
                    AutoGenerateColumns="False"
                    Width="100%"
                    CssClass="grid-reloj"
                    GridLines="None"
                    DataKeyNames="IDMARCACION,CODIGO_EMP_RELOJ,IDRELOJ"
                    EmptyDataText="No Hay Marcas para el Período"
                    EmptyDataRowStyle-CssClass="textoEmpty"
                    OnRowCommand="dgMarcas_RowCommand"
                    OnRowDataBound="dgMarcas_RowDataBound">
                    <Columns>
                        <asp:BoundField DataField="IDMARCACION" HeaderText="Id" ItemStyle-Font-Size="0px" ItemStyle-Width="0px" HeaderStyle-Font-Size="0px" />
                        <asp:BoundField DataField="IDRELOJ" HeaderText="Idreloj" ItemStyle-Font-Size="0px" ItemStyle-Width="0px" HeaderStyle-Font-Size="0px" />
                        <asp:BoundField DataField="DIA" HeaderText="Día" ItemStyle-Font-Bold="true" ItemStyle-Width="50px" />
                        <asp:BoundField DataField="F_H_MARCA" HeaderText="Fecha Marca" DataFormatString="{0:dd/MM/yyyy}" ItemStyle-Font-Bold="true" />
                        <asp:BoundField DataField="F_H_MARCA" HeaderText="Hora Marca" DataFormatString="{0:HH:mm:ss}" />
                        <asp:BoundField DataField="TIPO_MARCA_DESC" HeaderText="Tipo" ItemStyle-Font-Bold="true" />
                        <asp:BoundField DataField="CENTRO" HeaderText="Centro Reloj" HeaderStyle-Width="200px" />
                        <asp:BoundField DataField="CODIGO_EMP_RELOJ" HeaderText="Código Trab." />
                        <asp:BoundField DataField="OBSERVACIONES" HeaderText="Observación" HeaderStyle-Width="200px" />
                        <asp:TemplateField HeaderText="Estado" HeaderStyle-Width="150px">
                            <ItemTemplate>
                                <span class='estado-marca <%# Eval("ESTADO").ToString().Replace(" ","-") %>'>
                                    <%# Eval("ESTADO") %>
                                </span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Respaldo" ItemStyle-HorizontalAlign="Center" HeaderStyle-Width="70px">
                            <ItemTemplate>
                                <asp:ImageButton ID="btnDescarga" runat="server"
                                    ImageUrl="~/imagenes/respaldo.png"
                                    CommandName="DescargaDoc"
                                    CommandArgument='<%# Eval("IDMARCACION") %>'
                                    ToolTip="Descargar documento de respaldo"
                                    AlternateText="Descargar respaldo"
                                    Visible='<%# Eval("TIENE_RESPALDO").ToString().Contains("SI") %>'
                                    OnClientClick="guardarScroll();" />
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Acciones" HeaderStyle-Width="50px">
                            <ItemTemplate>
                                <asp:ImageButton ID="btnEditar" runat="server" ImageUrl="~/imagenes/edit.png"
                                    CommandName="EditarMarca"
                                    CommandArgument='<%# Eval("IDMARCACION") %>'
                                    ToolTip="Editar"
                                    OnClientClick="guardarScroll();" />
                                <asp:ImageButton ID="btnEliminar" runat="server" ImageUrl="~/imagenes/delete.png"
                                    CommandName="EliminarMarca"
                                    CommandArgument='<%# Eval("IDMARCACION") %>'
                                    ToolTip="Eliminar"
                                    Visible='<%# Eval("ESTADO").ToString().Contains("REPETIDA") %>'
                                    OnClientClick="guardarScroll();return confirm('¿Está seguro de eliminar esta marca?');" />
                                <asp:ImageButton ID="btnInsertar" runat="server" ImageUrl="~/imagenes/add.png"
                                    CommandName="InsertarMarca"
                                    CommandArgument='<%# Eval("FECHA") + "|" + Eval("ESTADO")  %>' ToolTip="Agregar marca"
                                    Visible='<%# Eval("ESTADO").ToString().Contains("FALTANTE") %>'
                                    OnClientClick="guardarScroll();" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <PagerStyle CssClass="GridPager" HorizontalAlign="Center" />
                    <SelectedRowStyle BackColor="#D1DDF1" Font-Bold="True" ForeColor="#333333" />
                </asp:GridView>
            </div>
            <div class="filtros-grid">
                <asp:Label ID="lblTotalMarcas" runat="server" CssClass="contador-grid" Text="0 registro(s)">
                </asp:Label>
            </div>
            <div class="botones-form">
                <asp:Button ID="btnNuevaMarca" runat="server"
                    Text="+ Agregar Marcación"
                    CssClass="BotonPortalAzul"
                    OnClick="btnNuevaMarca_Click"
                    Width="200px"
                    OnClientClick="guardarScroll();" />
                <asp:Button ID="btnExportarMarcas"
                    runat="server"
                    Text="Exportar Excel"
                    CssClass="BotonPortalVerde"
                    OnClick="btnExportarMarcas_Click" />
                <asp:Button ID="btnImprimirPDF"
                    runat="server"
                    Text="Generar PDF Pre - Marcas"
                    CssClass="BotonPortalAmarillo"
                    OnClick="btnExportarPDF_Click" />
                <asp:Button ID="btnMostrarCalculoHoras"
                    runat="server"
                    Text="Calcular Horas"
                    CssClass="BotonPortalRojo"
                    OnClick="btnMostrarCalculoHoras_Click"
                    OnClientClick="guardarScroll();" />
            </div>
            <div class="campo">
                <asp:Label ID="lblResumenMarcas" runat="server" CssClass="resumen-marcas" />
            </div>
        </div>
        <asp:Panel ID="pnlCalculoHoras" runat="server" CssClass="modal-marca" Style="display: none;">
            <div class="modal-marca-contenido modal-calculo-horas">
                <div class="modal-marca-titulo">
                    Cálculo de Horas del Trabajador:
                    <label>&nbsp;</label>
                    <asp:Label ID="lblTituloCalculoHoras" runat="server" />
                </div>
                <div class="botones-form">
                    <asp:Button ID="btnCalcularHoras" runat="server"
                        Text="Calcular Horas"
                        CssClass="BotonPortalAzul"
                        OnClick="btnCalcularHoras_Click"
                        OnClientClick="guardarScroll();mostrarSpinner();" />
                    <asp:Button ID="btnExportarPDFHoras" runat="server"
                        Text="Generar PDF Preliminar"
                        CssClass="BotonPortalAmarillo"
                        OnClick="btnExportarPDFHoras_Click"
                        Visible="false" />
                    <asp:Button ID="btnExportarCalcExcel" runat="server"
                        Text="Generar Excel Preliminar"
                        CssClass="BotonPortalVerde"
                        OnClick="btnExportarCalcExcel_Click"
                        Visible="false" />
                    <asp:Button ID="btnVolverMarcas" runat="server"
                        Text="Cerrar"
                        CssClass="BotonPortalGris"
                        OnClick="btnVolverMarcas_Click"
                        OnClientClick="guardarScroll();" />
                </div>
                <div class="bloque-titulo">
                    1.- Resumen del Período:
                </div>
                <div class="filtros-grid">
                    <div class="campo">
                        <label>Días trabajados:</label>
                        <asp:Label ID="lblDiasTrabajados" runat="server"
                            CssClass="form-control" Text="0" Width="100px" />
                    </div>
                    <label>&nbsp;</label>
                    <div class="campo">
                        <label>Horas trabajadas:</label>
                        <asp:Label ID="lblHorasTrabajadas" runat="server"
                            CssClass="form-control" Text="0H 00M" Width="100px" />
                    </div>
                    <label>&nbsp;</label>
                    <div class="campo">
                        <label>Horas Atrasos:</label>
                        <asp:Label ID="lblAtrasos" runat="server"
                            CssClass="form-control" Text="0H 00M" Width="100px" ForeColor="Red" />
                    </div>
                    <label>&nbsp;</label>
                    <div class="campo">
                        <label>Horas extras diurnas:</label>
                        <asp:Label ID="lblExtrasDiurnas" runat="server"
                            CssClass="form-control" Text="0H 00M" Width="100px" ForeColor="Blue" />
                    </div>
                    <label>&nbsp;</label>
                    <div class="campo">
                        <label>Horas extras festivas:</label>
                        <asp:Label ID="lblExtrasFestivas" runat="server"
                            CssClass="form-control" Text="0H 00M" Width="100px" ForeColor="Green" />
                    </div>
                    <label>&nbsp;</label>
                    <div class="campo">
                        <label>Inasistencias:</label>
                        <asp:Label ID="lblInasistencias" runat="server"
                            CssClass="form-control" Text="0" Width="100px" ForeColor="Red" />
                    </div>
                </div>
                <br />
                <div class="bloque-titulo">
                    2.- Detalle Diario del Cálculo:
                </div>
                <div class="campo">
                    <asp:GridView ID="dgCalculoHoras"
                        runat="server"
                        AutoGenerateColumns="False"
                        Width="100%"
                        CssClass="grid-reloj"
                        GridLines="None"
                        EmptyDataText="Sin datos..."
                        EmptyDataRowStyle-CssClass="textoEmpty"
                        OnRowDataBound="dgCalculoHoras_RowDataBound">
                        <Columns>
                            <asp:BoundField DataField="FECHA" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" ItemStyle-Font-Bold="true" />
                            <asp:BoundField DataField="DIA" HeaderText="Día" />
                            <asp:BoundField DataField="HORA_ENTRADA_TURNO" HeaderText="Entrada Turno" DataFormatString="{0:HH:mm:ss}" ItemStyle-Font-Italic="true" />
                            <asp:BoundField DataField="HORA_SALIDA_TURNO" HeaderText="Salida Turno" DataFormatString="{0:HH:mm:ss}" ItemStyle-Font-Italic="true" />
                            <asp:BoundField DataField="ENTRADA_REAL" HeaderText="Entrada Real" DataFormatString="{0:HH:mm:ss}" />
                            <asp:BoundField DataField="SALIDA_REAL" HeaderText="Salida Real" DataFormatString="{0:HH:mm:ss}" />
                            <asp:BoundField DataField="TIENE_TURNO" HeaderText="Tiene Turno" />
                            <asp:BoundField DataField="HORAS_TRABAJADAS_TEXTO" HeaderText="Horas Trabajadas" ItemStyle-Font-Bold="true" />
                            <asp:BoundField DataField="HORAS_ATRASO_TEXTO" HeaderText="Atrasos" ItemStyle-ForeColor="Red" />
                            <asp:BoundField DataField="HORAS_EXTRAS_DIURNAS_TEXTO" HeaderText="Extras Diurnas" ItemStyle-ForeColor="Blue" />
                            <asp:BoundField DataField="HORAS_EXTRAS_FESTIVAS_TEXTO" HeaderText="Extras Festivas" ItemStyle-ForeColor="Green" />
                            <asp:BoundField DataField="INASISTENCIA" HeaderText="Inasistencia" />
                        </Columns>
                        <PagerStyle CssClass="GridPager" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
                <br />
                <div class="bloque-titulo">
                    3.- Resultado: 
                    <asp:Label ID="lblEstadoCalculo" runat="server" CssClass="textoNormLeft" />
                </div>
            </div>
        </asp:Panel>
        <asp:Panel ID="pnlEditarMarca" runat="server" CssClass="modal-marca" Style="display: none;">
            <div class="modal-marca-contenido">
                <div class="modal-marca-titulo">
                    <asp:Label ID="lblTituloMarca" runat="server" />
                </div>
                <div class="filtros-grid">
                    <div class="campo">
                        <label>Fecha:</label><asp:TextBox ID="txtFechaMarca" runat="server" CssClass="form-control" Width="130px" Enabled="false" />
                        <ajaxToolkit:CalendarExtender ID="calFechaMarca" runat="server" TargetControlID="txtFechaMarca" Format="dd/MM/yyyy" />
                    </div>
                    <div class="campo">
                        <label>Hora:</label><asp:TextBox ID="txtHoraMarca" runat="server" CssClass="form-control" Width="130px" Height="39px" TextMode="Time" step="1" MaxLength="8" />

                    </div>
                    <div class="campo">
                        <label>Tipo:</label><asp:DropDownList ID="ddlTipoMarca" runat="server" CssClass="form-control" Width="180px">
                            <asp:ListItem Value="0">ENTRADA</asp:ListItem>
                            <asp:ListItem Value="1">SALIDA</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="campo">
                        <label>Centro:</label>
                        <asp:DropDownList ID="ddlCentroMarca" runat="server"
                            CssClass="form-control"
                            AutoPostBack="true"
                            Width="300px"
                            OnSelectedIndexChanged="ddlCentroMarca_SelectedIndexChanged"
                            onchange="mostrarSpinner();">
                        </asp:DropDownList>
                    </div>
                </div>
                <div class="filtros-grid">
                    <div class="campo">
                        <label>Observación:</label><asp:TextBox ID="txtObsMarca" runat="server" CssClass="form-control" MaxLength="800" Width="320px" Height="40px" TextMode="MultiLine" />
                    </div>
                    <div class="campo">
                        <label>Archivo de respaldo (opcional):</label>
                        <div class="archivo-personalizado">
                            <label for="<%= fuRespaldoMarca.ClientID %>" class="btn-archivo" title="Si ya existe un documento, se dejará el ultimo subido como respaldo">
                                <span style="font-size: 14px;">📎 Seleccionar archivo</span>
                            </label>
                            <asp:FileUpload ID="fuRespaldoMarca" runat="server"
                                CssClass="input-archivo-oculto"
                                accept=".pdf,.doc,.docx,.xls,.xlsx,.jpg"
                                onchange="mostrarNombreArchivo(this);" />
                            <asp:Label ID="lblArchivoRespaldo" runat="server" />
                            <span id="nombreArchivoSeleccionado" class="nombre-archivo">Ningún archivo seleccionado</span>
                        </div>
                    </div>
                </div>
                <asp:HiddenField ID="hdIdMarcacion" runat="server" />
                <asp:HiddenField ID="hdIdUserReloj" runat="server" />
                <asp:HiddenField ID="hdIdReloj" runat="server" />
                <asp:HiddenField ID="hdTipoAgrega" runat="server" />
                <br />
                <div class="botones-form">
                    <asp:Button ID="btnGuardarMarca" runat="server"
                        Text="Guardar"
                        CssClass="BotonPortalAzul"
                        OnClick="btnGuardarMarca_Click"
                        OnClientClick="guardarScroll();return validarGuardarMarca();" />
                    <asp:Button ID="btnCancelarMarca" runat="server"
                        Text="Cancelar"
                        CssClass="BotonPortalGris"
                        OnClick="btnCancelarMarca_Click"
                        OnClientClick="guardarScroll();"
                        formnovalidate="formnovalidate" />
                </div>
            </div>
        </asp:Panel>
        <div id="spinnerCarga" class="spinner-overlay" style="display: none;">
            <div class="spinner"></div>
            <div class="spinner-text">
                Cargando Datos, Favor Espere...
            </div>
        </div>
    </form>
</body>
</html>
<script type="text/javascript">
    function validarGuardarMarca() {
        var hora = document.getElementById('<%= txtHoraMarca.ClientID %>').value;
        if (!hora) {
            alert('Debe ingresar una hora Válida.');
            return false;
        }
        mostrarSpinner();
        return true;
    }
</script>

