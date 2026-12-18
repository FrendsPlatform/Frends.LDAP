using Frends.LDAP.SearchObjects.Definitions;
using Novell.Directory.Ldap;

namespace Frends.LDAP.SearchObjects.Helpers;

internal static class LdapConnectionFactory
{
    internal static LdapConnection Create(Connection connection)
    {
        var options = new LdapConnectionOptions();
        if (connection?.IgnoreCertificates == true)
            options.ConfigureRemoteCertificateValidationCallback((sender, certificate, chain, errors) => true);

        return new LdapConnection(options);
    }
}
