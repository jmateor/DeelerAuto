using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace Facturapro.Services.Security
{
    /// <summary>
    /// Cifrado/descifrado de secretos del certificado digital DGII (PFX).
    /// Usa ASP.NET Core DataProtection API con una "purpose" dedicada para
    /// evitar que otros DataProtectors del sistema puedan descifrar.
    ///
    /// Formato almacenado: prefijo "DP1:" + base64(payload). La presencia del
    /// prefijo indica que el valor está cifrado; cualquier valor sin prefijo
    /// se considera texto plano (compat con migraciones).
    /// </summary>
    public interface ICertificadoProtector
    {
        /// <summary>Cifra un valor. Retorna con prefijo "DP1:".</summary>
        string Protect(string plainText);

        /// <summary>Descifra un valor (con o sin prefijo "DP1:").</summary>
        string Unprotect(string cipherText);

        /// <summary>True si el valor ya está cifrado (empieza con "DP1:").</summary>
        bool IsProtected(string? value);
    }

    public class CertificadoProtector : ICertificadoProtector
    {
        private const string Prefix = "DP1:";
        private const string Purpose = "Facturapro.CertificadoDGII.v1";

        private readonly IDataProtector _protector;

        public CertificadoProtector(IDataProtectionProvider provider)
        {
            _protector = provider.CreateProtector(Purpose);
        }

        public string Protect(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return string.Empty;
            if (IsProtected(plainText)) return plainText; // idempotente

            var bytes = Encoding.UTF8.GetBytes(plainText);
            var protectedBytes = _protector.Protect(bytes);
            return Prefix + Convert.ToBase64String(protectedBytes);
        }

        public string Unprotect(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return string.Empty;
            if (!IsProtected(cipherText)) return cipherText; // texto plano, retorna igual

            var base64 = cipherText.Substring(Prefix.Length);
            var protectedBytes = Convert.FromBase64String(base64);
            var plainBytes = _protector.Unprotect(protectedBytes);
            return Encoding.UTF8.GetString(plainBytes);
        }

        public bool IsProtected(string? value)
        {
            return !string.IsNullOrEmpty(value) && value.StartsWith(Prefix, StringComparison.Ordinal);
        }
    }
}
