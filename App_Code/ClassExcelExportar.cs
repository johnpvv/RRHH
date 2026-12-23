using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;

/// <summary>
/// Descripción: Permite generar un archivo excel nativo con openxml para exportar datos del sistema, pasando datatable o dataSet
/// </summary>
public class ClassExcelExportar
{
    public List<string> ColumnasExcluir { get; private set; }
    public List<string> ColumnasSoloHora { get; private set; }
    public List<string> ColumnasSoloFecha { get; private set; }
    public List<string> NombresHojas { get; set; }
    public ClassExcelExportar()
    {
        ColumnasExcluir = new List<string>();
        ColumnasSoloHora = new List<string>();
        ColumnasSoloFecha = new List<string>();
        NombresHojas = new List<string>();
    }

    public void Exportar(DataSet ds, string nombreArchivo)
    {
        if (ds == null || ds.Tables.Count == 0)
            return;

        if (NombresHojas != null && NombresHojas.Count > 0)
        {
            List<DataTable> tablas = ds.Tables.Cast<DataTable>().ToList();
            ExportarLibro(tablas, nombreArchivo, NombresHojas);
            return;
        }

        Exportar(ds.Tables[0], nombreArchivo);
    }

    public void Exportar(DataTable dt, string nombreArchivo)
    {
        if (dt == null)
            return;

        ExportarLibro(new List<DataTable> { dt }, nombreArchivo, null);
    }

    private void ExportarLibro(List<DataTable> tablas, string nombreArchivo, IList<string> nombresHojas)
    {
        if (tablas == null || tablas.Count == 0 ||
            tablas.All(dt => dt == null || dt.Columns.Count == 0 || dt.Columns.Cast<DataColumn>().All(c => ColumnasExcluir.Contains(c.ColumnName))))
            return;

        using (MemoryStream ms = new MemoryStream())
        {
            using (SpreadsheetDocument document = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook))
            {
                WorkbookPart workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new Workbook();

                WorkbookStylesPart stylesPart = workbookPart.AddNewPart<WorkbookStylesPart>();

                stylesPart.Stylesheet = new Stylesheet(
                    new NumberingFormats(
                        new NumberingFormat
                        {
                            NumberFormatId = 164,
                            FormatCode = "dd-mm-yyyy hh:mm:ss"
                        },
                        new NumberingFormat
                        {
                            NumberFormatId = 165,
                            FormatCode = "dd-mm-yyyy"
                        },
                        new NumberingFormat
                        {
                            NumberFormatId = 166,
                            FormatCode = "hh:mm:ss"
                        }
                    ),
                    new Fonts(
                        new Font(),
                        new Font(new Bold())
                    ),
                    new Fills(
                        new Fill(new PatternFill { PatternType = PatternValues.None }),
                        new Fill(new PatternFill { PatternType = PatternValues.Gray125 })
                    ),
                    new Borders(
                        new Border()
                    ),
                    new CellStyleFormats(
                        new CellFormat()
                    ),
                    new CellFormats(
                        new CellFormat(),
                        new CellFormat { FontId = 1 },
                        new CellFormat
                        {
                            NumberFormatId = 164,
                            ApplyNumberFormat = true
                        },
                        new CellFormat
                        {
                            NumberFormatId = 165,
                            ApplyNumberFormat = true
                        },
                        new CellFormat
                        {
                            NumberFormatId = 166,
                            ApplyNumberFormat = true
                        }
                    )
                );
                stylesPart.Stylesheet.Save();
                Sheets sheets = workbookPart.Workbook.AppendChild(new Sheets());
                uint idHoja = 1;
                for (int i = 0; i < tablas.Count; i++)
                {
                    string nombreHoja = nombresHojas != null && i < nombresHojas.Count && !string.IsNullOrWhiteSpace(nombresHojas[i])
                        ? nombresHojas[i]
                        : "Hoja" + (i + 1).ToString(CultureInfo.InvariantCulture);
                    AgregarHoja(workbookPart, sheets, tablas[i], idHoja, nombreHoja);
                    idHoja++;
                }
                workbookPart.Workbook.Save();
            }
            Descargar(ms, nombreArchivo);
        }
    }

    private void AgregarHoja(WorkbookPart workbookPart, Sheets sheets, DataTable dt, uint id, string nombre)
    {
        if (dt == null || dt.Columns.Count == 0 || dt.Columns.Cast<DataColumn>().All(c => ColumnasExcluir.Contains(c.ColumnName)))
            return;

        dt = dt.Copy();
        foreach (string columna in ColumnasExcluir)
            if (dt.Columns.Contains(columna))
                dt.Columns.Remove(columna);
        if (dt.Columns.Count == 0)
            return;
        WorksheetPart worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
        SheetData sheetData = new SheetData();
        worksheetPart.Worksheet = new Worksheet(sheetData);

        Sheet sheet = new Sheet
        {
            Name = nombre,
            SheetId = id,
            Id = workbookPart.GetIdOfPart(worksheetPart)
        };

        sheets.Append(sheet);
        // Anchos de columnas
        List<int> anchos = new List<int>();

        foreach (DataColumn column in dt.Columns)
            anchos.Add(column.ColumnName.Length);

        // Encabezado
        Row headerRow = new Row();
        for (int i = 0; i < dt.Columns.Count; i++)
        {
            Cell cell = new Cell
            {
                DataType = CellValues.InlineString,
                StyleIndex = 1,
                InlineString = new InlineString(
                    new Text(dt.Columns[i].ColumnName)
                )
            };
            headerRow.Append(cell);
        }
        sheetData.Append(headerRow);
        // Datos
        foreach (DataRow row in dt.Rows)
        {
            Row dataRow = new Row();

            for (int i = 0; i < dt.Columns.Count; i++)
            {
                object valor = row[i];
                // Identificar si la columna es solo hora
                bool soloHora = ColumnasSoloHora.Any(
                    c => string.Equals(
                        c,
                        dt.Columns[i].ColumnName,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
                bool soloFecha = ColumnasSoloFecha.Any(
                    c => string.Equals(
                        c,
                        dt.Columns[i].ColumnName,
                        StringComparison.OrdinalIgnoreCase
                    )
                );

                string texto = "";
                if (valor != DBNull.Value && valor != null)
                {
                    if (soloHora && valor is DateTime)
                        texto = ((DateTime)valor).ToString("HH:mm:ss");
                    else if (soloHora && valor is TimeSpan)
                        texto = ((TimeSpan)valor).ToString(@"hh\:mm\:ss");
                    else if (soloFecha && valor is DateTime)
                        texto = ((DateTime)valor).ToString("dd/MM/yyyy");
                    else
                        texto = valor.ToString();
                }
                if (texto.Length > anchos[i])
                    anchos[i] = texto.Length;

                dataRow.Append(CrearCelda(valor, soloHora, soloFecha));
            }
            sheetData.Append(dataRow);
        }
        // Aplicar anchos
        Columns columns = new Columns();

        for (int i = 0; i < anchos.Count; i++)
        {
            double ancho = Math.Min(anchos[i] + 2, 50);

            columns.Append(new Column
            {
                Min = (uint)(i + 1),
                Max = (uint)(i + 1),
                Width = ancho,
                CustomWidth = true
            });
        }
        worksheetPart.Worksheet.InsertAt(columns, 0);
        worksheetPart.Worksheet.Save();
    }

    private static Cell CrearCelda(object valor, bool soloHora = false, bool soloFecha = false)
    {
        if (valor == null || valor == DBNull.Value)
        {
            return new Cell
            {
                DataType = CellValues.InlineString,
                InlineString = new InlineString(new Text(""))
            };
        }

        if (soloHora)
        {
            double valorHora;

            if (valor is DateTime)
                valorHora = ((DateTime)valor).TimeOfDay.TotalDays;
            else if (valor is TimeSpan)
                valorHora = ((TimeSpan)valor).TotalDays;
            else
            {
                DateTime fecha;

                if (DateTime.TryParse(valor.ToString(), out fecha))
                    valorHora = fecha.TimeOfDay.TotalDays;
                else
                {
                    TimeSpan hora;

                    if (TimeSpan.TryParse(valor.ToString(), out hora))
                        valorHora = hora.TotalDays;
                    else
                        return new Cell
                        {
                            DataType = CellValues.InlineString,
                            InlineString = new InlineString(new Text(valor.ToString()))
                        };
                }
            }

            return new Cell
            {
                DataType = CellValues.Number,
                StyleIndex = 4,
                CellValue = new CellValue(valorHora.ToString(CultureInfo.InvariantCulture))
            };
        }
        if (soloFecha)
        {
            DateTime fecha;

            if (valor is DateTime)
                fecha = (DateTime)valor;
            else if (!DateTime.TryParse(valor.ToString(), out fecha))
            {
                return new Cell
                {
                    DataType = CellValues.InlineString,
                    InlineString = new InlineString(new Text(valor.ToString()))
                };
            }

            return new Cell
            {
                DataType = CellValues.Number,
                StyleIndex = 3, // Formato fecha dd/MM/yyyy
                CellValue = new CellValue(fecha.Date.ToOADate().ToString(CultureInfo.InvariantCulture))
            };
        }
        if (valor is DateTime)
        {
            DateTime fecha = (DateTime)valor;

            return new Cell
            {
                DataType = CellValues.Number,
                StyleIndex = 2,
                CellValue = new CellValue(fecha.ToOADate().ToString(CultureInfo.InvariantCulture))
            };
        }


        if (valor is int || valor is long || valor is short ||
            valor is decimal || valor is double || valor is float)
        {
            return new Cell
            {
                DataType = CellValues.Number,
                CellValue = new CellValue(Convert.ToString(valor, CultureInfo.InvariantCulture))
            };
        }

        return new Cell
        {
            DataType = CellValues.InlineString,
            InlineString = new InlineString(new Text(valor.ToString())
            )
        };
    }
    private static void Descargar(MemoryStream ms, string nombreArchivo)
    {
        HttpResponse response = HttpContext.Current.Response;
        response.Clear();
        response.ClearHeaders();
        response.ClearContent();
        response.Buffer = true;

        response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombreArchivo + ".xlsx\"");
        response.AddHeader("Content-Length", ms.Length.ToString());
        ms.Position = 0;
        ms.CopyTo(response.OutputStream);
        response.Flush();
        HttpContext.Current.ApplicationInstance.CompleteRequest();
    }
}
