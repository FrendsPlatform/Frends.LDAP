#nullable enable
using System;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Frends.LDAP.RemoveUserFromGroups.Definitions;
using Frends.LDAP.RemoveUserFromGroups.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Novell.Directory.Ldap;

namespace Frends.LDAP.RemoveUserFromGroups.Tests;

/// <summary>
/// Verifies Connection.IgnoreCertificates against a local TLS listener that presents
/// a self-signed certificate. No LDAP server or Docker is needed: the SSL handshake
/// happens inside LdapConnection.Connect, before any LDAP traffic.
/// </summary>
[TestClass]
public class LdapConnectionFactoryTests
{
    [TestMethod]
    public void Create_IgnoreCertificatesTrue_AcceptsSelfSignedCertificate()
    {
        using var server = new SelfSignedTlsServer();
        using var conn = CreateSslConnection(ignoreCertificates: true);

        conn.Connect(IPAddress.Loopback.ToString(), server.Port);

        Assert.IsTrue(conn.Connected);
    }

    [TestMethod]
    public void Create_IgnoreCertificatesFalse_RejectsSelfSignedCertificate()
    {
        using var server = new SelfSignedTlsServer();
        using var conn = CreateSslConnection(ignoreCertificates: false);

        Exception? caught = null;
        try
        {
            conn.Connect(IPAddress.Loopback.ToString(), server.Port);
        }
        catch (Exception ex)
        {
            caught = ex;
        }

        Assert.IsNotNull(caught, "Connect should fail when the self-signed certificate is not ignored.");
        Assert.IsFalse(conn.Connected);
    }

    private static LdapConnection CreateSslConnection(bool ignoreCertificates)
    {
        var connection = new Connection { SecureSocketLayer = true, IgnoreCertificates = ignoreCertificates };
        var conn = LdapConnectionFactory.Create(connection);
        conn.SecureSocketLayer = true;
        return conn;
    }

    private sealed class SelfSignedTlsServer : IDisposable
    {
        private readonly X509Certificate2 certificate = CreateCertificate();
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);

        public SelfSignedTlsServer()
        {
            listener.Start();
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            _ = Task.Run(ServeOneClientAsync);
        }

        public int Port { get; }

        public void Dispose()
        {
            listener.Stop();
            certificate.Dispose();
        }

        private static X509Certificate2 CreateCertificate()
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, false));
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));

            // Name matches the address used, so the only validation failure is the untrusted (self-signed) root.
            var san = new SubjectAlternativeNameBuilder();
            san.AddIpAddress(IPAddress.Loopback);
            san.AddDnsName("localhost");
            request.CertificateExtensions.Add(san.Build());

            using var ephemeral = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddHours(1));

            // Round-trip through PFX so the private key is usable by SslStream on every platform.
#if NET9_0_OR_GREATER
            return X509CertificateLoader.LoadPkcs12(ephemeral.Export(X509ContentType.Pfx), null);
#else
            return new X509Certificate2(ephemeral.Export(X509ContentType.Pfx));
#endif
        }

        private async Task ServeOneClientAsync()
        {
            try
            {
                using var client = await listener.AcceptTcpClientAsync();
                using var ssl = new SslStream(client.GetStream());
                await ssl.AuthenticateAsServerAsync(certificate);

                var buffer = new byte[1024];
                while (await ssl.ReadAsync(buffer) > 0)
                {
                }
            }
            catch (Exception)
            {
                // Expected when the client rejects the certificate or the listener is stopped.
            }
        }
    }
}
