using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;

/// <summary>Presentación común del cálculo individual y de los informes por trabajador.</summary>
public static class ReporteHoras
{
    private static readonly Dictionary<string, string> titulos = new Dictionary<string, string>
    {
        { "FECHA", "Fecha" }, { "DIA", "Día" }, { "ES_FERIADO", "Feriado" },
        { "TIENE_TURNO", "Turno" }, { "HORA_ENTRADA_TURNO", "Inicio turno" },
        { "HORA_SALIDA_TURNO", "Fin turno" }, { "ENTRADA_REAL", "Entrada" },
        { "SALIDA_REAL", "Salida" }, { "HORAS_TRABAJADAS_TEXTO", "Horas trabajadas" },
        { "HORAS_EXTRAS_TEXTO", "Extras total" }, { "HORAS_EXTRAS_DIURNAS_TEXTO", "Extras diurnas" },
        { "HORAS_EXTRAS_FESTIVAS_TEXTO", "Extras festivas" }, { "INASISTENCIA", "Ausencia (días)" },
        { "SALIDA_COLACION", "Salida colación" }, { "REGRESO_COLACION", "Regreso colación" },
        { "HORAS_COLACION_TEXTO", "Duración colación" }, { "ESTADO_COLACION", "Estado colación" },
        { "HORAS_ATRASO_TEXTO", "Atraso entrada" }, { "HORAS_ATRASO_COLACION_TEXTO", "Atraso colación" },
        { "HORAS_SALIDA_ANTICIPADA_TEXTO", "Salida anticipada" }, { "ESTADO_SALIDA", "Estado salida" },
        { "TOTAL_HORAS_SALIDA_ANTICIPADA_TEXTO", "Salida anticipada" },
        { "TOTAL_DIAS_SALIDA_ANTICIPADA", "Días con salida anticipada" },
        { "HORAS_ATRASO_TOTAL_TEXTO", "Atraso total" },
        { "HORARIO_EXIGIBLE", "Horario exigible" },
        { "HORAS_INASISTENCIA_TEXTO", "Horas de ausencia" },
        { "TOTAL_HORAS_INASISTENCIA_TEXTO", "Horas de ausencia" },
        { "TOTAL_DIAS_PERMISO_COMPLETO", "Jornadas completas" },
        { "TOTAL_DIAS_PERMISO_MEDIO", "Medios días" },
        { "PDF_JORNADA_PERMISO", "Jornada" }, { "PDF_TURNO_ORIGINAL", "Turno original" },
        { "PDF_HORARIO_PERMISO", "Horario del permiso" }, { "PDF_HORARIO_EXIGIBLE", "Horario exigible" },
        { "PDF_HORAS_INASISTENCIA_TEXTO", "Horas de inasistencia" },
        { "TOTAL_DIAS_JUSTIFICADOS", "Días justificados" },
        { "TOTAL_HORAS_PERMISO_TEXTO", "Horas justificadas" },
        { "TOTAL_DIAS_PERMISO_REVISAR", "Días de permiso por revisar" },
        { "HORAS_EXCESO_PERMISO_TEXTO", "Exceso permiso" },
        { "TOTAL_HORAS_EXCESO_PERMISO_TEXTO", "Exceso permiso" },
        { "COMP_INTERMEDIOS", "Intermedios" },
        { "MOV_CANTIDAD", "Permisos intermedios" }, { "MOV_AUSENCIA", "Tiempo fuera por permisos" },
        { "MOV_ANTES", "Salida antes del permiso" }, { "MOV_DESPUES", "Regreso tardío" },
        { "MOV_EXCESO", "Exceso de permiso" }, { "MOV_COLACION", "Atraso de colación" },
        { "MOV_REVISION", "Días con permisos intermedios por revisar" },
        { "MOV_SECUENCIA", "Días con marcas por revisar" },
        { "AUD_FECHA", "Fecha" }, { "AUD_CONCEPTO", "Concepto" }, { "AUD_IDS", "ID de permisos" },
        { "AUD_CANTIDAD", "Cantidad" }, { "AUD_TRAMO", "Horario autorizado" },
        { "AUD_SALIDA", "Salida" }, { "AUD_REGRESO", "Regreso" },
        { "AUD_DURACION", "Duración" }, { "AUD_AUTORIZADOS", "Autorizados" },
        { "AUD_UTILIZADOS", "Utilizados" }, { "AUD_PENDIENTES", "Pendientes" },
        { "AUD_ANTES", "Antes" }, { "AUD_DESPUES", "Después" },
        { "AUD_EXCESO", "Exceso" }, { "AUD_ESTADO", "Estado" },
        { "COMP_FECHA", "Fecha" }, { "COMP_CANTIDAD", "Permisos" },
        { "COMP_INICIO", "Al inicio" }, { "COMP_TERMINO", "Al término" },
        { "COMP_EXIGIBLE", "Horario exigible" }, { "COMP_AUTORIZADAS", "Autorizadas" },
        { "COMP_UTILIZADAS", "Utilizadas" }, { "COMP_NO_UTILIZADAS", "Sin utilizar" },
        { "COMP_PENDIENTES", "Pendientes" }, { "COMP_DIAS_AUSENCIA", "Ausencia (días)" },
        { "COMP_HORAS_AUSENCIA", "Ausencia (horas)" }, { "COMP_ESTADO", "Estado" },
        { "PDF_FECHA", "Fecha" }, { "PDF_TIPO_PERMISO", "Tipo de permiso" },
        { "PDF_CANT_PERMISOS", "Cantidad" }, { "PDF_HORAS_PERMISO_TEXTO", "Horas justificadas" },
        { "PDF_ESTADO_PERMISO", "Estado" },
        { "MES", "Mes" }, { "ANIO", "Año" }, { "TOTAL_DIAS_TRABAJADOS", "Días trabajados" },
        { "TOTAL_HORAS_TRABAJADAS_TEXTO", "Horas trabajadas" },
        { "TOTAL_HORAS_EXTRAS_TEXTO", "Extras total" }, { "TOTAL_HORAS_EXTRAS_DIURNAS_TEXTO", "Extras diurnas" },
        { "TOTAL_HORAS_EXTRAS_FESTIVAS_TEXTO", "Extras festivas" }, { "TOTAL_INASISTENCIAS", "Ausencia (días)" },
        { "TOTAL_HORAS_ATRASO_TEXTO", "Atraso entrada" }, { "TOTAL_HORAS_ATRASO_COLACION_TEXTO", "Atraso colación" },
        { "TOTAL_HORAS_ATRASO_CONSOLIDADO_TEXTO", "Atraso total" }, { "TOTAL_DIAS_ATRASO_COLACION", "Días con atraso de colación" }
    };

    public static bool IncluyePermisos(DataSet calculo)
    {
        if (calculo == null || calculo.Tables.Count < 2 || calculo.Tables[1].Rows.Count == 0)
            return false;

        DataColumnCollection detalle = calculo.Tables[0].Columns;
        DataColumnCollection resumen = calculo.Tables[1].Columns;
        return detalle.Contains("PERMISO_DIA_COMPLETO") && detalle.Contains("FECHA")
            && detalle.Contains("TIPO_PERMISO") && detalle.Contains("CANT_PERMISOS")
            && detalle.Contains("HORAS_PERMISO_TEXTO") && detalle.Contains("ESTADO_PERMISO")
            && resumen.Contains("TOTAL_DIAS_PERMISO_COMPLETO") && resumen.Contains("TOTAL_DIAS_JUSTIFICADOS")
            && resumen.Contains("TOTAL_HORAS_PERMISO_TEXTO") && resumen.Contains("TOTAL_DIAS_PERMISO_REVISAR");
    }

    public static string Dias(object valor)
    {
        if (valor == null || valor == DBNull.Value) return "—";
        return Convert.ToDecimal(valor).ToString("0.00", CultureInfo.GetCultureInfo("es-CL"));
    }

    private static string Hora(object valor)
    {
        if (valor is TimeSpan) return ((TimeSpan)valor).ToString(@"hh\:mm");
        if (valor is DateTime) return ((DateTime)valor).ToString("HH:mm");
        return null;
    }

    private static string Horario(DataRow fila, string inicio, string fin)
    {
        if (!fila.Table.Columns.Contains(inicio) || !fila.Table.Columns.Contains(fin)) return "—";
        string desde = Hora(fila[inicio]);
        string hasta = Hora(fila[fin]);
        return desde == null || hasta == null ? "—" : desde + "–" + hasta;
    }

    // Solo formato para pantalla y PDF. El Excel conserva las horas SQL como datos numéricos.
    public static void PrepararDetalle(DataTable detalle)
    {
        if (detalle.Columns.Contains("HORARIO_EXIGIBLE") || !detalle.Columns.Contains("HORA_ENTRADA_EXIGIBLE"))
            return;

        DataColumn horario = detalle.Columns.Add("HORARIO_EXIGIBLE", typeof(string));
        horario.SetOrdinal(detalle.Columns["HORA_SALIDA_TURNO"].Ordinal + 1);
        if (detalle.Columns.Contains("HORAS_INASISTENCIA_TEXTO"))
            detalle.Columns["HORAS_INASISTENCIA_TEXTO"].SetOrdinal(detalle.Columns["INASISTENCIA"].Ordinal + 1);

        foreach (DataRow fila in detalle.Rows)
        {
            bool sinJornada = Convert.ToInt32(fila["EXIGE_JORNADA"]) == 0;
            bool completaSinMarcas = Convert.ToInt32(fila["PERMISO_DIA_COMPLETO"]) == 1
                && fila.IsNull("ENTRADA_REAL") && fila.IsNull("SALIDA_REAL");
            fila[horario] = sinJornada || completaSinMarcas ? "—"
                : Horario(fila, "HORA_ENTRADA_EXIGIBLE", "HORA_SALIDA_EXIGIBLE");
        }
    }

    public static string DiasExactos(object valor)
    {
        if (valor == null || valor == DBNull.Value) return "—";
        return Convert.ToDecimal(valor).ToString("0.0000", CultureInfo.GetCultureInfo("es-CL"));
    }

    private static string TramosPermiso(DataRow fila)
    {
        // Con dos extremos, el intervalo central sigue siendo exigible.
        if (fila.Table.Columns.Contains("JORNADA_PERMISO")
            && Convert.ToString(fila["JORNADA_PERMISO"]) == "Ambos extremos")
            return Horario(fila, "HORA_ENTRADA_TURNO", "HORA_ENTRADA_EXIGIBLE") + " / "
                 + Horario(fila, "HORA_SALIDA_EXIGIBLE", "HORA_SALIDA_TURNO");
        if (fila.Table.Columns.Contains("CANT_PERMISOS_INTERMEDIOS")
            && Convert.ToInt32(fila["CANT_PERMISOS_INTERMEDIOS"]) > 0 && fila.IsNull("HORA_INICIO_PERMISO"))
            return "Ver auditoría";
        return Horario(fila, "HORA_INICIO_PERMISO", "HORA_FIN_PERMISO");
    }

    // Las duraciones mensuales pueden superar 24 horas. Usar los minutos de SQL.
    public static string HorasCompensatorias(DataRow fila, string concepto, bool mensual = false)
    {
        string campo = (mensual ? "TOTAL_" : "") + "MINUTOS_COMPENSATORIOS_" + concepto;
        if (!fila.Table.Columns.Contains(campo) || fila.IsNull(campo)) return "—";
        return Duracion(fila[campo]);
    }

    private static string Duracion(object valor)
    {
        if (valor == DBNull.Value) return "—";
        int minutos = Convert.ToInt32(valor);
        return (minutos / 60) + "H " + (minutos % 60).ToString("00") + "M";
    }

    // El tercer resultado contiene un registro por bloque o pausa, en orden cronológico.
    // No sumar de nuevo sus importes a los totales diarios o mensuales.
    public static bool IncluyeAuditoria(DataSet calculo)
    {
        return calculo != null && calculo.Tables.Count >= 3 && calculo.Tables[1].Rows.Count > 0
            && calculo.Tables[1].Columns.Contains("TOTAL_PERMISOS_INTERMEDIOS")
            && calculo.Tables[2].Columns.Contains("CONCEPTO") && calculo.Tables[2].Columns.Contains("MINUTOS_EXCESO");
    }

    private static DataTable TablaInforme(string prefijo, params string[] campos)
    {
        DataTable tabla = new DataTable();
        foreach (string campo in campos)
        {
            string nombre = prefijo + campo;
            tabla.Columns.Add(nombre, typeof(string)).Caption = titulos[nombre];
        }
        return tabla;
    }

    public static DataTable ResumenAuditoria(DataSet calculo)
    {
        DataTable tabla = TablaInforme("MOV_", "CANTIDAD", "AUSENCIA", "ANTES", "DESPUES",
            "EXCESO", "COLACION", "REVISION", "SECUENCIA");
        if (!IncluyeAuditoria(calculo)) return tabla;
        DataRow r = calculo.Tables[1].Rows[0];
        tabla.Rows.Add(r["TOTAL_PERMISOS_INTERMEDIOS"], Duracion(r["TOTAL_MINUTOS_AUSENCIA_INTERMEDIA"]),
            Duracion(r["TOTAL_MINUTOS_EXCESO_SALIDA_PERMISO"]), Duracion(r["TOTAL_MINUTOS_EXCESO_REGRESO_PERMISO"]),
            r["TOTAL_HORAS_EXCESO_PERMISO_TEXTO"], r["TOTAL_HORAS_ATRASO_COLACION_TEXTO"],
            r["TOTAL_DIAS_INTERMEDIOS_REVISAR"], r["TOTAL_DIAS_SECUENCIA_REVISAR"]);
        return tabla;
    }

    public static DataTable Auditoria(DataSet calculo)
    {
        DataTable tabla = TablaInforme("AUD_", "FECHA", "CONCEPTO", "IDS", "CANTIDAD", "TRAMO",
            "SALIDA", "REGRESO", "DURACION", "AUTORIZADOS", "UTILIZADOS", "PENDIENTES",
            "ANTES", "DESPUES", "EXCESO", "ESTADO");
        if (!IncluyeAuditoria(calculo)) return tabla;
        foreach (DataRow r in calculo.Tables[2].Rows)
        {
            bool permiso = Convert.ToString(r["CONCEPTO"]) == "Compensatorio";
            bool pausa = Convert.ToString(r["CONCEPTO"]) == "Pausa";
            tabla.Rows.Add(((DateTime)r["FECHA"]).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                r["CONCEPTO"], r["IDS_PERMISOS"], permiso ? r["CANT_PERMISOS"] : DBNull.Value,
                Horario(r, "INICIO_AUTORIZADO", "FIN_AUTORIZADO"),
                r.IsNull("SALIDA") ? "—" : ((DateTime)r["SALIDA"]).ToString("HH:mm:ss"),
                r.IsNull("REGRESO") ? "—" : ((DateTime)r["REGRESO"]).ToString("HH:mm:ss"),
                r["MINUTOS_AUSENCIA"], pausa ? DBNull.Value : r["MINUTOS_AUTORIZADOS"],
                pausa ? DBNull.Value : r["MINUTOS_UTILIZADOS"], permiso ? r["MINUTOS_PENDIENTES"] : DBNull.Value,
                permiso ? r["MINUTOS_EXCESO_SALIDA"] : DBNull.Value, permiso ? r["MINUTOS_EXCESO_REGRESO"] : DBNull.Value,
                r["MINUTOS_EXCESO"], r["ESTADO"]);
        }
        return tabla;
    }

    private static string Intermedios(DataSet calculo, DataRow dia)
    {
        if (!IncluyeAuditoria(calculo)) return "—";
        List<string> tramos = new List<string>();
        foreach (DataRow r in calculo.Tables[2].Rows)
            if (r["FECHA"].Equals(dia["FECHA"]) && Convert.ToString(r["CONCEPTO"]) == "Compensatorio")
                tramos.Add(Horario(r, "INICIO_AUTORIZADO", "FIN_AUTORIZADO"));
        return tramos.Count == 0 ? "—" : string.Join(" / ", tramos);
    }

    public static DataTable CompensatoriosPorFecha(DataSet calculo, bool incluirTotal = false)
    {
        DataTable tabla = new DataTable();
        foreach (string campo in new[] { "FECHA", "CANTIDAD", "INICIO", "INTERMEDIOS", "TERMINO", "EXIGIBLE",
            "AUTORIZADAS", "UTILIZADAS", "NO_UTILIZADAS", "PENDIENTES", "DIAS_AUSENCIA",
            "HORAS_AUSENCIA", "ESTADO" })
            tabla.Columns.Add("COMP_" + campo, typeof(string));

        if (!IncluyePermisos(calculo)) return tabla;
        DataTable detalle = calculo.Tables[0];
        DataRow resumen = calculo.Tables[1].Rows[0];
        if (!detalle.Columns.Contains("PERMISO_COMPENSATORIO")
            || !resumen.Table.Columns.Contains("TOTAL_PERMISOS_COMPENSATORIOS")) return tabla;

        PrepararDetalle(detalle);
        foreach (DataRow fila in detalle.Select("PERMISO_COMPENSATORIO = 1", "FECHA ASC"))
        {
            tabla.Rows.Add(((DateTime)fila["FECHA"]).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                fila["CANT_PERMISOS_COMPENSATORIOS"],
                Horario(fila, "INICIO_COMPENSATORIO_ENTRADA", "FIN_COMPENSATORIO_ENTRADA"),
                Intermedios(calculo, fila),
                Horario(fila, "INICIO_COMPENSATORIO_SALIDA", "FIN_COMPENSATORIO_SALIDA"),
                fila["HORARIO_EXIGIBLE"],
                HorasCompensatorias(fila, "AUTORIZADOS"), HorasCompensatorias(fila, "UTILIZADOS"),
                HorasCompensatorias(fila, "NO_UTILIZADOS"), HorasCompensatorias(fila, "PENDIENTES"),
                DiasExactos(fila["INASISTENCIA"]), fila["HORAS_INASISTENCIA_TEXTO"], fila["ESTADO_COMPENSATORIO"]);
        }

        if (incluirTotal && tabla.Rows.Count > 0)
            tabla.Rows.Add("Total", resumen["TOTAL_PERMISOS_COMPENSATORIOS"], "", "", "", "",
                HorasCompensatorias(resumen, "AUTORIZADOS", true), HorasCompensatorias(resumen, "UTILIZADOS", true),
                HorasCompensatorias(resumen, "NO_UTILIZADOS", true), HorasCompensatorias(resumen, "PENDIENTES", true),
                "", "", resumen["TOTAL_DIAS_COMPENSATORIOS_REVISAR"] + " días por revisar");
        return tabla;
    }

    public static DataTable PermisosPorFecha(DataTable detalle)
    {
        PrepararDetalle(detalle);
        // Incluye también permisos con horario pendiente de revisión, sin mitad válida.
        DataView permisos = new DataView(detalle, "CANT_PERMISOS > 0", "FECHA ASC", DataViewRowState.CurrentRows);
        DataTable tabla = permisos.ToTable(false, "FECHA", "TIPO_PERMISO", "CANT_PERMISOS");
        foreach (string columna in new[] { "JORNADA_PERMISO", "TURNO_ORIGINAL", "HORARIO_PERMISO",
            "HORARIO_EXIGIBLE", "HORAS_PERMISO_TEXTO", "HORAS_INASISTENCIA_TEXTO", "ESTADO_PERMISO" })
            tabla.Columns.Add(columna, typeof(string));

        for (int i = 0; i < permisos.Count; i++)
        {
            DataRow origen = permisos[i].Row;
            DataRow fila = tabla.Rows[i];
            fila["JORNADA_PERMISO"] = detalle.Columns.Contains("JORNADA_PERMISO")
                ? origen["JORNADA_PERMISO"] : "Completa";
            fila["TURNO_ORIGINAL"] = Horario(origen, "HORA_ENTRADA_TURNO", "HORA_SALIDA_TURNO");
            fila["HORARIO_PERMISO"] = TramosPermiso(origen);
            fila["HORARIO_EXIGIBLE"] = detalle.Columns.Contains("HORARIO_EXIGIBLE") ? origen["HORARIO_EXIGIBLE"] : "—";
            fila["HORAS_PERMISO_TEXTO"] = origen["HORAS_PERMISO_TEXTO"];
            fila["HORAS_INASISTENCIA_TEXTO"] = detalle.Columns.Contains("HORAS_INASISTENCIA_TEXTO")
                ? origen["HORAS_INASISTENCIA_TEXTO"] : "—";
            fila["ESTADO_PERMISO"] = origen["ESTADO_PERMISO"];
        }
        return tabla;
    }

    public static void AgregarResumenPdf(ClassPDF pdf, DataSet calculo, string tituloResumen, string tituloPermisos,
        string tituloCompensatorios = "Horas compensatorias",
        string tituloAuditoria = "Auditoría de movimientos intermedios")
    {
        pdf.TablasAdicionales.Add(calculo.Tables[1]);
        pdf.TitulosTablasAdicionales.Add(tituloResumen);
        if (IncluyePermisos(calculo))
        {
            DataTable permisos = PermisosPorFecha(calculo.Tables[0]);
            // Los prefijos evitan que el exportador excluya columnas de otras tablas.
            foreach (DataColumn campo in permisos.Columns)
                campo.ColumnName = "PDF_" + campo.ColumnName;
            AgregarTablaPdf(pdf, permisos, tituloPermisos);
            AgregarTablaPdf(pdf, CompensatoriosPorFecha(calculo, true), tituloCompensatorios);
        }

        // Una colación puede existir aunque no haya ningún permiso en el mes.
        if (!IncluyeAuditoria(calculo)) return;
        DataTable auditoria = Auditoria(calculo);
        if (auditoria.Rows.Count == 0
            && Convert.ToInt32(calculo.Tables[1].Rows[0]["TOTAL_DIAS_SECUENCIA_REVISAR"]) == 0) return;
        AgregarTablaPdf(pdf, ResumenAuditoria(calculo), tituloAuditoria);
        AgregarTablaPdf(pdf, auditoria, "Movimientos por fecha (duraciones en minutos)");
    }

    private static void AgregarTablaPdf(ClassPDF pdf, DataTable tabla, string titulo)
    {
        if (tabla.Rows.Count == 0) return;
        pdf.TablasAdicionales.Add(tabla);
        pdf.TitulosTablasAdicionales.Add(titulo);
    }

    public static void ConfigurarPdf(ClassPDF pdf, DataTable detalle = null)
    {
        pdf.TamanoFuente = 6.5f;
        pdf.RellenoCelda = 1.25f;
        pdf.MargenIzquierdo = pdf.MargenDerecho = 16f;
        pdf.ColumnasSoloHora.AddRange(new[] {
            "HORA_ENTRADA_TURNO", "HORA_SALIDA_TURNO", "ENTRADA_REAL", "SALIDA_REAL",
            "SALIDA_COLACION", "REGRESO_COLACION"
        });
        foreach (string nombre in titulos.Keys)
            pdf.AnchosColumnas[nombre] = 10f;
        pdf.AnchosColumnas["FECHA"] = 12.5f;
        pdf.AnchosColumnas["DIA"] = 11f;
        pdf.AnchosColumnas["TIENE_TURNO"] = 8f;
        pdf.AnchosColumnas["ES_FERIADO"] = 10f;
        pdf.AnchosColumnas["HORAS_TRABAJADAS_TEXTO"] = 12f;
        pdf.AnchosColumnas["INASISTENCIA"] = 11f;
        pdf.AnchosColumnas["HORAS_INASISTENCIA_TEXTO"] = 11f;
        pdf.AnchosColumnas["HORAS_COLACION_TEXTO"] = 11f;
        pdf.AnchosColumnas["ESTADO_COLACION"] = 12f;
        pdf.AnchosColumnas["HORAS_SALIDA_ANTICIPADA_TEXTO"] = 12f;
        pdf.AnchosColumnas["ESTADO_SALIDA"] = 12f;
        pdf.AnchosColumnas["MES"] = 7f;
        pdf.AnchosColumnas["ANIO"] = 8f;
        pdf.AnchosColumnas["TOTAL_INASISTENCIAS"] = 10f;
        pdf.AnchosColumnas["TOTAL_DIAS_JUSTIFICADOS"] = 13f;
        pdf.AnchosColumnas["TOTAL_HORAS_PERMISO_TEXTO"] = 13f;
        pdf.AnchosColumnas["TOTAL_DIAS_PERMISO_REVISAR"] = 13f;
        pdf.AnchosColumnas["HORARIO_EXIGIBLE"] = 15f;
        pdf.AnchosColumnas["TOTAL_DIAS_TRABAJADOS"] = 12f;
        pdf.AnchosColumnas["TOTAL_HORAS_TRABAJADAS_TEXTO"] = 13f;
        pdf.AnchosColumnas["TOTAL_HORAS_SALIDA_ANTICIPADA_TEXTO"] = 12f;
        pdf.AnchosColumnas["TOTAL_DIAS_SALIDA_ANTICIPADA"] = 12f;
        pdf.AnchosColumnas["TOTAL_DIAS_PERMISO_COMPLETO"] = 14f;
        pdf.AnchosColumnas["PDF_TIPO_PERMISO"] = 24f;
        pdf.AnchosColumnas["PDF_CANT_PERMISOS"] = 8f;
        pdf.AnchosColumnas["PDF_ESTADO_PERMISO"] = 18f;
        pdf.AnchosColumnas["PDF_HORARIO_PERMISO"] = 19f;
        pdf.AnchosColumnas["COMP_CANTIDAD"] = 7f;
        pdf.AnchosColumnas["COMP_ESTADO"] = 21f;
        pdf.AnchosColumnas["COMP_INTERMEDIOS"] = 18f;
        pdf.AnchosColumnas["AUD_CONCEPTO"] = 14f;
        pdf.AnchosColumnas["AUD_ESTADO"] = 20f;
        pdf.AnchosColumnas["AUD_TRAMO"] = 13f;
        pdf.AnchosColumnas["AUD_ANTES"] = 7f;
        pdf.AnchosColumnas["AUD_DESPUES"] = 8f;
        pdf.AnchosColumnas["AUD_EXCESO"] = 7f;
        if (detalle != null) PrepararTabla(pdf, detalle);
        foreach (DataTable tabla in pdf.TablasAdicionales)
            PrepararTabla(pdf, tabla);

        DataTable muestra = detalle ?? pdf.TablasAdicionales[0];
        if (muestra.Columns.Contains("MINUTOS_EXCESO_PERMISO"))
            pdf.InformacionAdicional.Add("El atraso total incluye entrada, colación, salida anticipada y exceso de permiso. En la auditoría, Antes y Después indican los minutos fuera del horario autorizado.");
        else if (muestra.Columns.Contains("MINUTOS_SALIDA_ANTICIPADA"))
            pdf.InformacionAdicional.Add("El atraso total suma entrada, exceso de colación cuando corresponda y salida anticipada desde el primer minuto completo.");
        else
            pdf.InformacionAdicional.Add("El procedimiento instalado todavía no incluye las salidas anticipadas.");
        if (muestra.Columns.Contains("PERMISO_COMPENSATORIO"))
            pdf.InformacionAdicional.Add("Las horas compensatorias utilizadas ya están incluidas en las horas justificadas.");
        if (muestra.Columns.Contains("PERMISO_MEDIO_DIA"))
            pdf.InformacionAdicional.Add("El horario exigible indica cuándo corresponde trabajar. En medio día se justifica solo el tiempo del permiso sin trabajo registrado. Los permisos completos con marcas quedan pendientes de revisión.");
        else if (muestra.Columns.Contains("PERMISO_DIA_COMPLETO"))
            pdf.InformacionAdicional.Add("Los permisos completos con marcas quedan pendientes de revisión.");
    }

    private static void PrepararTabla(ClassPDF pdf, DataTable tabla)
    {
        if (tabla.Columns.Contains("FECHA")) PrepararDetalle(tabla);
        foreach (DataColumn columna in tabla.Columns)
        {
            string titulo;
            if (titulos.TryGetValue(columna.ColumnName, out titulo))
                columna.Caption = titulo;
            else if (!pdf.ColumnasExcluir.Contains(columna.ColumnName))
                pdf.ColumnasExcluir.Add(columna.ColumnName);
        }
        // Agrupar los conceptos con el total en el detalle y en el resumen.
        string prefijo = tabla.Columns.Contains("FECHA") ? "" : "TOTAL_";
        string total = prefijo == "" ? "HORAS_ATRASO_TOTAL_TEXTO" : "TOTAL_HORAS_ATRASO_CONSOLIDADO_TEXTO";
        foreach (string campo in new[] { "HORAS_ATRASO_TEXTO", "HORAS_ATRASO_COLACION_TEXTO", "HORAS_SALIDA_ANTICIPADA_TEXTO", "HORAS_EXCESO_PERMISO_TEXTO" })
        {
            DataColumn columna = tabla.Columns[prefijo + campo];
            if (columna == null || !tabla.Columns.Contains(total)) continue;
            int destino = tabla.Columns[total].Ordinal;
            columna.SetOrdinal(columna.Ordinal < destino ? destino - 1 : destino);
        }
    }
}
