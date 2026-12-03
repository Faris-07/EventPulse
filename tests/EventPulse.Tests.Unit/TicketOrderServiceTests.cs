using System;
using EventPulse.Api.Models;
using EventPulse.Api.Services;
using FluentAssertions;
using Xunit;

namespace EventPulse.Tests.Unit
{
    public class TicketOrderServiceTests
    {
        private readonly TicketOrderService _sut = new TicketOrderService();

        [Fact]
        public void CreateHold_ValidRequest_ReturnsHoldResponseWith10MinExpiration()
        {
            // Arrange
            var request = new HoldRequest(1, "GA", 2);

            // Act
            var result = _sut.CreateHold(request);

            // Assert
            result.Should().NotBeNull();
            result.HoldId.Should().StartWith("HOLD-");
            result.HoldId.Should().HaveLength(13);
            result.Quantity.Should().Be(2);
            result.Subtotal.Should().Be(100.00m);
            result.ExpirationTimestamp.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(10), TimeSpan.FromSeconds(5));
        }

        [Fact]
        public void CreateHold_ExceedsMaxQuantityLimit_ThrowsArgumentException()
        {
            // Arrange (Attempting 5 tickets)
            var request = new HoldRequest(1, "GA", 5);

            // Act
            Action act = () => _sut.CreateHold(request);

            // Assert
            act.Should().Throw<ArgumentException>()
               .WithMessage("Maximum 4 tickets allowed per order.");
        }

        [Fact]
        public void CreateHold_ExceedsAvailableStock_ThrowsInvalidOperationException()
        {
            // Arrange (VIP has only 5 available; requesting 4 twice exceeds stock)
            var request1 = new HoldRequest(1, "VIP", 4);
            var request2 = new HoldRequest(1, "VIP", 2);

            _sut.CreateHold(request1);

            // Act
            Action act = () => _sut.CreateHold(request2);

            // Assert
            act.Should().Throw<InvalidOperationException>()
               .WithMessage("Insufficient stock. Only 1 remaining.");
        }


        [Fact]
        public void TryGetHold_AtExpirationTime_MarksHoldAsExpired()
        {
            // Arrange
            var currentTime = new DateTime(
                2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

            var sut = new TicketOrderService(() => currentTime);

            var createdHold = sut.CreateHold(
                new HoldRequest(1, "GA", 2));

            // Act - advance time to exactly 10 minutes
            currentTime = currentTime.AddMinutes(10);

            var found = sut.TryGetHold(
                createdHold.HoldId, out var hold);

            // Assert
            found.Should().BeTrue();
            hold.Should().NotBeNull();
            hold.Status.Should().Be(TicketHoldStatus.Expired);
        }

        [Fact]
        public void CreateHold_AfterExpiration_RestoresInventory()
        {
            // Arrange
            var currentTime = new DateTime(
                2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

            var sut = new TicketOrderService(() => currentTime);

            // GA stock starts at 10.
            // Two holds of 4 leave only 2 available.
            var firstHold = sut.CreateHold(
                new HoldRequest(1, "GA", 4));

            var secondHold = sut.CreateHold(
                new HoldRequest(1, "GA", 4));

            // Act - both reservations reach their expiry time.
            currentTime = currentTime.AddMinutes(10);

            // Creating another hold should first restore expired stock.
            var thirdHold = sut.CreateHold(
                new HoldRequest(1, "GA", 4));

            // Assert
            thirdHold.Should().NotBeNull();

            sut.TryGetHold(firstHold.HoldId, out var expiredFirst);
            sut.TryGetHold(secondHold.HoldId, out var expiredSecond);

            expiredFirst.Status.Should().Be(TicketHoldStatus.Expired);
            expiredSecond.Status.Should().Be(TicketHoldStatus.Expired);
        }

    }
}