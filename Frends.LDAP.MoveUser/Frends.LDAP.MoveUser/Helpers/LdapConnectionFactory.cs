using Frends.LDAP.MoveUser.Definitions;
using Novell.Directory.Ldap;

namespace Frends.LDAP.MoveUser.Helpers;

internal static class LdapConnectionFactory
{
    internal static LdapConnection Create(Connection connection, Options options)
    {
        var ldapOptions = new LdapConnectionOptions();
        if (connection?.IgnoreCertificates == true)
            ldapOptions.ConfigureRemoteCertificateValidationCallback((sender, certificate, chain, errors) => true);

        return new LdapConnection(ldapOptions)
        {
            SecureSocketLayer = connection.SecureSocketLayer,
            ConnectionTimeout = options.TimeoutSeconds * 1000,
            Constraints = new LdapConstraints
            {
                TimeLimit = options.TimeoutSeconds * 1000,
                ReferralFollowing = false,
            },
        };
    }
}
