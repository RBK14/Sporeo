using System.Security.Cryptography.X509Certificates;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tokens;

internal static class TokenCertificateLoader
{
    /// <summary>
    /// Loads a certificate from its base64 PFX. The key stays in memory only, so containers need no writable key store.
    /// </summary>
    public static X509Certificate2 Load(TokenCertificate certificate) =>
        X509CertificateLoader.LoadPkcs12(
            Convert.FromBase64String(certificate.Base64!),
            certificate.Password,
            X509KeyStorageFlags.EphemeralKeySet);
}
