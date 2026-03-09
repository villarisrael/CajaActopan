namespace CajaActopan.Helpers;

public static class ClsConv
{
    public static string EnLetras(decimal monto)
    {
        var entero = (long)Math.Truncate(monto);
        var decimales = (int)Math.Round((monto - entero) * 100, 2);
        var dec = decimales > 0 ? $" PESOS {decimales}/100 MN" : " PESOS 00/100 MN";
        return ToText((double)entero) + dec;
    }

    private static string ToText(double value)
    {
        value = Math.Truncate(value);
        if (value == 0) return "CERO";
        if (value == 1) return "UNO";
        if (value == 2) return "DOS";
        if (value == 3) return "TRES";
        if (value == 4) return "CUATRO";
        if (value == 5) return "CINCO";
        if (value == 6) return "SEIS";
        if (value == 7) return "SIETE";
        if (value == 8) return "OCHO";
        if (value == 9) return "NUEVE";
        if (value == 10) return "DIEZ";
        if (value == 11) return "ONCE";
        if (value == 12) return "DOCE";
        if (value == 13) return "TRECE";
        if (value == 14) return "CATORCE";
        if (value == 15) return "QUINCE";
        if (value < 20) return "DIECI" + ToText(value - 10);
        if (value == 20) return "VEINTE";
        if (value < 30) return "VEINTI" + ToText(value - 20);
        if (value == 30) return "TREINTA";
        if (value == 40) return "CUARENTA";
        if (value == 50) return "CINCUENTA";
        if (value == 60) return "SESENTA";
        if (value == 70) return "SETENTA";
        if (value == 80) return "OCHENTA";
        if (value == 90) return "NOVENTA";
        if (value < 100) return ToText(Math.Truncate(value / 10) * 10) + " Y " + ToText(value % 10);
        if (value == 100) return "CIEN";
        if (value < 200) return "CIENTO " + ToText(value - 100);
        if (value is 200 or 300 or 400 or 600 or 800) return ToText(Math.Truncate(value / 100)) + "CIENTOS";
        if (value == 500) return "QUINIENTOS";
        if (value == 700) return "SETECIENTOS";
        if (value == 900) return "NOVECIENTOS";
        if (value < 1000) return ToText(Math.Truncate(value / 100) * 100) + " " + ToText(value % 100);
        if (value == 1000) return "MIL";
        if (value < 2000) return "MIL " + ToText(value % 1000);
        if (value < 1000000)
        {
            var t = ToText(Math.Truncate(value / 1000)) + " MIL";
            if (value % 1000 > 0) t += " " + ToText(value % 1000);
            return t;
        }
        if (value == 1000000) return "UN MILLÓN";
        if (value < 2000000) return "UN MILLÓN " + ToText(value % 1000000);
        {
            var t = ToText(Math.Truncate(value / 1000000)) + " MILLONES";
            if (value - Math.Truncate(value / 1000000) * 1000000 > 0)
                t += " " + ToText(value - Math.Truncate(value / 1000000) * 1000000);
            return t;
        }
    }
}
