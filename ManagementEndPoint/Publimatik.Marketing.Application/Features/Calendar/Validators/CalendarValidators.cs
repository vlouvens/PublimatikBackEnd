using FluentValidation;
using Publimatik.Marketing.Application.Features.Calendar.Contracts;

namespace Publimatik.Marketing.Application.Features.Calendar.Validators;

/// <summary>
/// ValidatUS pour la requête GetCalendarQuery
/// </summary>
public class GetCalendarQueryValidator : AbstractValidator<GetCalendarQuery>
{
    public GetCalendarQueryValidator()
    {
        RuleFor(q => q.UserId)
            .NotEmpty().WithMessage("L'ID utilisatUS est requis.");

        RuleFor(q => q.StartDate)
            .NotEmpty().WithMessage("La date de début est requise.");

        RuleFor(q => q.EndDate)
            .NotEmpty().WithMessage("La date de fin est requise.")
            .GreaterThan(q => q.StartDate).WithMessage("La date de fin doit être postériUSe à la date de début.");

        RuleFor(x => x)
            .Must(x => x.EndDate.Subtract(x.StartDate).Days <= 90)
            .WithMessage("La plage de dates ne peut pas dépasser 90 jours.");
    }
}

/// <summary>
/// ValidatUS pour la requête GetCalendarByDateQuery
/// </summary>
public class GetCalendarByDateQueryValidator : AbstractValidator<GetCalendarByDateQuery>
{
    public GetCalendarByDateQueryValidator()
    {
        RuleFor(q => q.UserId)
            .NotEmpty().WithMessage("L'ID utilisatUS est requis.");

        RuleFor(q => q.Date)
            .NotEmpty().WithMessage("La date est requise.");
    }
}

/// <summary>
/// ValidatUS pour la commande SyncCalendarCommand
/// </summary>
public class SyncCalendarCommandValidator : AbstractValidator<SyncCalendarCommand>
{
    public SyncCalendarCommandValidator()
    {
        RuleFor(c => c.UserId)
            .NotEmpty().WithMessage("L'ID utilisatUS est requis.");

        RuleFor(c => c.Provider)
            .NotEmpty().WithMessage("Le fournissUS de calendrier est requis.")
            .MaximumLength(50).WithMessage("Le nom du fournissUS ne peut pas dépasser 50 caractères.");

        RuleFor(c => c.AccessToken)
            .NotEmpty().WithMessage("Le jeton d'accès est requis.");
    }
}

/// <summary>
/// ValidatUS pour la requête ExportCalendarQuery
/// </summary>
public class ExportCalendarQueryValidator : AbstractValidator<ExportCalendarQuery>
{
    public ExportCalendarQueryValidator()
    {
        RuleFor(q => q.UserId)
            .NotEmpty().WithMessage("L'ID utilisatUS est requis.");

        When(q => q.StartDate.HasValue && q.EndDate.HasValue, () =>
        {
            RuleFor(q => q.EndDate)
                .GreaterThan(q => q.StartDate)
                .WithMessage("La date de fin doit être postériUSe à la date de début.");
        });
    }
}