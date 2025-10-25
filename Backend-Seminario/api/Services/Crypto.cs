using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace RedDiff.Api.Services
{
    public interface ICryptoService
    {
        string Encrypt(string plaintext);
        string Decrypt(string ciphertextB64);
    }

    public class AesCryptoService : ICryptoService
    {
        private readonly byte[] _key;
        private readonly byte[] _iv;

        public AesCryptoService(IConfiguration cfg)
        {
            // Preferir variables de entorno: CRYPTO__KEY (32B b64) y CRYPTO__IV (16B b64)
            var k  = Environment.GetEnvironmentVariable("CRYPTO__KEY") ?? cfg["Crypto:Key"] ?? "";
            var iv = Environment.GetEnvironmentVariable("CRYPTO__IV")  ?? cfg["Crypto:IV"]  ?? "";

            if (string.IsNullOrWhiteSpace(k) || string.IsNullOrWhiteSpace(iv))
            {
                // Solo dev: claves efímeras. En prod SIEMPRE fija KEY/IV por env.
                using var aesTmp = Aes.Create();
                _key = aesTmp.Key;
                _iv  = aesTmp.IV;
            }
            else
            {
                _key = Convert.FromBase64String(k);
                _iv  = Convert.FromBase64String(iv);
            }
        }

        public string Encrypt(string plaintext)
        {
            if (plaintext is null) plaintext = "";

            using var aes = Aes.Create();
            aes.Key     = _key;
            aes.IV      = _iv;
            aes.Padding = PaddingMode.PKCS7;

            using var encryptor = aes.CreateEncryptor();
            var plain  = Encoding.UTF8.GetBytes(plaintext);
            var cipher = encryptor.TransformFinalBlock(plain, 0, plain.Length);
            return Convert.ToBase64String(cipher);
        }

        public string Decrypt(string ciphertextB64)
        {
            if (string.IsNullOrWhiteSpace(ciphertextB64)) return "";

            try
            {
                using var aes = Aes.Create();
                aes.Key     = _key;
                aes.IV      = _iv;
                aes.Padding = PaddingMode.PKCS7;

                using var decryptor = aes.CreateDecryptor();
                var cipher = Convert.FromBase64String(ciphertextB64);
                var plain  = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
                return Encoding.UTF8.GetString(plain);
            }
            catch (FormatException)
            {
                throw new CryptographicException("Credencial cifrada inválida (no es Base64). Vuelve a guardarla.");
            }
            catch (CryptographicException)
            {
                throw new CryptographicException("No se pudo descifrar: clave/IV cambiaron. Vuelve a guardar la credencial.");
            }
        }
    }
}
