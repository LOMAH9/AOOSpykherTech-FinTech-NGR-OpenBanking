namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Domain;

public sealed class CollectionAggregate
{
    private CollectionAggregate(
        string collectionId,
        string merchantId,
        decimal amount,
        string currency,
        string customerReference,
        string paymentPurposeCode,
        string remittanceReference,
        string correlationId,
        string causationId,
        string idempotencyKey,
        DateTimeOffset createdAtUtc)
    {
        CollectionId = collectionId;
        MerchantId = merchantId;
        Amount = amount;
        Currency = currency;
        CustomerReference = customerReference;
        PaymentPurposeCode = paymentPurposeCode;
        RemittanceReference = remittanceReference;
        CorrelationId = correlationId;
        CausationId = causationId;
        IdempotencyKey = idempotencyKey;
        CreatedAtUtc = createdAtUtc;
        Status = CollectionStatus.Pending;
    }

    public string CollectionId { get; }
    public string MerchantId { get; }
    public decimal Amount { get; }
    public string Currency { get; }
    public string CustomerReference { get; }
    public string PaymentPurposeCode { get; }
    public string RemittanceReference { get; }
    public string CorrelationId { get; }
    public string CausationId { get; }
    public string IdempotencyKey { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset? UpdatedAtUtc { get; private set; }
    public CollectionStatus Status { get; private set; }
    public string? SelectedRail { get; private set; }
    public string? FailureReason { get; private set; }

    public static CollectionAggregate Create(
        string collectionId,
        string merchantId,
        decimal amount,
        string currency,
        string customerReference,
        string paymentPurposeCode,
        string remittanceReference,
        string correlationId,
        string causationId,
        string idempotencyKey,
        DateTimeOffset createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(collectionId)) throw new ArgumentException("Collection id is required.");
        if (string.IsNullOrWhiteSpace(merchantId)) throw new ArgumentException("Merchant id is required.");
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(currency)) throw new ArgumentException("Currency is required.");
        if (string.IsNullOrWhiteSpace(correlationId)) throw new ArgumentException("Correlation id is required.");
        if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new ArgumentException("Idempotency key is required.");

        return new CollectionAggregate(
            collectionId,
            merchantId,
            amount,
            currency.ToUpperInvariant(),
            customerReference,
            paymentPurposeCode,
            remittanceReference,
            correlationId,
            causationId,
            idempotencyKey,
            createdAtUtc);
    }

    public void MarkDispatched(string railCode, DateTimeOffset whenUtc)
    {
        if (Status != CollectionStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot mark dispatched from status {Status}.");
        }

        Status = CollectionStatus.DispatchedToRail;
        SelectedRail = railCode;
        UpdatedAtUtc = whenUtc;
    }

    public void MarkFailed(string reason, DateTimeOffset whenUtc)
    {
        Status = CollectionStatus.Failed;
        FailureReason = reason;
        UpdatedAtUtc = whenUtc;
    }
}
