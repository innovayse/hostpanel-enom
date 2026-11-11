using System.Diagnostics.CodeAnalysis;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// What an Enom command that answers a value answers: the value, or one of the recognised final refusals. Every other
/// outcome is an <see cref="EnomApiException"/> and never an answer.
/// </summary>
/// <typeparam name="T">The value the command answers.</typeparam>
internal sealed class EnomAnswer<T>
    where T : class
{
    /// <summary>The value, or <see langword="null"/> when Enom refused.</summary>
    private readonly T? _value;

    /// <summary>The refusal, or <see langword="null"/> when the command worked.</summary>
    private readonly EnomFailureKind? _failure;

    /// <summary>Initializes the answer.</summary>
    /// <param name="value">The value, or <see langword="null"/> for a refusal.</param>
    /// <param name="failure">The refusal, or <see langword="null"/> for success.</param>
    private EnomAnswer(T? value, EnomFailureKind? failure)
    {
        _value = value;
        _failure = failure;
    }

    /// <summary>Builds the answer of a command that worked.</summary>
    /// <param name="value">The value the command answered.</param>
    /// <returns>A successful answer.</returns>
    public static EnomAnswer<T> Ok(T value)
    {
        return new EnomAnswer<T>(value, null);
    }

    /// <summary>Builds the answer of a command Enom refused.</summary>
    /// <param name="failure">The recognised reason.</param>
    /// <returns>A failed answer.</returns>
    public static EnomAnswer<T> Failed(EnomFailureKind failure)
    {
        return new EnomAnswer<T>(null, failure);
    }

    /// <summary>
    /// Carries the answer over to another value: a refusal stays the same refusal, a value is converted.
    /// </summary>
    /// <typeparam name="TResult">The converted value.</typeparam>
    /// <param name="map">The conversion of the value of a successful answer.</param>
    /// <returns>The converted answer.</returns>
    public EnomAnswer<TResult> Map<TResult>(Func<T, TResult> map)
        where TResult : class
    {
        return _value is { } value
            ? EnomAnswer<TResult>.Ok(map(value))
            : EnomAnswer<TResult>.Failed(_failure.GetValueOrDefault());
    }

    /// <summary>Tells whether the command worked, and returns the value or the reason.</summary>
    /// <param name="value">The value, set when this returns <see langword="true"/>.</param>
    /// <param name="failure">The refusal, set when this returns <see langword="false"/>.</param>
    /// <returns><see langword="true"/> when the command worked.</returns>
    public bool Succeeded([NotNullWhen(true)] out T? value, out EnomFailureKind failure)
    {
        value = _value;
        failure = _failure.GetValueOrDefault();
        return _value is not null;
    }
}
