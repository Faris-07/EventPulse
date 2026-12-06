using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using EventPulse.Tests.E2E.Pages;
using Microsoft.Playwright;
using NUnit.Framework;

namespace EventPulse.Tests.E2E
{
    [TestFixture]
    public class HoldTicketsTests
    {
        private IPlaywright _playwright;
        private IBrowser _browser;
        private IPage _page;
        private TicketSelectionPage _ticketSelectionPage;

        [SetUp]
        public async Task SetUp()
        {
            _playwright = await Playwright.CreateAsync();

            _browser = await _playwright.Chromium.LaunchAsync(
                new BrowserTypeLaunchOptions
                {
                    Headless = true
                });

            _page = await _browser.NewPageAsync();

            _ticketSelectionPage =
                new TicketSelectionPage(_page);
        }

        [TearDown]
        public async Task TearDown()
        {
            if (_browser != null)
            {
                await _browser.CloseAsync();
            }

            _playwright?.Dispose();
        }

        [Test]
        public async Task CanHoldTwoGeneralAdmissionTickets()
        {
            var baseUrl =
                Environment.GetEnvironmentVariable("EVENTPULSE_WEB_URL");

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                baseUrl = "http://localhost:5002";
            }

            // Open the EventPulse application and wait for Blazor Server interactivity.
            await _ticketSelectionPage.NavigateAsync(baseUrl);
            await _ticketSelectionPage.WaitForPageHeadingAsync();
            await _ticketSelectionPage.WaitForInteractivityAsync();

            // Select General Admission tickets.
            await _ticketSelectionPage.SelectTicketTypeAsync("GA");

            // Wait for Blazor Server to update the estimated total.
            await _ticketSelectionPage.WaitForEstimatedTotalAsync("£50.00");

            // Increase the quantity from one to two.
            await _ticketSelectionPage.IncreaseQuantityAsync();

            // Wait for the quantity and estimated total to update.
            await _ticketSelectionPage.WaitForQuantityAsync("2");
            await _ticketSelectionPage.WaitForEstimatedTotalAsync("£100.00");

            // Verify the quantity and estimated total.
            var quantity =
                await _ticketSelectionPage.GetQuantityAsync();

            var estimatedTotal =
                await _ticketSelectionPage.GetEstimatedTotalAsync();

            Assert.That(quantity.Trim(), Is.EqualTo("2"));
            Assert.That(estimatedTotal.Trim(), Is.EqualTo("£100.00"));

            // Submit the reservation.
            await _ticketSelectionPage.HoldTicketsAsync();

            // Verify the successful reservation.
            await _ticketSelectionPage.WaitForSuccessAsync();

            var holdReference =
                await _ticketSelectionPage.GetHoldReferenceAsync();

            var countdown =
                await _ticketSelectionPage.GetCountdownAsync();

            Assert.That(holdReference.Trim(), Is.Not.Empty);

            Assert.That(
                Regex.IsMatch(countdown.Trim(), @"^\d{2}:\d{2}$"),
                Is.True,
                "The hold countdown should use MM:SS format.");

            // Verify that the hold button is disabled after reservation.
            Assert.That(
                await _ticketSelectionPage.IsHoldButtonDisabledAsync(),
                Is.True);
        }
    }
}
