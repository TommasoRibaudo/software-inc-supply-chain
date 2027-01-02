using System;
using UnityEngine;

// What goes to others from each sale, in the design window's own table: the game's row Royalties also gets the total with tools and stores,
// and the row Physical store cut says what a subscription really pays.
public class DesignCosts
{
    // The game makes a new list of tips each time it fills the table, so this tells whether it did
    private string[] _tips = null;
    private int _royaltyAt = -1;
    private double _royalty = -1.0;
    private string _shown = "";

    public void Show(DesignDocumentWindow window, SoftwareCategory category, double tools)
    {
        VarValueSheet sheet = window.DescriptionSh;
        if (sheet == null || sheet.ToolTips == null || category == null) { return; }
        // In-house software and platforms are not sold like this, the money of a subsidiary is its own, and businesses do not buy in shops
        if (window.IsDistribution() || window.Subsidiairy != null || (window.HouseToggle != null && window.HouseToggle.isOn) || BusinessCustomers.IsKind(category)) { return; }
        bool rent = window.SubscriptionToggle != null && window.SubscriptionToggle.isOn;
        if (sheet.ToolTips != _tips)
        {
            _tips = sheet.ToolTips;
            _shown = "";
            _royaltyAt = Array.IndexOf(_tips, "RoyaltyTip");
            _royalty = _royaltyAt < 0 ? -1.0 : Read(sheet, Localization.Loc("Royalties"));
            int shops = Array.IndexOf(_tips, "PhysicalstorecutDesc");
            if (rent && shops >= 0)
            {
                string cut = (ProductCosts.Shops(true) * 100.0).ToString("0.#") + "%";
                sheet.UpdateValue(shops, cut + ", once", true);
                _tips[shops] = "*Shops take " + cut + " of the first payment of a subscriber, because it is a subscription. Later payments are made online.";
            }
        }
        if (_royalty < 0.0) { return; }
        double boxed = category.Hardware ? 1.0 : MarketSimulation.GetPhysicalVsDigital(SDateTime.Now());
        double stores = ProductCosts.Stores(GameSettings.Instance.MyCompany, null, boxed, rent);
        double others = _royalty + stores;
        // The same limit as for a finished product: makers of tools take less
        double paid = ProductCosts.Limit > 0.0 && tools > 0.0 && others + tools > ProductCosts.Limit ? Math.Max(0.0, ProductCosts.Limit - others) : tools;
        double all = others + paid;
        string total = ProductCosts.Percent(all) + " in total";
        if (all >= 0.995) { total = Utilities.FontColor(total, Color.red); }
        string tip = "*From each " + (rent ? "monthly payment" : "sale") + ": " + ProductCosts.Percent(_royalty)
            + " royalties (publisher, lead designer, framework and patents), " + ProductCosts.Percent(paid) + " to the makers of your tools, "
            + ProductCosts.Percent(stores) + (rent ? " to online stores." : " to shops and online stores.") + " You keep "
                + Utilities.Currency(Math.Abs(1.0 - all) * window.Price * (all > 1.0 ? -1.0 : 1.0), true, false) + " of " + Utilities.Currency(window.Price, true, false) + ".";
        if (tip == _shown) { return; }
        _shown = tip;
        sheet.UpdateValue(_royaltyAt, ProductCosts.Percent(_royalty) + ", " + total, true);
        _tips[_royaltyAt] = tip;
    }

    // The game only keeps the rows for itself, but it does show them. Rows out of view are scrolled to and back within the same frame.
    private static double Read(VarValueSheet sheet, string name)
    {
        double found = Visible(sheet, name);
        if (found >= 0.0 || sheet.Scroll == null) { return found; }
        float place = sheet.Scroll.value;
        for (int i = 0; i <= 4 && found < 0.0; i++)
        {
            sheet.Scroll.value = i / 4f;
            sheet.UpdateText();
            found = Visible(sheet, name);
        }
        sheet.Scroll.value = place;
        sheet.UpdateText();
        return found;
    }

    private static double Visible(VarValueSheet sheet, string name)
    {
        if (sheet.VarText == null || sheet.ValueText == null) { return -1.0; }
        string[] names = sheet.VarText.text.Split('\n');
        string[] values = sheet.ValueText.text.Split('\n');
        for (int i = 0; i < names.Length && i < values.Length; i++)
        {
            if (names[i].Trim() != name) { continue; }
            double value;
            return double.TryParse(values[i].Trim().TrimEnd('%'), out value) ? value / 100.0 : -1.0;
        }
        return -1.0;
    }
}
