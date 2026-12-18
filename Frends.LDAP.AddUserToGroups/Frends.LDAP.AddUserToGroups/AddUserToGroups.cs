using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using Frends.LDAP.AddUserToGroups.Definitions;
using Frends.LDAP.AddUserToGroups.Helpers;
using Novell.Directory.Ldap;

namespace Frends.LDAP.AddUserToGroups;

/// <summary>
/// LDAP task.
/// </summary>
public static class LDAP
{
    /// <summary>
    /// Add user to Active Directory groups.
    /// [Documentation](https://tasks.frends.com/tasks/frends-tasks/Frends.LDAP.AddUserToGroups)
    /// </summary>
    /// <param name="input">Input parameters.</param>
    /// <param name="connection">Connection parameters.</param>
    /// <param name="options">Additional parameters.</param>
    /// <param name="cancellationToken">Cancellation token given by Frends.</param>
    /// <returns>Object { bool Success, object Error { string Message, Exception AdditionalInfo }, string Details, string UserDistinguishedName, string[] GroupDistinguishedName }</returns>
    public static Result AddUserToGroups([PropertyTab] Input input, [PropertyTab] Connection connection, [PropertyTab] Options options, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(connection.Host) || string.IsNullOrWhiteSpace(connection.User) || string.IsNullOrWhiteSpace(connection.Password))
                throw new Exception("AddUserToGroups error: Connection parameters missing.");

            if (input?.GroupDistinguishedNames == null || input.GroupDistinguishedNames.Length == 0)
                throw new Exception("AddUserToGroups error: GroupDistinguishedNames is required.");

            using LdapConnection conn = LdapConnectionFactory.Create(connection);
            try
            {
                var defaultPort = connection.SecureSocketLayer ? 636 : 389;
                conn.SecureSocketLayer = connection.SecureSocketLayer;
                conn.Connect(connection.Host, connection.Port == 0 ? defaultPort : connection.Port);
                if (connection.TLS)
                    conn.StartTls();
                conn.Bind(connection.User, connection.Password);

                var addedGroups = new List<string>();
                var skippedGroups = new Dictionary<string, string>();

                foreach (var groupDn in input.GroupDistinguishedNames)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    LdapModification[] mods = new LdapModification[1];
                    var member = new LdapAttribute("member", input.UserDistinguishedName);
                    mods[0] = new LdapModification(LdapModification.Add, member);

                    bool userExists;
                    try
                    {
                        userExists = UserExistsInGroup(conn, input.UserDistinguishedName, groupDn, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        throw CreateLdapException(
                            $"AddUserToGroups LDAP error while checking group membership: {ex.Message}",
                            ex,
                            addedGroups,
                            skippedGroups,
                            groupDn);
                    }

                    if (userExists)
                    {
                        if (input.UserExistsAction == UserExistsAction.Skip)
                        {
                            skippedGroups.Add(groupDn, "User already exists in the group");
                            continue;
                        }

                        throw CreateLdapException(
                            "AddUserToGroups LDAP error: User already exists in the group",
                            null,
                            addedGroups,
                            skippedGroups,
                            groupDn);
                    }

                    try
                    {
                        conn.Modify(groupDn, mods);
                        addedGroups.Add(groupDn);
                    }
                    catch (LdapException ex)
                    {
                        if (ex.ResultCode == LdapException.AttributeOrValueExists && input.UserExistsAction == UserExistsAction.Skip)
                        {
                            skippedGroups.Add(groupDn, "User already exists in the group");
                            continue;
                        }

                        throw CreateLdapException(
                            $"AddUserToGroups LDAP error: {ex.Message}",
                            ex,
                            addedGroups,
                            skippedGroups,
                            groupDn);
                    }
                }

                string details = null;

                if (skippedGroups.Count > 0 && addedGroups.Count == 0)
                {
                    var skipDetails = string.Join("; ", skippedGroups.Select(kvp => $"{kvp.Key}: {kvp.Value}"));
                    details = $"User already exists in all {skippedGroups.Count} group(s), skipped as requested. Details: {skipDetails}";
                }
                else if (skippedGroups.Count > 0)
                {
                    var skipDetails = string.Join("; ", skippedGroups.Select(kvp => $"{kvp.Key}: {kvp.Value}"));
                    details = $"Added to {addedGroups.Count} group(s): {string.Join(", ", addedGroups)}. Skipped {skippedGroups.Count} group(s): {skipDetails}";
                }

                return new Result
                {
                    Success = true,
                    Error = null,
                    Details = details,
                    UserDistinguishedName = input.UserDistinguishedName,
                    GroupDistinguishedName = input.GroupDistinguishedNames,
                };
            }
            finally
            {
                if (connection.TLS) conn.StopTls();
                conn.Disconnect();
            }
        }
        catch (Exception ex)
        {
            return ex.Handle(options);
        }
    }

    private static bool UserExistsInGroup(LdapConnection connection, string userDn, string groupDn, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ILdapSearchResults searchResults = connection.Search(
            groupDn,
            LdapConnection.ScopeSub,
            "(objectClass=*)",
            null,
            false);

        if (searchResults.HasMore())
        {
            try
            {
                var entry = searchResults.Next();
                var memberAttr = entry.GetAttribute("member");
                return memberAttr.StringValueArray.Contains(userDn, StringComparer.OrdinalIgnoreCase);
            }
            catch (KeyNotFoundException)
            {
                return false;
            }
        }

        return false;
    }

    private static Exception CreateLdapException(
    string message,
    Exception innerException,
    List<string> addedGroups,
    Dictionary<string, string> skippedGroups,
    string groupDn)
    {
        var contextParts = new List<string>();

        if (addedGroups.Count > 0)
            contextParts.Add($"Added to {addedGroups.Count} group(s): {string.Join(", ", addedGroups)}");

        if (skippedGroups.Count > 0)
        {
            contextParts.Add(
                $"Skipped {skippedGroups.Count} group(s): " +
                string.Join("; ", skippedGroups.Select(kvp => $"{kvp.Key}: {kvp.Value}")));
        }

        contextParts.Add($"Failed on group: {groupDn}");

        var context = string.Join(". ", contextParts);

        return new Exception(
            $"{message}. Details: {context}",
            innerException);
    }
}