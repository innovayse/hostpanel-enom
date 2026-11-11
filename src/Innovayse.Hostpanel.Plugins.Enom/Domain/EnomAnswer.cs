using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// What an Enom command that answers nothing but success answers: it either worked or Enom refused it for one of the
/// recognised final reasons. Every other outcome, a refusal the plugin does not recognise or a failure to get an
/// answer,
/// is an <see cref="EnomApiException"/> and never an answer.
/// </summary>
internal sealed class EnomAnswer
{
    /// <summary>The refusal, or <see langword="null"/> when the command worked.</summary>
    private readonly EnomFailureKind? _failure;

    /// <summary>Initializes the answer.</summary>
    /// <param name="failure">The refusal, or <see langword="null"/> for success.</param>
    private EnomAnswer(EnomFailureKind? failure)
    {
        _failure = failure;
    }

    /// <summary>Builds the answer of a command that worked.</summary>
    /// <returns>A successful answer.</returns>
    public static EnomAnswer Ok()
    {
        return new EnomAnswer(null);
    }

    /// <summary>Builds the answer of a command Enom refused.</summary>
    /// <param name="failure">The recognised reason.</param>
    /// <returns>A failed answer.</returns>
    public static EnomAnswer Failed(EnomFailureKind failure)
    {
        return new EnomAnswer(failure);
    }

    /// <summary>Tells whether the command worked, and if it did not, why.</summary>
    /// <param name="failure">The refusal, set when this returns <see langword="false"/>.</param>
    /// <returns><see langword="true"/> when the command worked.</returns>
    public bool Succeeded(out EnomFailureKind failure)
    {
        failure = _failure.GetValueOrDefault();
        return _failure is null;
    }
}
