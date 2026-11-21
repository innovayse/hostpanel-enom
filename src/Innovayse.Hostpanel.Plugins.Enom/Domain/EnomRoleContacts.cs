namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// The contacts of a domain besides the registrant, in the shape Enom takes. A role the host sent no contact for
/// carries the registrant, as the host's contract says, so that Enom is never left to pick a contact of its own.
/// </summary>
/// <param name="Tech">The technical contact.</param>
/// <param name="Admin">The administrative contact.</param>
/// <param name="AuxBilling">The auxiliary billing contact.</param>
internal sealed record EnomRoleContacts(
    EnomContactDetails Tech,
    EnomContactDetails Admin,
    EnomContactDetails AuxBilling);
