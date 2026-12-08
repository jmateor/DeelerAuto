using System.Globalization;
using System.Text;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Convierte un monto decimal a su representación en letras en español.
    /// Usado para llenar el campo {{Precio_EnLetras}} en los contratos de vehículos.
    /// Ejemplo: 1250000.50 → "UN MILLÓN DOSCIENTOS CINCUENTA MIL PESOS CON 50/100"
    /// </summary>
    public static class NumeroALetrasHelper
    {
        private static readonly string[] Unidades = {
            "CERO", "UN", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE",
            "DIEZ", "ONCE", "DOCE", "TRECE", "CATORCE", "QUINCE", "DIECISÉIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE",
            "VEINTE", "VEINTIÚN", "VEINTIDÓS", "VEINTITRÉS", "VEINTICUATRO", "VEINTICINCO", "VEINTISÉIS", "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE"
        };

        private static readonly string[] Decenas = {
            "", "", "", "TREINTA", "CUARENTA", "CINCUENTA", "SESENTA", "SETENTA", "OCHENTA", "NOVENTA"
        };

        private static readonly string[] Centenas = {
            "", "CIENTO", "DOSCIENTOS", "TRESCIENTOS", "CUATROCIENTOS", "QUINIENTOS", "SEISCIENTOS", "SETECIENTOS", "OCHOCIENTOS", "NOVECIENTOS"
        };

        /// <summary>
        /// Convierte un número decimal a letras en español.
        /// </summary>
        /// <param name="monto">Monto a convertir (ej: 1250000.50)</param>
        /// <param name="moneda">Palabra para la moneda: "PESOS", "DÓLARES", "EUROS". Default PESOS.</param>
        /// <param name="centavoPalabra">Palabra para los centavos. Default "CENTAVOS".</param>
        public static string Convertir(decimal monto, string moneda = "PESOS", string centavoPalabra = "CENTAVOS")
        {
            monto = Math.Round(monto, 2, MidpointRounding.AwayFromZero);

            if (monto < 0)
                return "MENOS " + Convertir(-monto, moneda, centavoPalabra);

            if (monto == 0)
                return "CERO " + moneda;

            var entero = (long)Math.Truncate(monto);
            var centavos = (long)((monto - entero) * 100);

            var sb = new StringBuilder();

            if (entero == 1)
                sb.Append("UN ");
            else
                sb.Append(ConvertirEntero(entero) + " ");

            sb.Append(moneda);

            if (centavos > 0)
            {
                sb.Append(" CON ");
                if (centavos < 30)
                    sb.Append(Unidades[centavos]);
                else
                    sb.Append(ConvertirEntero(centavos));
                sb.Append("/100 " + centavoPalabra);
            }
            else
            {
                sb.Append(" CON 00/100 " + centavoPalabra);
            }

            return sb.ToString().Trim();
        }

        /// <summary>
        /// Formato para mostrar directamente en un campo de contrato.
        /// </summary>
        public static string ConvertirParaContrato(decimal monto, string moneda = "PESOS DOMINICANOS")
        {
            return Convertir(monto, moneda);
        }

        private static string ConvertirEntero(long numero)
        {
            if (numero == 0) return "CERO";
            if (numero < 30) return Unidades[numero];

            var sb = new StringBuilder();

            // Millones
            if (numero >= 1_000_000)
            {
                long millones = numero / 1_000_000;
                if (millones == 1)
                    sb.Append("UN MILLÓN ");
                else
                    sb.Append(ConvertirEntero(millones) + " MILLONES ");
                numero %= 1_000_000;
            }

            // Miles
            if (numero >= 1000)
            {
                long miles = numero / 1000;
                if (miles == 1)
                    sb.Append("MIL ");
                else
                    sb.Append(ConvertirHasta999(miles) + " MIL ");
                numero %= 1000;
            }

            // Centenas
            if (numero > 0)
            {
                sb.Append(ConvertirHasta999(numero));
            }

            return sb.ToString().Trim();
        }

        private static string ConvertirHasta999(long numero)
        {
            if (numero == 100) return "CIEN";
            if (numero < 100) return ConvertirHasta99(numero);

            int centenas = (int)(numero / 100);
            int resto = (int)(numero % 100);
            var sb = new StringBuilder(Centenas[centenas]);
            if (resto > 0)
            {
                sb.Append(" ");
                sb.Append(ConvertirHasta99(resto));
            }
            return sb.ToString();
        }

        private static string ConvertirHasta99(long numero)
        {
            if (numero < 30) return Unidades[numero];

            int decenas = (int)(numero / 10);
            int resto = (int)(numero % 10);
            if (resto == 0)
                return Decenas[decenas];
            return Decenas[decenas] + " Y " + Unidades[resto];
        }
    }
}
