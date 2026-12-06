namespace Seedysoft.Libs.Cryptography.Tests;

public sealed class CertificateGeneratorTests
{
    [Test]
    public async Task GenerateSelfSignedCertificateTest()
    {
        using System.Security.Cryptography.X509Certificates.X509Certificate2 certificate =
            CertificateGenerator.GenerateSelfSignedCertificate("CertificateGeneratorTest");

        _ = await Assert.That(certificate.Subject).IsEqualTo("CN=CertificateGeneratorTest");
        _ = await Assert.That(certificate.HasPrivateKey).IsTrue();
    }
}
