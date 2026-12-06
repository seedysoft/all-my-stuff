namespace Seedysoft.Libs.Cryptography;

public static class CertificateGenerator
{
    public static System.Security.Cryptography.X509Certificates.X509Certificate2 GenerateSelfSignedCertificate(string subjectName)
    {
        using var rsa = System.Security.Cryptography.RSA.Create(2048);

        System.Security.Cryptography.X509Certificates.CertificateRequest certificateRequest = new(
            $"CN={subjectName}",
            rsa,
            System.Security.Cryptography.HashAlgorithmName.SHA256,
            System.Security.Cryptography.RSASignaturePadding.Pkcs1);

        return certificateRequest.CreateSelfSigned(
            DateTimeOffset.Now,
            DateTimeOffset.Now.AddYears(1));
    }
}
