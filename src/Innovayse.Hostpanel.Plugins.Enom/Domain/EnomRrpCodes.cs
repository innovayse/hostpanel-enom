namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>The registry return codes Enom passes through, from its published list. The numbers are Enom's.</summary>
internal static class EnomRrpCodes
{
    /// <summary>The command completed successfully.</summary>
    public const int Success = 200;

    /// <summary>The domain name is available.</summary>
    public const int NameAvailable = 210;

    /// <summary>The domain name is not available.</summary>
    public const int NameNotAvailable = 211;

    /// <summary>The command failed because of a temporary server fault and the session closed.</summary>
    public const int ServerErrorClosing = 420;

    /// <summary>The command failed because of a temporary server fault and may be tried again.</summary>
    public const int ServerErrorRetry = 421;

    /// <summary>The session timed out.</summary>
    public const int SessionTimeout = 520;

    /// <summary>Too many sessions are open.</summary>
    public const int TooManySessions = 521;

    /// <summary>Authentication failed.</summary>
    public const int AuthenticationFailed = 530;

    /// <summary>Authorization failed: the registrar may not touch data of another registrar.</summary>
    public const int AuthorizationFailed = 531;

    /// <summary>The domain is already flagged for transfer.</summary>
    public const int AlreadyFlaggedForTransfer = 536;

    /// <summary>The attribute value is not unique: the domain already exists.</summary>
    public const int NotUnique = 540;

    /// <summary>The entity is on hold.</summary>
    public const int EntityOnHold = 544;

    /// <summary>The registrar's credit limit was exceeded.</summary>
    public const int CreditLimitExceeded = 546;

    /// <summary>The domain is not up for renewal.</summary>
    public const int NotUpForRenewal = 548;

    /// <summary>The command failed because of a system fault.</summary>
    public const int CommandFailed = 549;

    /// <summary>The status of the parent domain does not allow the operation.</summary>
    public const int ParentStatusForbids = 551;

    /// <summary>The status of the domain does not allow the operation.</summary>
    public const int DomainStatusForbids = 552;

    /// <summary>The domain has a transfer pending.</summary>
    public const int DomainPendingTransfer = 553;

    /// <summary>The domain is already registered by the same registrar.</summary>
    public const int AlreadyRegistered = 554;

    /// <summary>The domain was already renewed with the same parameters.</summary>
    public const int AlreadyRenewed = 555;

    /// <summary>Enom's registry proxy could not handle the request.</summary>
    public const int ProxyUnavailable = 880;
}
