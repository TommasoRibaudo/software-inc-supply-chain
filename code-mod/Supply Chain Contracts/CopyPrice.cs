using UnityEngine;

// In the game's window for ordering copies: what one copy costs and what companies pay for it, for the player's computer parts.
public class CopyPrice
{
    // The game makes a new list each time the window opens
    private IStockable[] _done = null;

    public void Show(CopyOrderWindow window)
    {
        if (window == null || window.Window == null || !window.Window.Shown || window.Products == null || window.Products == _done) { return; }
        _done = window.Products;
        SoftwareProduct part = _done.Length == 1 ? _done[0] as SoftwareProduct : null;
        if (part == null || !SupplyLedger.Instance.Orders.IsPart(part)) { return; }
        int mode = SupplyLedger.Instance.Choice.Prices.Mode(part);
        if (mode == CompanyPrices.NotForSale) { return; }
        Forecast f = SupplyLedger.Instance.Choice.Ask(part);
        if (f.Projects == 0 || !f.PerUnit) { return; }
        double cost = part.GetPrintPrice(false);
        string pay = PriceWindow.Amount(f.Low[mode], f.High[mode], true);
        // Less than the copy costs, or than what is left of it after the publisher
        if (PartOrders.Keeps(part, PriceWindow.Middle(f, mode), cost) < 0.0) { pay = Utilities.FontColor(pay, Color.red); }
        SheetRows.Add(window.InfoSheet, new string[] { "Cost per copy", "Companies pay" }, new string[] { Utilities.Currency(cost, true, false), pay },
            new string[] { "What you pay for one finished copy", "What companies pay for one. Red means you lose money on every copy you order for them" });
    }
}
