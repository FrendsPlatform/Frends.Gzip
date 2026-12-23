using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace Frends.Gzip.Compress.Attributes;

/// <summary>
/// Validates that a property is required if another property has a specific value.
/// If a property is null, an empty collection (unless allowed), or an empty or white-space-only string, validation fails.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Validation behavior is exercised through task functional tests.")]
[AttributeUsage(AttributeTargets.Property)]
internal class RequiredIfAttribute(string dependentProperty, params object[] targetValues) : ValidationAttribute
{
    /// <summary>
    /// Whether an empty collection satisfies the requirement.
    /// </summary>
    /// <example>true</example>
    public bool AllowEmptyCollection { get; set; }

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        var field = validationContext.ObjectType.GetProperty(dependentProperty);

        if (field == null)
            return new ValidationResult($"Unknown property: {dependentProperty}");

        var dependentValue = field.GetValue(validationContext.ObjectInstance);

        if (!targetValues.Contains(dependentValue)) return ValidationResult.Success;

        if (value == null ||
            (value is string s && string.IsNullOrWhiteSpace(s)) ||
            (!AllowEmptyCollection && value is IEnumerable collection && !collection.Cast<object>().Any()))
        {
            return new ValidationResult(ErrorMessage ?? $"{validationContext.DisplayName} is required.");
        }

        return ValidationResult.Success;
    }
}
