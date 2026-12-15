using System;
using System.Data;
using System.Data.SqlClient;

/// <summary>
/// Clase de los metodos para RRHH, sistema de personas
/// </summary>
public class ClassTrabajadores
{
    modFunciones modfun = new modFunciones();
    BaseDatos bd = new BaseDatos();
    System.Data.SqlClient.SqlConnection con = null;

    public ClassTrabajadores()
    {

    }

    public string ls_iduser { get; set; }
    public string ls_obs { get; set; }
    public string ls_desc { get; set; }
    public string mfFechaAnt { get; set; }
    public string ls_nomb { get; set; }
    public string ls_nomb_soc { get; set; }
    public string ls_pat { get; set; }
    public string ls_mat { get; set; }
    public string ls_rut { get; set; }
    public string ls_dv { get; set; }
    public string ls_dir { get; set; }
    public string ls_reg { get; set; }
    public string ls_elim { get; set; }
    public string ls_idcomuna { get; set; }
    public string ls_idregion { get; set; }
    public string ls_idprevision { get; set; }
    public string ls_tel1 { get; set; }
    public string ls_tel2 { get; set; }
    public string ls_obs1 { get; set; }
    public string ls_obs2 { get; set; }
    public string ls_mail { get; set; }
    public string ls_fnac { get; set; }
    public string ls_sexo { get; set; }
    public string ls_estciv { get; set; }
    public string ls_idestado { get; set; }
    public string ls_centro { get; set; }

    public DataSet mfBuscarPersonas()
    {
        string lsSql;
        string lsWhere = "";
        DataSet ds;

        if (ls_elim == "3")
        {
            lsWhere += " AND IDESTADO = " + ls_elim + " ";
        }
        else
        {
            lsWhere = " AND IDESTADO <> 3 ";
        }

        if (!string.IsNullOrWhiteSpace(ls_rut))
        {
            lsWhere += " AND RUT = " + ls_rut.Trim().Replace("'", "'' ");
        }

        if (!string.IsNullOrWhiteSpace(ls_nomb))
        {
            lsWhere +=
                " AND (NOMBRE LIKE '%" +
                ls_nomb.Trim().Replace("'", "''") +
                "%') ";
        }
        if (!string.IsNullOrWhiteSpace(ls_pat))
        {
            lsWhere +=
                " AND (AP_PATERNO LIKE '%" +
                ls_pat.Trim().Replace("'", "''") +
                "%') ";
        }
        if (!string.IsNullOrWhiteSpace(ls_mat))
        {
            lsWhere +=
                " AND (AP_MATERNO LIKE '%" +
                ls_mat.Trim().Replace("'", "''") +
                "%') ";
        }
        lsSql =
            "SELECT " +
            "RUT, " +
            "DV, " +
            "CONVERT(VARCHAR,RUT) + '-' + DV as RUT_C, " +
            "IDUSUARIO, " +
            "NOMBRE, " +
            "ISNULL(AP_PATERNO,'') as AP_PATERNO, " +
            "ISNULL(AP_MATERNO,'') as AP_MATERNO, " +
            "CASE WHEN IDESTADO = 1 THEN 'VIGENTE' " +
            "WHEN IDESTADO = 2 THEN 'MODIFICADO' " +
            "ELSE 'ELIMINADO' END ESTADO," +
            "DIRECCION, " +
            "FONO1, " +
            "FONO2, " +
            "EMAIL " +
            "FROM " + modConstantes.gsDbRH + "M_USUARIOS " +
            "WHERE 1=1 " +
            lsWhere +
            "ORDER BY AP_PATERNO, AP_MATERNO, NOMBRE";
        con = bd.fnGetConn();
        ds = bd.Fill(con, lsSql);
        con.Close();
        return ds;
    }
    //public DataSet ConsultarID()
    //{
    //    DataSet aoCod;

    //    string lsSql;

    //    //' Recupera registros.
    //    lsSql =
    //        "SELECT " +
    //        "P.IDUSUARIO, " +
    //        "P.RUT, " +
    //        "P.DV, " +
    //        "P.NOMBRE, " +
    //        "ISNULL(P.NOMBRE_SOCIAL,'') NOMBRE_SOCIAL, " +
    //        "ISNULL(P.AP_PATERNO,'') AP_PATERNO, " +
    //        "ISNULL(P.AP_MATERNO,'') AP_MATERNO, " +
    //        "P.DIRECCION, " +
    //        "P.FECHA_NACIMIENTO, " +
    //        "P.SEXO, " +
    //        "P.EST_CIVIL, " +
    //        "P.IDREGION, " +
    //        "P.IDCOMUNA, " +
    //        "P.IDPREVISION, " +
    //        "P.FONO1, " +
    //        "P.FONO2, " +
    //        "P.OBS_FONO1, " +
    //        "P.OBS_FONO2, " +
    //        "P.EMAIL, " +
    //        "P.IDESTADO, " +
    //        "P.F_H_CREA, " +
    //        "UOP.DESCRIPCION AS CENTRO," +
    //        "ISNULL(P.CODUNIOP,0) as IDCENTRO, " +
    //        "P.OBSERVACION " +
    //        "FROM " + modConstantes.gsDbRH + "M_USUARIOS P " +
    //        "LEFT JOIN " + modConstantes.gsDbRH + "M_UNIDAD_OPERATIVA UOP ON UOP.CODUNIOP = P.CODUNIOP " +
    //        "WHERE	(P.RUT = " + ls_rut + " ) ";

    //    con = bd.fnGetConnRH();
    //    aoCod = bd.Fill(con, lsSql);
    //    con.Close();
    //    return aoCod;
    //}
    public DataSet ConsultarID()
    {
        DataSet aoCod = new DataSet();

        string lsSql = @"
        SELECT
            P.IDUSUARIO,
            P.RUT,
            P.DV,
            P.NOMBRE,
            ISNULL(P.NOMBRE_SOCIAL,'') AS NOMBRE_SOCIAL,
            ISNULL(P.AP_PATERNO,'') AS AP_PATERNO,
            ISNULL(P.AP_MATERNO,'') AS AP_MATERNO,
            P.DIRECCION,
            P.FECHA_NACIMIENTO,
            P.SEXO,
            P.EST_CIVIL,
            P.IDREGION,
            P.IDCOMUNA,
            P.IDPREVISION,
            P.FONO1,
            P.FONO2,
            P.OBS_FONO1,
            P.OBS_FONO2,
            P.EMAIL,
            P.IDESTADO,
            P.F_H_CREA,
            UOP.DESCRIPCION AS CENTRO,
            ISNULL(P.CODUNIOP,0) AS IDCENTRO,
            P.OBSERVACION
        FROM " + modConstantes.gsDbRH + @"M_USUARIOS P
        LEFT JOIN " + modConstantes.gsDbRH + @"M_UNIDAD_OPERATIVA UOP
            ON UOP.CODUNIOP = P.CODUNIOP
        WHERE P.RUT = @RUT";

        using (SqlConnection cn = bd.fnGetConnRH())
        using (SqlCommand cmd = new SqlCommand(lsSql, cn))
        {
            cmd.Parameters.Add("@RUT", SqlDbType.VarChar).Value = ls_rut;

            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                da.Fill(aoCod);
            }
        }

        return aoCod;
    }
    public string mfExistePersona()
    {
        string lsRet = "";
        con = bd.fnGetConnRH();
        try
        {
            string lsSql;
            lsSql = "SELECT P.RUT " +
                    "FROM " + modConstantes.gsDbRH + "M_USUARIOS P " +
                    "WHERE (P.RUT = " + ls_rut + " ) ";
            lsRet = bd.ExecuteScalar(con, lsSql);
            if (lsRet == "") lsRet = "0";
            con.Close();
        }
        catch (Exception e)
        {
            con.Close();
            lsRet = "0";
        }
        return lsRet;
    }
    public string CrearUsuario(bool Nuevo)
    {
        string lsRet = "";
        string lsSql = "";

        if (Nuevo == true)
        {
            lsSql = "INSERT INTO M_USUARIOS( " +
                    "Rut, " +
                    "Dv, " +
                    "Idprevision, " +
                    "Idregion,  " +
                    "Idcomuna, " +
                    "est_civil, " +
                    "Nombre,  " +
                    "Nombre_Social,  " +
                    "AP_Paterno, " +
                    "AP_Materno,  " +
                    "FECHA_NACIMIENTO,  " +
                    "SEXO,  " +
                    "FONO1,  " +
                    "FONO2,  " +
                    "OBS_FONO1,  " +
                    "OBS_FONO2,  " +
                    "EMAIL,  " +
                    "OBSERVACION,  " +
                    "IDUSERCREA,  " +
                    "F_H_MOD, " +
                    "Direccion," +
                    "IDESTADO," +
                    "PASSWD, " +
                    "ID_INST," +
                    "CODUNIOP) " +

            "VALUES ( " + ls_rut + ", " +
                    "'" + ls_dv + "', " +
                    ls_idprevision + ", " +
                    ls_idregion + ", " +
                    ls_idcomuna + ", " +
                    ls_estciv + ", " +
                    "'" + ls_nomb.ToUpper() + "', " +
                    "'" + ls_nomb_soc.ToUpper() + "', " +
                    "'" + ls_pat.ToUpper() + "', " +
                    "'" + ls_mat.ToUpper() + "', " +
                    "'" + ls_fnac + "', " +
                    "'" + ls_sexo + "', " +
                    "'" + ls_tel1 + "', " +
                    "'" + ls_tel2 + "', " +
                    "'" + ls_obs1 + "', " +
                    "'" + ls_obs2 + "', " +
                    "'" + ls_mail + "', " +
                    "'" + ls_obs + "', " +
                    " " + ls_iduser + ", " +
                    "NULL, " +
                    "'" + ls_dir + "', " +
                    " 1, " +
                    " '" + modFunciones.Encriptar("1234") + "'," +
                    "1," +
                    ls_centro+")";
        }
        else
        {

            lsSql = "UPDATE M_USUARIOS " +
                    "SET	" +
                    "Idprevision =  " + ls_idprevision + ", " +
                    "Idregion	=  " + ls_idregion + ", " +
                    "Idcomuna	=  " + ls_idcomuna + ", " +
                    "EST_CIVIL	=  " + ls_estciv + ", " +
                    "Nombre		=  '" + ls_nomb.ToUpper() + "', " +
                    "Nombre_Social	=  '" + ls_nomb_soc.ToUpper() + "', " +
                    "AP_Paterno	=  '" + ls_pat.ToUpper() + "', " +
                    "AP_Materno	=  '" + ls_mat.ToUpper() + "', " +
                    "FECHA_NACIMIENTO	=  '" + ls_fnac + "', " +
                    "SEXO	=  '" + ls_sexo + "', " +
                    "FONO1	=  '" + ls_tel1 + "', " +
                    "FONO2	=  '" + ls_tel2 + "', " +
                    "OBS_FONO1	=  '" + ls_obs1 + "', " +
                    "OBS_FONO2	=  '" + ls_obs2 + "', " +
                    "EMAIL	=  '" + ls_mail + "', " +
                    "OBSERVACION	=  '" + ls_obs + "', " +
                    "Direccion	=  '" + ls_dir + "', " +
                    "IDUSERMOD	=  " + ls_iduser + ", " +
                    "F_H_MOD   =   GETDATE()," +
                    "IDESTADO   = 2," +
                    "CODUNIOP = " + ls_centro +" "+
                    "WHERE RUT = " + ls_rut;
        }
        con = bd.fnGetConnRH();
        lsRet = bd.EjecutarComando(con, lsSql);

        con.Close();
        return lsRet;
    }
    public string UpdateDatosPorTrab()
    {
        string lsRet = "";
        string lsSql = "";
        lsSql = "UPDATE M_USUARIOS " +
            "SET	" +
            "Idprevision =  " + ls_idprevision + ", " +
            "Idregion	=  " + ls_idregion + ", " +
            "Idcomuna	=  " + ls_idcomuna + ", " +
            "EST_CIVIL	=  " + ls_estciv + ", " +
            "FONO1	=  '" + ls_tel1 + "', " +
            "FONO2	=  '" + ls_tel2 + "', " +
            "EMAIL	=  '" + ls_mail + "', " +
            "OBSERVACION	=  'Datos Actualizados por el Usuario', " +
            "Direccion	=  '" + ls_dir.ToUpper() + "', " +
            "IDUSERMOD	=  " + ls_iduser + ", " +
            "F_H_MOD   =   GETDATE() " +
            "WHERE RUT = " + ls_rut;
        con = bd.fnGetConnRH();
        lsRet = bd.EjecutarComando(con, lsSql);

        con.Close();
        return lsRet;
    }
    public string mfDevuelveID()
    {
        string lsRet = "";
        con = bd.fnGetConnRH();
        try
        {
            string lsSql;
            lsSql = "SELECT P.IDUSUARIO " +
                    "FROM " + modConstantes.gsDbRH + "M_USUARIOS P " +
                    "WHERE (P.RUT = " + ls_rut + " ) ";
            lsRet = bd.ExecuteScalar(con, lsSql);
            if (lsRet == "") lsRet = "0";
            con.Close();
        }
        catch (Exception e)
        {
            con.Close();
            lsRet = "0";
        }
        return lsRet;
    }
    public string mfDevuelveRut(string id)
    {
        string lsRet = "";
        con = bd.fnGetConnRH();
        try
        {
            string lsSql;
            lsSql = "SELECT P.RUT " +
                    "FROM " + modConstantes.gsDbRH + "M_USUARIOS P " +
                    "WHERE (P.IDUSUARIO = " + id + " ) ";
            lsRet = bd.ExecuteScalar(con, lsSql);
            if (lsRet == "") lsRet = "0";
            con.Close();
        }
        catch (Exception e)
        {
            con.Close();
            lsRet = "0";
        }
        return lsRet;
    }
    public DataSet ConsultaRegion()
    {
        DataSet aoDF;
        string lsSql;

        lsSql = "SELECT IDREGION, DESCRIPCION FROM TG_REGION ORDER BY DESCRIPCION ";

        con = bd.fnGetConn();
        aoDF = bd.Fill(con, lsSql);
        con.Close();
        return aoDF;
    }

    public DataSet ConsultaComuna(string idregion = "")
    {
        DataSet aoDF;
        string lsSql;

        lsSql = "SELECT IDCOMUNA, DESCRIPCION FROM TG_COMUNA WHERE IDREGION = '" +
        idregion + "' OR '" + idregion + "'=''";

        //lsSql = "uspListaComunas " + idregion;

        con = bd.fnGetConnRH();
        aoDF = bd.Fill(con, lsSql);
        con.Close();
        return aoDF;
    }
    public DataSet ConsultaEstCivil()
    {
        DataSet aoDF;
        string lsSql;

        lsSql = "SELECT IDESTADOCIVIL, DESCRIPCION FROM TG_EST_CIVIL ";

        con = bd.fnGetConnRH();
        aoDF = bd.Fill(con, lsSql);
        con.Close();
        return aoDF;
    }
    public DataSet ConsultaPrevision()
    {
        DataSet aoDF;
        string lsSql;

        lsSql = "SELECT IDPREVISION, DESCRIPCION FROM TG_PREVISION ";

        con = bd.fnGetConnRH();
        aoDF = bd.Fill(con, lsSql);
        con.Close();
        return aoDF;
    }

    public string CalcularDV(int rut)
    {
        int suma = 0;
        int multiplicador = 2;
        while (rut > 0)
        {
            suma += (rut % 10) * multiplicador;
            rut /= 10;
            multiplicador++;
            if (multiplicador == 8)
                multiplicador = 2;
        }

        int resto = 11 - (suma % 11);
        if (resto == 11)
            return "0";
        if (resto == 10)
            return "K";
        return resto.ToString();
    }
    public string ValidarRut(string rut)//recibe rut completo, con puntos, y guion incluso... para validar
    {
        rut = rut.Replace(".", "").Replace("-", "").Trim().ToUpper();
        if (rut.Length < 2)
            return "RUT inválido muy pocos dígitos.";
        string numero = rut.Substring(0, rut.Length - 1);
        string dv = rut.Substring(rut.Length - 1, 1);
        int rutNumero;
        if (!int.TryParse(numero, out rutNumero))
            return "RUT inválido no numérico.";
        string dvCalculado = CalcularDV(rutNumero);
        if (dv != dvCalculado)
            return "RUT inválido no corresponde DV.";
        return numero;
    }

    public DataSet mfBuscarUsuariosRRHH()//para equivalencia relojes
    {
        string lsSql;
        string lsWhere = "";
        DataSet ds;

        if (ls_elim == "3")
        {
            lsWhere += " AND IDESTADO = " + ls_elim + " ";
        }
        else
        {
            lsWhere = " AND IDESTADO <> 3 ";
        }

        if (!string.IsNullOrWhiteSpace(ls_rut))
        {
            lsWhere += " AND RUT = " + ls_rut.Trim().Replace("'", "'' ");
        }

        if (!string.IsNullOrWhiteSpace(ls_nomb))
        {
            lsWhere +=
                " AND (NOMBRE LIKE '%" +
                ls_nomb.Trim().Replace("'", "''") +
                "%' " +
                " OR AP_PATERNO LIKE '%" +
                ls_nomb.Trim().Replace("'", "''") +
                "%' " +
                " OR AP_MATERNO LIKE '%" +
                ls_nomb.Trim().Replace("'", "''") +
                "%' " +
                " OR (NOMBRE + ' ' + ISNULL(AP_PATERNO,'') + ' ' + ISNULL(AP_MATERNO,'')) LIKE '%" +
                ls_nomb.Trim().Replace("'", "''") +
                "%') ";
        }
        lsSql =
            "SELECT " +
            "IDUSUARIO, " +
            "RUT, " +
            "DV, " +
            "CONVERT(VARCHAR,RUT) + '-' + DV as RUT_C, " +
            "NOMBRE + ' ' + " +
            "ISNULL(AP_PATERNO,'') + ' ' + " +
            "ISNULL(AP_MATERNO,'') as NOMBRE, " +
            "CASE WHEN IDESTADO = 1 THEN 'VIGENTE' " +
            "WHEN IDESTADO = 2 THEN 'MODIFICADO' " +
            "ELSE 'ELIMINADO' END ESTADO," +
            "DIRECCION, " +
            "FONO1, " +
            "FONO2, " +
            "EMAIL " +
            "FROM " + modConstantes.gsDbRH + "M_USUARIOS " +
            "WHERE 1=1 " +
            lsWhere +
            "ORDER BY AP_PATERNO, AP_MATERNO, NOMBRE";
        con = bd.fnGetConn();
        ds = bd.Fill(con, lsSql);
        con.Close();
        return ds;
    }
    public DataSet ConsultarIDUser()
    {
        DataSet aoCod;
        string lsSql;
        //' Recupera registros.
        lsSql =
            "SELECT " +
            "P.IDUSUARIO, " +
            "P.RUT, " +
            "P.DV, " +
            "ISNULL(P.NOMBRE_SOCIAL,'') NOMBRE_SOCIAL, " +
            "P.NOMBRE + ' ' + " +
            "ISNULL(P.AP_PATERNO,'') + ' ' + " +
            "ISNULL(P.AP_MATERNO,'') as NOMBRE, " +
            "P.DIRECCION, " +
            "P.FECHA_NACIMIENTO, " +
            "P.SEXO, " +
            "P.EST_CIVIL, " +
            "P.IDREGION, " +
            "P.IDCOMUNA, " +
            "P.IDPREVISION, " +
            "P.FONO1, " +
            "P.FONO2, " +
            "P.OBS_FONO1, " +
            "P.OBS_FONO2, " +
            "P.EMAIL, " +
            "P.IDESTADO, " +
            "P.F_H_CREA, " +
            "P.OBSERVACION " +
            "FROM " + modConstantes.gsDbRH + "M_USUARIOS P " +
            "WHERE	(P.IDUSUARIO = " + ls_iduser + " ) ";

        con = bd.fnGetConnRH();
        aoCod = bd.Fill(con, lsSql);
        con.Close();
        return aoCod;
    }
    public DataSet mfBuscarCentrosAdmin()
    {
        string lsSql;
        DataSet ds;

        lsSql = "SELECT UU.CODUNIOP, UOP.DESCRIPCION, UU.ID_INST, UU.VALIDA " +
                "FROM " + modConstantes.gsDbRH + "M_USER_UNIDAD UU " +
                "INNER JOIN " + modConstantes.gsDbRH + "M_UNIDAD_OPERATIVA UOP ON UOP.CODUNIOP = UU.CODUNIOP " +
                "INNER JOIN " + modConstantes.gsDbRH + "M_USUARIOS P ON P.IDUSUARIO = UU.IDUSUARIO " +
                "WHERE UU.IDUSUARIO = " + ls_iduser + " " +
                "AND UU.IDESTADO = 1 " +
                "ORDER BY DESCRIPCION";

        con = bd.fnGetConn();
        ds = bd.Fill(con, lsSql);
        con.Close();

        return ds;
    }
    public string mfReIniciarClave()
    {
        string lsRet = "";
        string lsSql = "";
        con = bd.fnGetConn();
        lsSql = "update " + modConstantes.gsDbRH + "m_usuarios set PASSWD = 'MQAyADMANAA=', new_passwd = 0 " +
                "where idusuario = " + ls_iduser;
        lsRet = bd.EjecutarComando(con, lsSql);
        con.Close();
        return lsRet;
    }
    public string mfUpdateEstado()
    {
        string lsRet = "";
        string lsSql = "";
        con = bd.fnGetConn();
        lsSql = "update " + modConstantes.gsDbAB + "m_usuarios set idestado = " + ls_idestado + " " +
                "where idusuario = " + ls_iduser;
        lsRet = bd.EjecutarComando(con, lsSql);
        con.Close();
        return lsRet;
    }
}