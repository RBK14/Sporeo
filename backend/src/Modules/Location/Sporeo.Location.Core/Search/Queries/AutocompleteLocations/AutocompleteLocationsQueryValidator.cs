using FluentValidation;
using Sporeo.Location.Core.Search.Validation;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Core.Search.Queries.AutocompleteLocations;

/// <summary>
/// Validates <see cref="AutocompleteLocationsQuery"/> search text, session token and language.
/// </summary>
internal sealed class AutocompleteLocationsQueryValidator : AbstractValidator<AutocompleteLocationsQuery>
{
    public AutocompleteLocationsQueryValidator()
    {
        RuleFor(query => query.Input)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(Errors.Search.InputRequired.Code)
            .WithMessage(Errors.Search.InputRequired.Message)
            .Must(input => input.Trim().Length <= Errors.Search.MaxInputLength)
            .WithErrorCode(Errors.Search.InputTooLong.Code)
            .WithMessage(Errors.Search.InputTooLong.Message);

        SearchValidationRules.ApplySessionTokenRules(RuleFor(query => query.SessionToken));
        SearchValidationRules.ApplyLanguageCodeRules(RuleFor(query => query.LanguageCode));
    }
}
