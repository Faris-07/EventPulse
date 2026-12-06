using Microsoft.Playwright;
using System.Threading.Tasks;
using static Microsoft.Playwright.Assertions;

namespace EventPulse.Tests.E2E.Pages
{
    public class TicketSelectionPage
    {
        private readonly IPage _page;

        public TicketSelectionPage(IPage page)
        {
            _page = page;
        }

        private ILocator PageHeading =>
            _page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions { Name = "Choose your tickets" });

        private ILocator InteractiveReady =>
            _page.GetByTestId("blazor-ready");

        private ILocator TicketType =>
            _page.GetByTestId("ticket-type");

        private ILocator Quantity =>
            _page.GetByTestId("ticket-quantity");

        private ILocator IncreaseQuantityButton =>
            _page.GetByTestId("increase-quantity");

        private ILocator EstimatedTotal =>
            _page.GetByTestId("estimated-total");

        private ILocator HoldTicketsButton =>
            _page.GetByTestId("hold-tickets");

        private ILocator SuccessMessage =>
            _page.GetByTestId("hold-success");

        private ILocator HoldReference =>
            _page.GetByTestId("hold-reference");

        private ILocator Countdown =>
            _page.GetByTestId("hold-countdown");

        public Task NavigateAsync(string baseUrl)
        {
            return _page.GotoAsync(baseUrl);
        }

        public Task WaitForPageHeadingAsync()
        {
            return PageHeading.WaitForAsync(
                new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Visible,
                    Timeout = 10000
                });
        }

        public Task WaitForInteractivityAsync()
        {
            return InteractiveReady.WaitForAsync(
                new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Visible,
                    Timeout = 15000
                });
        }

        public Task SelectTicketTypeAsync(string ticketType)
        {
            return TicketType.SelectOptionAsync(ticketType);
        }

        public Task IncreaseQuantityAsync()
        {
            return IncreaseQuantityButton.ClickAsync();
        }

        public Task WaitForQuantityAsync(string expectedQuantity)
        {
            return Expect(Quantity).ToHaveTextAsync(
                expectedQuantity,
                new LocatorAssertionsToHaveTextOptions
                {
                    Timeout = 10000
                });
        }

        public Task WaitForEstimatedTotalAsync(string expectedTotal)
        {
            return Expect(EstimatedTotal).ToHaveTextAsync(
                expectedTotal,
                new LocatorAssertionsToHaveTextOptions
                {
                    Timeout = 10000
                });
        }

        public Task<string> GetQuantityAsync()
        {
            return Quantity.InnerTextAsync();
        }

        public Task<string> GetEstimatedTotalAsync()
        {
            return EstimatedTotal.InnerTextAsync();
        }

        public Task HoldTicketsAsync()
        {
            return HoldTicketsButton.ClickAsync();
        }

        public Task WaitForSuccessAsync()
        {
            return SuccessMessage.WaitForAsync(
                new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Visible,
                    Timeout = 10000
                });
        }

        public Task<string> GetHoldReferenceAsync()
        {
            return HoldReference.InnerTextAsync();
        }

        public Task<string> GetCountdownAsync()
        {
            return Countdown.InnerTextAsync();
        }

        public Task<bool> IsHoldButtonDisabledAsync()
        {
            return HoldTicketsButton.IsDisabledAsync();
        }
    }
}
