using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// What the game's own books of a product leave out, and the corrected figures.
public partial class ProductCosts
{
    // null when tools took nothing
    public List<double> ToolsByMonth(SoftwareProduct product)
    {
        List<double> months;
        return _tools.TryGetValue(product.ID, out months) ? months : null;
    }

    // The game's income of the last day and the marketing balance only know the costs in LastDayLoss
    public void Took(SoftwareProduct product, double amount, List<SupplyLink> links)
    {
        if (amount == 0.0 || !Ours(product)) { return; }
        int count = product.GetCashflow(false).Count;
        if (count == 0) { return; }
        List<double> months;
        if (!_tools.TryGetValue(product.ID, out months))
        {
            months = History(product, links, true);
            _tools[product.ID] = months;
        }
        while (months.Count < count) { months.Add(0.0); }
        months[count - 1] += amount;
        product.LastDayLoss += (float)amount;
    }

    // What the game does not know about: the share of sales, or what a part costs more than the standard price
    private static double Unknown(SupplyLink link, double paid)
    {
        if (link.Share > 0.0) { return paid; }
        return link.BasePrice > 0f && link.UnitPrice > 0f ? paid * (link.UnitPrice - link.BasePrice) / link.UnitPrice : 0.0;
    }

    private static double Recent(SoftwareProduct product, List<SupplyLink> links)
    {
        double sum = 0.0;
        for (int i = 0; i < links.Count; i++) { if (links[i].BuyerID == product.ID) { sum += links[i].PaidThisMonth + links[i].PaidLastMonth; } }
        return sum;
    }

    // This month and the last one are known. The months before share the rest by their income, because the share of tools hardly changes.
    private static List<double> History(SoftwareProduct product, List<SupplyLink> links, bool paying)
    {
        List<float> income = product.GetCashflow(false);
        List<double> months = new List<double>();
        for (int i = 0; i < income.Count; i++) { months.Add(0.0); }
        double now = 0.0;
        double last = 0.0;
        double rest = 0.0;
        for (int i = 0; i < links.Count; i++)
        {
            if (links[i].BuyerID != product.ID) { continue; }
            now += Unknown(links[i], links[i].PaidThisMonth);
            last += Unknown(links[i], links[i].PaidLastMonth);
            rest += Unknown(links[i], links[i].PaidTotal - links[i].PaidThisMonth - links[i].PaidLastMonth);
        }
        int at = months.Count - 1;
        if (paying || Math.Abs(now) >= 0.5) { months[at] = now; at--; }
        if (at >= 0 && Math.Abs(last) >= 0.5) { months[at] = last; at--; }
        double sum = 0.0;
        for (int i = 0; i <= at; i++) { sum += Math.Max(0f, income[i]); }
        if (sum > 0.0) { for (int i = 0; i <= at; i++) { months[i] = rest * Math.Max(0f, income[i]) / sum; } }
        return months;
    }

    // The game leaves the publisher's part of the sales out of a product's expenses, but counts the copies and marketing the publisher paid.
    // This is what is missing: negative when the publisher paid more than it took.
    public double MissingExpenses(SoftwareProduct product)
    {
        double[] known = Published(product);
        return known == null ? 0.0 : known[0] - known[1];
    }

    private double[] Published(SoftwareProduct product)
    {
        double[] known;
        _published.TryGetValue(product.ID, out known);
        PublisherDeal deal = product.Publishing;
        double[] books = product.LossBreakdown;
        bool open = books != null && books.Length > (int)SoftwareProduct.LossType.Publisher;
        double cut = open ? books[(int)SoftwareProduct.LossType.Publisher] : (deal != null ? deal.Cut : 0.0);
        // Once the product is archived or the deal is over, the last known figures stay
        if (known != null) { cut = Math.Max(cut, known[0]); }
        double[] split = open && deal != null ? PublisherPaid(product, deal, books) : null;
        double paid = split != null ? split[0] + split[1] + split[2] : (known == null ? 0.0 : known[1]);
        if (cut < 0.5 && paid < 0.5) { return null; }
        return new double[] { cut, paid };
    }

    // The game's cost chart without what the publisher paid. null when the game's own is right.
    public static double[] Books(SoftwareProduct product)
    {
        double[] books = product.LossBreakdown;
        if (product.Publishing == null || books == null || books.Length <= (int)SoftwareProduct.LossType.Publisher) { return null; }
        double[] paid = PublisherPaid(product, product.Publishing, books);
        if (paid[0] + paid[1] + paid[2] < 0.5) { return null; }
        double[] own = (double[])books.Clone();
        own[(int)SoftwareProduct.LossType.Copies] -= paid[0];
        own[(int)SoftwareProduct.LossType.Marketing] -= paid[1];
        own[(int)SoftwareProduct.LossType.Development] -= paid[2];
        return own;
    }

    // The part of the booked expenses that was the publisher's money: copies, marketing and press releases
    private static double[] PublisherPaid(SoftwareProduct product, PublisherDeal deal, double[] books)
    {
        bool prints = deal.Deals.Contains("Printing");
        bool promotes = deal.Deals.Contains("Marketing");
        // With such a deal the game does not let the player order copies or advertise
        double copies = prints ? books[(int)SoftwareProduct.LossType.Copies] : 0.0;
        double marketing = promotes ? books[(int)SoftwareProduct.LossType.Marketing] : 0.0;
        double paid = Math.Min(deal.Invested, copies + marketing);
        double part = copies + marketing > 0.0 ? paid / (copies + marketing) : 0.0;
        double[] split = new double[] { copies * part, marketing * part, 0.0 };
        if (!promotes || HUD.Instance == null || HUD.Instance.marketingWindow == null) { return split; }
        // The rest went into add-ons and press releases. The game books a press release as development, but loses the one at the end of the design.
        double rest = deal.Invested - paid - GameVersions.LostPressRelease();
        HashSet<AddOnProduct> done = new HashSet<AddOnProduct>();
        if (product.ForcedAddons != null) { for (int i = 0; i < product.ForcedAddons.Length; i++) { rest -= AddonPaid(product.ForcedAddons[i], prints, done); } }
        foreach (List<AddOnProduct> some in product.Addons.Values) { for (int i = 0; i < some.Count; i++) { rest -= AddonPaid(some[i], prints, done); } }
        split[2] = Math.Max(0.0, Math.Min(rest, books[(int)SoftwareProduct.LossType.Development]));
        return split;
    }

    private static double AddonPaid(AddOnProduct addon, bool prints, HashSet<AddOnProduct> done)
    {
        if (addon == null || !done.Add(addon)) { return 0.0; }
        return (prints ? addon.DistributionLoss : 0f) + addon.PostMarketingLoss;
    }
}
