using NexaStore.Application.Orders;
using System.Collections.Concurrent;

namespace NexaStore.Infrastructure.AI
{
    public sealed class PendingOrderConfirmation(
        string code,
        Guid customerId,
        AddressDto shippingAddress,
        AddressDto billingAddress,
        string cartFingerprint,
        DateTimeOffset expiresAt)
    {
        public string Code { get; } = code;
        public Guid CustomerId { get; } = customerId;
        public AddressDto ShippingAddress { get; } = shippingAddress;
        public AddressDto BillingAddress { get; } = billingAddress;
        public string CartFingerprint { get; } = cartFingerprint;
        public DateTimeOffset ExpiresAt { get; } = expiresAt;
        public SemaphoreSlim Gate { get; } = new(1, 1);
        public Guid? OrderId { get; set; }
    }
    
    public sealed class OrderConfirmationStore(
        CommerceAgentOptions options,
        TimeProvider timeProvider)
    {
        private readonly ConcurrentDictionary<string, PendingOrderConfirmation> _confirmations =
            new(StringComparer.OrdinalIgnoreCase);

        public PendingOrderConfirmation Create(
            Guid customerId,
            AddressDto shippingAddress,
            AddressDto billingAddress,
            string cartFingerPrint)
        {
            RemoveExpired();
            var code = Guid.NewGuid().ToString("N").ToUpperInvariant();
            var confirmation = new PendingOrderConfirmation(
                code,
                customerId,
                shippingAddress,
                billingAddress,
                cartFingerPrint,
                timeProvider.GetUtcNow().AddMinutes(options.ConfirmationLifetimeMinutes));
            _confirmations[code] = confirmation;
            return confirmation;
        }

        public bool TryGet(string code, out PendingOrderConfirmation confirmation)
        {
            if(_confirmations.TryGetValue(code.Trim(), out confirmation!)
                && confirmation.ExpiresAt > timeProvider.GetUtcNow())
            {
                return true;
            }
            _confirmations.TryRemove(code.Trim(), out _);
            confirmation = null!;
            return false;
        }

        private void RemoveExpired()
        {
            var now = timeProvider.GetUtcNow();
            foreach(var entry in _confirmations.Where(entry => entry.Value.ExpiresAt <= now))
            {
                _confirmations.TryRemove(entry.Key, out _);
            }
        }
    }
}
