using Frends.LDAP.MoveUser.Definitions;
using Novell.Directory.Ldap;

namespace Frends.LDAP.MoveUser.Helpers;

internal static class LdapConnectionFactory
{
    internal static LdapConnection Create(Connection connection, Options options)
    {
        var options = new LdapConnectionOptions();
        if (connection?.IgnoreCertificates == true)
            options.ConfigureRemoteCertificateValidationCallback((sender, certificate, chain, errors) => true);

        return new LdapConnection(options)
        {
            SecureSocketLayer = connection.SecureSocketLayer,
            ConnectionTimeout = options.TimeoutSeconds * 1000,
            Constraints = new LdapConstraints
            {
                TimeLimit = options.TimeoutSeconds * 1000,
                ReferralFollowing = false,
            }
        };
    }
}