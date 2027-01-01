using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;

/// <summary>
/// Descripción: Permite crear archivos excel, y subir archivos al sistema.
/// </summary>
public class ClassExcel
{
    ClassTrabajadores usr = new ClassTrabajadores();
    ClassTurnos tur = new ClassTurnos();
    public ClassExcel()
    {
        //Agregar aquí la lógica del constructor
    }

    public string ls_error { get; set; }

    #region General
    public DataTable LeerExcel(string ruta)
    {
        DataTable dt = new DataTable();
        using (SpreadsheetDocument documento = SpreadsheetDocument.Open(ruta, false))
        {
            WorkbookPart wbPart = documento.WorkbookPart;
            Sheet hoja = wbPart.Workbook.Descendants<Sheet>().First();
            WorksheetPart wsPart = (WorksheetPart)wbPart.GetPartById(hoja.Id);
            SheetData datos = wsPart.Worksheet.Elements<SheetData>().First();
            bool primera = true;
            foreach (Row fila in datos.Elements<Row>())
            {
                // PROCESAR LOS ENCABEZADOS
                if (primera)
                {
                    int cantidadColumnas = ObtenerCantidadColumnas(fila);
                    for (int i = 0; i < cantidadColumnas; i++)
                    {
                        dt.Columns.Add("COL_" + i);
                    }

                    foreach (Cell celda in fila.Elements<Cell>())
                    {
                        int indice = GetIndexColumna(celda.CellReference);
                        if (indice < dt.Columns.Count)
                        {
                            string nombreColumna = LeerCelda(celda, wbPart).Trim().ToLower();

                            if (string.IsNullOrEmpty(nombreColumna))
                            {
                                nombreColumna = "COL_" + indice;
                            }
                            // Evitar nombres duplicados
                            string nombreOriginal = nombreColumna;
                            int contador = 1;
                            while (dt.Columns.Contains(nombreColumna))
                            {
                                nombreColumna = nombreOriginal + "_" + contador;
                                contador++;
                            }
                            dt.Columns[indice].ColumnName = nombreColumna;
                        }
                    }
                    primera = false;
                }
                else
                {
                    // PROCESAR LS DATOS
                    DataRow dr = dt.NewRow();
                    foreach (Cell celda in fila.Elements<Cell>())
                    {
                        int indice = GetIndexColumna(celda.CellReference);
                        if (indice < dt.Columns.Count)
                        {
                            dr[indice] = LeerCelda(celda, wbPart);
                        }
                    }
                    dt.Rows.Add(dr);
                }
            }
        }
        return dt;
    }

    private string LeerCelda(Cell celda, WorkbookPart wbPart)
    {
        if (celda == null)
            return "";

        string valor = celda.InnerText;

        if (celda.DataType != null)
        {
            if (celda.DataType == CellValues.SharedString)
            {
                return wbPart.SharedStringTablePart.SharedStringTable.ChildElements[int.Parse(valor)].InnerText;
            }
        }
        return valor;
    }
    private int GetIndexColumna(string refCelda)
    {
        string columna = new string(refCelda.Where(Char.IsLetter).ToArray());
        int indice = 0;
        foreach (char c in columna)
        {
            indice *= 26;
            indice += c - 'A' + 1;
        }
        return indice - 1;
    }
    public string ValidarColumnas(DataTable dt, string[] columnas)
    {
        string mensaje = "";

        foreach (string columna in columnas)
        {
            if (!dt.Columns.Contains(columna))
            {
                mensaje += "Falta la columna: " + columna + ". ";
            }
        }
        return mensaje;
    }
    private int ObtenerCantidadColumnas(Row fila)
    {
        int mayor = 0;
        foreach (Cell celda in fila.Elements<Cell>())
        {
            int indice = GetIndexColumna(celda.CellReference);
            if (indice > mayor)
                mayor = indice;
        }
        return mayor + 1;
    }
    // CONVERTIR FECHAS EXCEL
    private bool ConvertirFechaExcel(object valor, out DateTime fecha)
    {
        fecha = DateTime.MinValue;

        if (valor == null || valor == DBNull.Value)
            return false;

        string texto = valor.ToString().Trim();

        if (string.IsNullOrEmpty(texto))
            return false;

        string[] formatos = {
            "dd-MM-yyyy",
            "d-M-yyyy",
            "dd/MM/yyyy",
            "d/M/yyyy",
            "yyyy-MM-dd"
        };

        if (DateTime.TryParseExact(
            texto,
            formatos,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out fecha))
        {
            return true;
        }

        // Fecha almacenada como número de serie Excel
        double numero;

        if (double.TryParse(
            texto,
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture,
            out numero))
        {
            try
            {
                fecha = DateTime.FromOADate(numero);
                return true;
            }
            catch
            {
                return false;
            }
        }
        return false;
    }
    #endregion

    #region Validar Excel Turnos
    public List<string> ValidarDatosTurnos(DataTable dt)
    {
        List<string> errores = new List<string>();

        if (dt == null || dt.Rows.Count == 0)
        {
            errores.Add("El archivo Excel no contiene registros.");
            return errores;
        }
        dt.Columns.Add("RUT_NUM");//agregar para obtener solo el rut parte numeros                                  
        HashSet<int> rutsProcesados = new HashSet<int>();// Para controlar RUT duplicados dentro del Excel        
        Dictionary<int, int> filaRut = new Dictionary<int, int>();// Para saber en qué fila apareció originalmente
        for (int i = 0; i < dt.Rows.Count; i++)
        {
            DataRow fila = dt.Rows[i];
            int filaExcel = i + 2;// +2 porque la fila 1 corresponde al encabezado titulo
            string rut = fila["RUT"] == DBNull.Value ? "" : fila["RUT"].ToString().Trim();
            string idTurno = fila["CODIGO_TURNO"] == DBNull.Value ? "" : fila["CODIGO_TURNO"].ToString().Trim();

            // VALIDAR RUT VACIO, LUEGO SI EXISTE
            if (string.IsNullOrWhiteSpace(rut))
            {
                errores.Add("Fila " + filaExcel + ": RUT vacío.");
            }
            else
            {
                string rutVal = usr.ValidarRut(rut);
                int rutNum;
                if (!int.TryParse(rutVal, out rutNum))
                {
                    errores.Add("Fila " + filaExcel + ": " + rutVal + "");
                }
                else
                {
                    fila["RUT_NUM"] = rutVal;
                    if (rutsProcesados.Contains(rutNum))
                    {
                        int filaOriginal = filaRut[rutNum];
                        errores.Add("Fila " + filaExcel + ": RUT " + rut + " está duplicado, en la fila: " + filaOriginal + ".");
                    }
                    else
                    {
                        rutsProcesados.Add(rutNum);
                        filaRut.Add(rutNum, filaExcel);
                    }
                }
            }

            //VALIDAR TURNO VACIO, LUEGO SI EXISTE
            if (string.IsNullOrWhiteSpace(idTurno))
            {
                errores.Add("Fila " + filaExcel + ": CODIGO_TURNO vacío.");
            }
            else
            {
                int id;
                if (!int.TryParse(idTurno, out id))
                {
                    errores.Add("Fila " + filaExcel + ": CODIGO_TURNO es inválido.");
                }
            }
        }
        return errores;
    }
    public List<string> ValidarDatosBD(DataTable dt)
    {
        List<string> erroresBD = new List<string>();

        if (dt == null || dt.Rows.Count == 0)
        {
            erroresBD.Add("El archivo Excel no contiene registros.");
            return erroresBD;
        }
        dt.Columns.Add("IDUSUARIO");//agregar para obtener el id del user
        dt.Columns.Add("IDTURNOS");//agregar para obtener el id del turno
        for (int i = 0; i < dt.Rows.Count; i++)
        {
            DataRow fila = dt.Rows[i];
            int filaExcel = i + 2;
            string rut = fila["RUT_NUM"].ToString().Trim();
            string codTurno = fila["CODIGO_TURNO"].ToString().Trim();
            // VALIDAR RUT SI EXISTE en BD
            usr.ls_rut = rut;
            string rutID = usr.mfDevuelveID();
            if (rutID == "0")
            {
                erroresBD.Add("Fila " + filaExcel + ": el RUT: " + fila["RUT"].ToString() + " no existe en el sistema.");
            }
            else
            {
                fila["IDUSUARIO"] = rutID;
            }
            //VALIDAR TURNO SI EXISTE BD
            tur.ls_codigo = codTurno;
            string idTurno = tur.mfDevuelveIDTurno();
            if (idTurno == "")
            {
                erroresBD.Add("Fila " + filaExcel + ": CODIGO_TURNO no existe, o es inválido.");
            }
            else
            {
                fila["IDTURNOS"] = idTurno;
            }
        }
        return erroresBD;
    }
    #endregion

    #region revisar y validar Excel Permisos 
    public void AgrColAuxPermisos(DataTable dt)
    {
        if (!dt.Columns.Contains("RUT_NUM"))
            dt.Columns.Add("RUT_NUM", typeof(string));

        if (!dt.Columns.Contains("IDUSUARIO"))
            dt.Columns.Add("IDUSUARIO", typeof(int));

        if (!dt.Columns.Contains("IDTIPOPERMISO"))
            dt.Columns.Add("IDTIPOPERMISO", typeof(int));

        if (!dt.Columns.Contains("JORNADA_PERMISO"))
            dt.Columns.Add("JORNADA_PERMISO", typeof(string));

        if (!dt.Columns.Contains("DIAS_VALIDOS"))
            dt.Columns.Add("DIAS_VALIDOS", typeof(decimal));

        if (!dt.Columns.Contains("ESTADO_VALIDACION"))
            dt.Columns.Add("ESTADO_VALIDACION", typeof(string));

        if (!dt.Columns.Contains("OBSERVACION"))
            dt.Columns.Add("OBSERVACION", typeof(string));

        if (!dt.Columns.Contains("FECHA_INI_VALIDADA"))
            dt.Columns.Add("FECHA_INI_VALIDADA", typeof(DateTime));

        if (!dt.Columns.Contains("FECHA_FIN_VALIDADA"))
            dt.Columns.Add("FECHA_FIN_VALIDADA", typeof(DateTime));

        if (!dt.Columns.Contains("HINICIO_VALIDADO"))
            dt.Columns.Add("HINICIO_VALIDADO", typeof(DateTime));

        if (!dt.Columns.Contains("HTERMINO_VALIDADO"))
            dt.Columns.Add("HTERMINO_VALIDADO", typeof(DateTime));

        if (!dt.Columns.Contains("IDPERMISO_GENERADO"))
            dt.Columns.Add("IDPERMISO_GENERADO", typeof(int));

        if (!dt.Columns.Contains("JORNADA_MODIFICADA"))
            dt.Columns.Add("JORNADA_MODIFICADA", typeof(bool));

        // 2. Crear columna con número de fila original del Excel
        dt.Columns.Add("FILA_EXCEL", typeof(int));
        int numeroFila = 2;
        foreach (DataRow fila in dt.Rows)
        {
            fila["FILA_EXCEL"] = numeroFila;
            numeroFila++;
        }
    }

    public List<string> ValidarDatosPermisos(DataTable dt)
    {
        List<string> errores = new List<string>();

        if (dt == null || dt.Rows.Count == 0)
        {
            errores.Add("El archivo Excel no contiene registros.");
            return errores;
        }

        for (int i = 0; i < dt.Rows.Count; i++)
        {
            DataRow fila = dt.Rows[i];
            int filaExcel = i + 2;
            List<string> erroresFila = new List<string>();
            // Limpiar resultado anterior
            fila["ESTADO_VALIDACION"] = "";
            fila["OBSERVACION"] = "";

            // 1. VALIDAR RUT, DV E IDENTIFICAR TRABAJADOR
            string rut = fila["rut"] == DBNull.Value
                ? ""
                : fila["rut"].ToString().Trim();

            string dv = fila["vrut"] == DBNull.Value
                ? ""
                : fila["vrut"].ToString().Trim().ToUpper();

            int rutNumero;

            if (string.IsNullOrWhiteSpace(rut))
            {
                erroresFila.Add("RUT vacío.");
            }
            else if (!int.TryParse(rut, out rutNumero) || rutNumero <= 0)
            {
                erroresFila.Add("RUT inválido.");
            }
            else
            {
                string dvCalculado = usr.CalcularDV(rutNumero);

                // Si no viene DV en Excel, lo calculamos
                if (string.IsNullOrWhiteSpace(dv))
                {
                    dv = dvCalculado;
                    fila["vrut"] = dvCalculado;
                }
                else if (!dv.Equals(dvCalculado, StringComparison.OrdinalIgnoreCase))
                {
                    erroresFila.Add("Dígito verificador incorrecto.");
                }

                if (erroresFila.Count == 0)
                {
                    fila["RUT_NUM"] = rutNumero.ToString();

                    // Buscar trabajador en M_USUARIOS
                    usr.ls_rut = rutNumero.ToString();
                    DataSet dsUsuario = usr.ConsultarID();
                    if (dsUsuario.Tables.Count == 0 ||
                        dsUsuario.Tables[0].Rows.Count == 0)
                    {
                        erroresFila.Add("Trabajador no existe en el sistema.");
                    }
                    else
                    {
                        DataRow usuario = dsUsuario.Tables[0].Rows[0];
                        string dvBD = usuario["DV"].ToString().Trim().ToUpper();
                        // Comparar DV con el registrado en RRHH
                        if (!dv.Equals(dvBD, StringComparison.OrdinalIgnoreCase))
                        {
                            erroresFila.Add("El dígito verificador no coincide con el registrado en RRHH.");
                        }
                        else
                        {
                            fila["IDUSUARIO"] = usuario["IDUSUARIO"];
                            fila["vrut"] = dvBD;

                            fila["nombre"] = usuario["NOMBRE"].ToString() + " " + usuario["AP_PATERNO"].ToString() + " " + usuario["AP_MATERNO"].ToString();
                        }
                    }
                }
            }

            // 2. VALIDAR CODIGO DE AUSENCIA
            int codigoAusencia;

            if (!int.TryParse(fila["codtipoausencia"].ToString().Trim(), out codigoAusencia))
            {
                erroresFila.Add("Código de ausencia inválido.");
            }
            else
            {
                int idTipoPermiso = ObtenerTipoPermiso(codigoAusencia);
                if (idTipoPermiso == 0)
                {
                    erroresFila.Add("Código de ausencia no reconocido: " + codigoAusencia);
                }
                else
                {
                    fila["IDTIPOPERMISO"] = idTipoPermiso;
                }
            }

            // 3. VALIDAR FECHAS
            DateTime fechaInicio;
            DateTime fechaTermino;

            bool inicioValido = ConvertirFechaExcel(fila["fechainicio"], out fechaInicio);
            bool terminoValido = ConvertirFechaExcel(fila["fechatermino"], out fechaTermino);

            if (!inicioValido || !terminoValido)
            {
                erroresFila.Add("Fecha de inicio o término inválida.");
            }
            else
            {
                fila["FECHA_INI_VALIDADA"] = fechaInicio;
                fila["FECHA_FIN_VALIDADA"] = fechaTermino;

                if (fechaInicio.Date > fechaTermino.Date)
                    erroresFila.Add("La fecha inicial no puede ser posterior a la fecha final.");
            }

            // 4. VALIDAR DIAS INFORMADOS
            decimal diasExcel = 0;
            bool diasValidos = decimal.TryParse(
                fila["dias_ausencia"].ToString().Trim(),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out diasExcel);

            // Intentar formato decimal con coma
            if (!diasValidos)
            {
                diasValidos = decimal.TryParse(
                    fila["dias_ausencia"].ToString().Trim(),
                    System.Globalization.NumberStyles.Any,
                    new System.Globalization.CultureInfo("es-CL"),
                    out diasExcel);
            }

            if (!diasValidos || diasExcel <= 0)
            {
                erroresFila.Add("Cantidad de días inválida.");
            }

            // 5. REGLAS SEGUN TIPO DE PERMISO
            if (erroresFila.Count == 0)
            {
                int idTipo = Convert.ToInt32(fila["IDTIPOPERMISO"]);

                if (idTipo == 2) // LICENCIA MEDICA
                {
                    decimal diasCalculados = (fechaTermino.Date - fechaInicio.Date).Days + 1;

                    fila["DIAS_VALIDOS"] = diasCalculados;

                    // Comprobar que el Excel informe los mismos días
                    if (diasExcel != diasCalculados)
                    {
                        erroresFila.Add("Los días informados en Excel (" + diasExcel + ") no coinciden con los días " + "calendario calculados (" + diasCalculados + ").");
                    }
                }
                else if (idTipo == 1) // FERIADO LEGAL
                {
                    // Los días se calcularán según el turno en SQL.
                    fila["DIAS_VALIDOS"] = DBNull.Value;
                }
                else if (idTipo == 3) // ADMINISTRATIVO
                {
                    if (diasExcel != 0.5m && diasExcel != 1m)
                    {
                        erroresFila.Add("El permiso administrativo debe ser de 0.5 o 1 día.");
                    }
                    else
                    {
                        fila["DIAS_VALIDOS"] = diasExcel;

                        if (diasExcel == 0.5m)
                        {
                            if (fechaInicio.Date != fechaTermino.Date)
                            {
                                erroresFila.Add("Un permiso administrativo parcial debe corresponder a un solo día.");
                            }
                            else
                            {
                                fila["JORNADA_PERMISO"] = "";
                            }
                        }
                        else
                        {
                            fila["JORNADA_PERMISO"] = "C";
                        }
                    }
                }
            }

            // 6. RESULTADO DE LA FILA
            if (erroresFila.Count > 0)
            {
                fila["ESTADO_VALIDACION"] = "ERROR";
                fila["OBSERVACION"] = string.Join(" ", erroresFila.ToArray());

                errores.Add("Fila " + filaExcel + ": " + string.Join(" ", erroresFila.ToArray()));
            }
            else
            {
                int idTipo = Convert.ToInt32(fila["IDTIPOPERMISO"]);

                if (idTipo == 3 && Convert.ToDecimal(fila["DIAS_VALIDOS"]) == 0.5m)
                {
                    fila["ESTADO_VALIDACION"] = "PENDIENTE JORNADA";
                    fila["OBSERVACION"] = "Debe seleccionar mañana o tarde.";
                }
                else
                {
                    fila["ESTADO_VALIDACION"] = "PENDIENTE BD";
                    fila["OBSERVACION"] = "Pendiente de validación contra la base de datos.";
                }
            }
        }
        return errores;
    }

    // HOMOLOGAR CODIGO DE AUSENCIA
    private int ObtenerTipoPermiso(int codigo)
    {
        switch (codigo)
        {
            case 1:
                return 1; // Feriado legal

            case 2:
                return 3; // Administrativo

            case -1:
                return 2; // Licencia médica

            default:
                return 0;
        }
    }

    #endregion

    #region  Validar Excel Horas Extra
    public List<string> mfValidarDatosHorasExtra(DataTable dt)
    {
        List<string> errores = new List<string>();
        // Controlar duplicados dentro del mismo Excel.
        HashSet<string> registros = new HashSet<string>();
        foreach (DataRow fila in dt.Rows)
        {
            List<string> observaciones = new List<string>();

            int rut = 0;
            int diurnas = 0;
            int festivas = 0;
            int mes = 0;
            int anio = 0;

            string dv = Convert.ToString(fila["DV"]).Trim().ToUpper();

            // RUT
            if (!int.TryParse(Convert.ToString(fila["RUT"]), out rut) || rut <= 0)
            {
                observaciones.Add("RUT inválido.");
            }
            else
            {
                string dvCalculado = usr.CalcularDV(rut).ToString().ToUpper();

                if (dv != dvCalculado)
                    observaciones.Add("Dígito verificador incorrecto.");
            }

            // Horas diurnas
            if (!int.TryParse(Convert.ToString(fila["HEXT_DIURNA"]), out diurnas))
                observaciones.Add("Horas diurnas inválidas.");

            // Horas festivas
            if (!int.TryParse(Convert.ToString(fila["HEXT_FESTIVA"]), out festivas))
                observaciones.Add("Horas festivas inválidas.");

            if (diurnas < 0 || festivas < 0)
                observaciones.Add("Las horas no pueden ser negativas.");

            if (diurnas == 0 && festivas == 0)
                observaciones.Add("Debe ingresar horas diurnas o festivas.");

            // Mes
            if (!int.TryParse(Convert.ToString(fila["MES"]), out mes) || mes < 1 || mes > 12)
            {
                observaciones.Add("Mes inválido. Debe estar entre 1 y 12.");
            }
            else
            {
                string[] meses = {
                "", "Enero", "Febrero", "Marzo", "Abril",
                "Mayo", "Junio", "Julio", "Agosto",
                "Septiembre", "Octubre", "Noviembre", "Diciembre"
            };

                fila["MES_NOMBRE"] = meses[mes];
            }

            // Año
            if (!int.TryParse(Convert.ToString(fila["ANIO"]), out anio) ||
                anio < 2000 || anio > 2100)
            {
                observaciones.Add("Año inválido.");
            }

            // Duplicado dentro del archivo.
            if (rut > 0 && mes >= 1 && mes <= 12 && anio > 0)
            {
                string clave = rut + "-" + dv + "-" + mes + "-" + anio;

                if (!registros.Add(clave))
                    observaciones.Add("Trabajador duplicado para el mismo mes y año en el Excel.");
            }

            if (observaciones.Count > 0)
            {
                fila["ESTADO_VALIDACION"] = "ERROR";
                fila["OBSERVACION"] = string.Join(" ", observaciones);

                errores.Add("Fila " + fila["FILA_EXCEL"] + ": " + fila["OBSERVACION"]);
            }
        }
        return errores;
    }
    public void mfAgregarColumnasAuxiliaresHoras(DataTable dt)
    {
        dt.Columns.Add("FILA_EXCEL", typeof(int));
        dt.Columns.Add("IDUSUARIO", typeof(int));
        dt.Columns.Add("IDHEXTRAS", typeof(int));
        dt.Columns.Add("MES_NOMBRE", typeof(string));
        dt.Columns.Add("ESTADO_VALIDACION", typeof(string));
        dt.Columns.Add("OBSERVACION", typeof(string));

        int filaExcel = 2;

        foreach (DataRow fila in dt.Rows)
        {
            fila["FILA_EXCEL"] = filaExcel++;
            fila["IDUSUARIO"] = 0;
            fila["IDHEXTRAS"] = 0;
            fila["MES_NOMBRE"] = "";
            fila["ESTADO_VALIDACION"] = "PENDIENTE BD";
            fila["OBSERVACION"] = "";
        }
    }
    #endregion
}