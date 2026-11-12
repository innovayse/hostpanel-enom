using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>One Enom answer, read: its body and what it says about success.</summary>
/// <param name="Body">A reader on the root element of the answer.</param>
/// <param name="ErrorCount">The number of errors Enom reports; zero when the command worked.</param>
/// <param name="ResponseNumbers">Enom's six digit response numbers of the errors, empty when there were none.</param>
/// <param name="RrpCode">
/// The registry return code at the root of the answer, or <see langword="null"/> when there is none.
/// </param>
/// <param name="Failure">
/// The recognised final refusal when Enom refused, or <see langword="null"/> when the command worked.
/// </param>
internal sealed record EnomEnvelope(
    EnomReader Body,
    int ErrorCount,
    IReadOnlyList<int> ResponseNumbers,
    int? RrpCode,
    EnomFailureKind? Failure);
