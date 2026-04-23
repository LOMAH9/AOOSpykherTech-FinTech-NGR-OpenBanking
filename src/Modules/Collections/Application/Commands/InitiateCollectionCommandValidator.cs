using FluentValidation;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Commands;

public sealed class InitiateCollectionCommandValidator : AbstractValidator<InitiateCollectionCommand>
{
    public InitiateCollectionCommandValidator()
    {
        RuleFor(x => x.CollectionId).NotEmpty();
        RuleFor(x => x.MerchantId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Currency).Length(3);
        RuleFor(x => x.IdempotencyKey).NotEmpty();
        RuleFor(x => x.CorrelationId).NotEmpty();
        RuleFor(x => x.CausationId).NotEmpty();
        RuleFor(x => x.ConsentId).NotEmpty();
        RuleFor(x => x.DebtorAccountNumber).NotEmpty();
        RuleFor(x => x.CreditorAccountNumber).NotEmpty();
        RuleFor(x => x.DebtorBankCode).NotEmpty();
        RuleFor(x => x.CreditorBankCode).NotEmpty();
    }
}
