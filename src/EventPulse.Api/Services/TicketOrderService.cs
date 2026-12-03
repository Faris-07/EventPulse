
using System;
using System.Collections.Generic;
using System.Linq;
using EventPulse.Api.Models;

namespace EventPulse.Api.Services
{
    public interface ITicketOrderService
    {
        HoldResponse CreateHold(HoldRequest request);

        bool TryGetHold(string holdId, out TicketHold hold);
    }

    public class TicketOrderService : ITicketOrderService
    {
        private readonly object _syncLock = new object();

        private readonly Func<DateTime> _utcNow;

        private readonly Dictionary<string, TicketInventory> _inventory =
            new Dictionary<string, TicketInventory>
            {
                {
                    "VIP",
                    new TicketInventory
                    {
                        TicketTypeId = "VIP",
                        Price = 150.00m,
                        AvailableStock = 5
                    }
                },
                {
                    "GA",
                    new TicketInventory
                    {
                        TicketTypeId = "GA",
                        Price = 50.00m,
                        AvailableStock = 10
                    }
                },
                {
                    "EARLY",
                    new TicketInventory
                    {
                        TicketTypeId = "EARLY",
                        Price = 35.00m,
                        AvailableStock = 20
                    }
                }
            };

        private readonly Dictionary<string, TicketHold> _holds =
            new Dictionary<string, TicketHold>();

        // Default constructor used by dependency injection.
        public TicketOrderService()
            : this(() => DateTime.UtcNow)
        {
        }

        // Allows tests to control time without waiting ten minutes.
        public TicketOrderService(Func<DateTime> utcNow)
        {
            _utcNow = utcNow ??
                throw new ArgumentNullException(nameof(utcNow));
        }

        public HoldResponse CreateHold(HoldRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            lock (_syncLock)
            {
                var now = _utcNow();

                // Release stock belonging to expired reservations first.
                ExpireHolds(now);

                if (request.Quantity > 4)
                {
                    throw new ArgumentException(
                        "Maximum 4 tickets allowed per order.");
                }

                if (request.Quantity <= 0)
                {
                    throw new ArgumentException(
                        "Quantity must be greater than zero.");
                }

                if (string.IsNullOrWhiteSpace(request.TicketTypeId))
                {
                    throw new ArgumentException(
                        "Ticket type is required.");
                }

                if (!_inventory.TryGetValue(
                    request.TicketTypeId, out var item))
                {
                    throw new KeyNotFoundException(
                        $"Ticket type '{request.TicketTypeId}' was not found.");
                }

                if (request.Quantity > item.AvailableStock)
                {
                    throw new InvalidOperationException(
                        $"Insufficient stock. Only {item.AvailableStock} remaining.");
                }

                // Reserve the requested inventory.
                item.AvailableStock -= request.Quantity;

                var holdId = "HOLD-" +
                    Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();

                var expiration = now.AddMinutes(10);

                var hold = new TicketHold
                {
                    HoldId = holdId,
                    EventId = request.EventId,
                    TicketTypeId = request.TicketTypeId,
                    Quantity = request.Quantity,
                    Subtotal = request.Quantity * item.Price,
                    ExpirationTimestamp = expiration,
                    Status = TicketHoldStatus.Active
                };

                // Persist the reservation in memory.
                _holds.Add(holdId, hold);

                return new HoldResponse(
                    hold.HoldId,
                    hold.EventId,
                    hold.TicketTypeId,
                    hold.Quantity,
                    hold.Subtotal,
                    hold.ExpirationTimestamp);
            }
        }

        public bool TryGetHold(string holdId, out TicketHold hold)
        {
            lock (_syncLock)
            {
                ExpireHolds(_utcNow());

                if (string.IsNullOrWhiteSpace(holdId))
                {
                    hold = null;
                    return false;
                }

                return _holds.TryGetValue(holdId, out hold);
            }
        }

        private void ExpireHolds(DateTime now)
        {
            var expiredHolds = _holds.Values
                .Where(hold =>
                    hold.Status == TicketHoldStatus.Active &&
                    hold.ExpirationTimestamp <= now)
                .ToList();

            foreach (var hold in expiredHolds)
            {
                // Restore the reserved inventory exactly once.
                if (_inventory.TryGetValue(
                    hold.TicketTypeId, out var inventory))
                {
                    inventory.AvailableStock += hold.Quantity;
                }

                hold.Status = TicketHoldStatus.Expired;
            }
        }
    }
}
