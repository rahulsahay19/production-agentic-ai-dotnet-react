using Microsoft.EntityFrameworkCore;
using NexaStore.Application.Orders;
using NexaStore.Infrastructure.Persistence;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace NexaStore.Infrastructure.AI
{
    public sealed class PendingOrderConfirmation(Guid stateId, string code, Guid customerId,
     AddressDto shippingAddress, AddressDto billingAddress, string cartFingerprint,
     DateTimeOffset expiresAt, SemaphoreSlim gate, Guid? orderId)
    {
        public Guid StateId { get; } = stateId;
        public string Code { get; } = code;
        public Guid CustomerId { get; } = customerId;
        public AddressDto ShippingAddress { get; } = shippingAddress;
        public AddressDto BillingAddress { get; } = billingAddress;
        public string CartFingerprint { get; } = cartFingerprint;
        public DateTimeOffset ExpiresAt { get; } = expiresAt;
        public SemaphoreSlim Gate { get; } = gate;
        public Guid? OrderId { get; set; } = orderId;
    }

    public sealed class OrderConfirmationStore(NexaStoreDbContext db, CommerceAgentOptions options, TimeProvider timeProvider)
    {
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new(StringComparer.Ordinal);
        private sealed record AddressPayload(AddressDto Shipping, AddressDto Billing);

        public async Task<PendingOrderConfirmation> CreateAsync(Guid customerId, AddressDto shippingAddress,
            AddressDto billingAddress, string cartFingerprint, CancellationToken cancellationToken)
        {
            var now = timeProvider.GetUtcNow();
            var code = Guid.NewGuid().ToString("N").ToUpperInvariant();
            var hash = Hash(code);
            var state = new AgentWorkflowState(customerId, hash,
                JsonSerializer.Serialize(new AddressPayload(shippingAddress, billingAddress)),
                cartFingerprint, now, now.AddMinutes(options.ConfirmationLifetimeMinutes));
            db.AgentWorkflowStates.Add(state);
            await db.SaveChangesAsync(cancellationToken);
            return ToPending(state, code);
        }

        public async Task<PendingOrderConfirmation?> FindAsync(string code, CancellationToken cancellationToken)
        {
            var hash = Hash(code.Trim());
            var state = await db.AgentWorkflowStates.SingleOrDefaultAsync(x => x.ConfirmationHash == hash, cancellationToken);
            return state is null || state.ExpiresAt <= timeProvider.GetUtcNow() ? null : ToPending(state, code.Trim());
        }

        public async Task CompleteAsync(Guid stateId, Guid orderId, CancellationToken cancellationToken)
        {
            var state = await db.AgentWorkflowStates.SingleAsync(x => x.Id == stateId, cancellationToken);
            state.Complete(orderId);
            await db.SaveChangesAsync(cancellationToken);
        }

        public async Task<PendingOrderConfirmation?> FindByStateIdAsync(Guid stateId, CancellationToken cancellationToken)
        {
            var state = await db.AgentWorkflowStates.SingleOrDefaultAsync(x => x.Id == stateId, cancellationToken);
            return state is null ? null : ToPending(state, string.Empty);
        }

        private static PendingOrderConfirmation ToPending(AgentWorkflowState state, string code)
        {
            var payload = JsonSerializer.Deserialize<AddressPayload>(state.Payload)!;
            return new PendingOrderConfirmation(state.Id, code, state.CustomerId, payload.Shipping, payload.Billing,
                state.CartFingerprint, state.ExpiresAt,
                Gates.GetOrAdd(state.ConfirmationHash, _ => new SemaphoreSlim(1, 1)), state.OrderId);
        }

        private static string Hash(string code) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
    }
}