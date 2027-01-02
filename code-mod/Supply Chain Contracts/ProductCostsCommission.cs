using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Everybody who gets a part of each sale: stores, publisher, lead designer and other royalties.
public partial class ProductCosts
{
    public static string Percent(double x)
    {
        return (x * 100.0).ToString("0.0") + "%";
    }

    // The commission of the online stores this company sells in, by their number of users: the way the game divides its sales
    private static double Online(Company seller, DistributionPlatform only)
    {
        List<DistributionPlatform> on = seller.GetPlatforms();
        int count = only != null ? 1 : (on == null ? 0 : on.Count);
        double users = 0.0;
        double cut = 0.0;
        for (int i = 0; i < count; i++)
        {
            DistributionPlatform store = only ?? on[i];
            users += store.ActualUsers;
            if (store.HasToPay(seller)) { cut += (double)store.ActualUsers * store.GetCut(); }
        }
        return users <= 0.0 ? 0.0 : cut / users;
    }

    // The part of the income that came from boxes in the last month with sales, or as the whole market buys when there is none
    private static double Boxed(SoftwareProduct product)
    {
        if (product.Category != null && product.Category.Hardware) { return 1.0; }
        // Whole numbers with a sign in 1.8, without one in 2.0
        var boxes = product.GetUnitSales(false);
        var downloads = product.GetUnitSales(true);
        for (int i = Math.Min(boxes.Count, downloads.Count) - 1; i >= 0; i--)
        {
            double sold = (double)boxes[i] + downloads[i];
            if (sold > 0.0) { return boxes[i] / sold; }
        }
        return MarketSimulation.GetPhysicalVsDigital(SDateTime.Now());
    }

    // What shops take of a subscriber's first payment, and only of that one. They take it from every sale of other products.
    public static double Shops(bool subscription)
    {
        return MarketSimulation.DistributionStandardCut * (subscription ? MarketSimulation.PhysicalSubscriptionCutFactor : 1.0);
    }

    // What shops and online stores take from each sale, or from each monthly payment of a subscriber: those are all made online
    public static double Stores(Company seller, DistributionPlatform only, double boxed, bool subscription)
    {
        double online = Online(seller, only);
        return subscription ? online : boxed * Shops(false) + (1.0 - boxed) * online;
    }

    // What stores took from a subscription since its release. Only the first payment for a box went through a shop.
    private static double StoresTook(SoftwareProduct product, double sales, double online)
    {
        // Not GetUnitSales: for a subscription the game keeps the number of subscribers there instead of boxes.
        // With several days in a month it books a part of each payment.
        double first = Math.Min(Math.Max(0.0, sales), (double)product.TotalPhysical * product.Price / Math.Max(1, GameSettings.DaysPerMonth));
        return first * Shops(true) + (sales - first) * online;
    }

    private static void Add(CostRow row, string name, string by, string terms, double rate, double total)
    {
        if (rate < 0.00005 && total < 0.5) { return; }
        AddAlways(row, name, by, terms, rate, total);
    }

    private static void AddAlways(CostRow row, string name, string by, string terms, double rate, double total)
    {
        CostLine line = new CostLine();
        line.Buyer = row.Product;
        line.Name = name;
        line.By = by ?? "";
        line.Terms = terms ?? Percent(rate) + " of sales";
        line.Rate = rate;
        line.PerUnit = rate * row.Price;
        line.Total = total;
        row.Lines.Add(line);
    }

    private static double Paid(double[] paid, SoftwareProduct.LossType type, double rate, double sales)
    {
        return paid != null ? (paid.Length > (int)type ? paid[(int)type] : 0.0) : rate * sales;
    }

    // Everybody who gets a part of each sale, the way the game takes it (MarketSimulation). paid: what the game booked for each kind so far.
    private static void AddCommission(CostRow row, PublisherDeal deal, Employee lead, SoftwareFramework framework, double frameworkShare, Dictionary<string,
        TechLevel> techs, IEnumerable<KeyValuePair<Company, float>> partners, DistributionPlatform only, double boxed, bool subscription, double[] paid)
    {
        double sales = row.Product == null ? 0.0 : row.Product.Sum - row.Product.LicenseSum;
        double all = 0.0;

        double rate = deal != null && deal.Publisher != null ? deal.GetApplicableRoyalty() : 0.0;
        all += rate;
        // A deal keeps its own books
        row.Publisher = paid != null ? Paid(paid, SoftwareProduct.LossType.Publisher, rate, sales) : (deal == null ? 0.0 : deal.Cut);
        Add(row, "Publisher", deal == null || deal.Publisher == null ? "" : deal.Publisher.Name, rate <= 0.0 ? "No deal any more" : null, rate, row.Publisher);

        double online = Online(row.Maker, only);
        rate = Stores(row.Maker, only, boxed, subscription);
        all += rate;
        row.Subscription = subscription;
        if (subscription)
        {
            // Not in the rate: it is paid once. It is in what was paid.
            string first = (Shops(true) * 100.0).ToString("0.#") + "% once in shops, " + Percent(online) + " online";
            AddAlways(row, "Shops and online stores", "", first, rate, paid != null || row.Product == null ? Paid(paid, SoftwareProduct.LossType.Distribution, rate,
                sales) : StoresTook(row.Product, sales, online));
        }
        else
        {
            string where = boxed >= 1.0 ? Percent(Shops(false)) + " in shops" : Percent(Shops(false)) + " in shops, " + Percent(online) + " online";
            Add(row, "Shops and online stores", "", where, rate, Paid(paid, SoftwareProduct.LossType.Distribution, rate, sales));
        }

        rate = lead != null ? 0.05 : 0.0;
        all += rate;
        Add(row, "Lead designer", lead == null ? "" : lead.Name, null, rate, Paid(paid, SoftwareProduct.LossType.LeadDesigner, rate, sales));

        rate = framework != null && framework.HasToPay(row.Maker) ? frameworkShare : 0.0;
        all += rate;
        Add(row, "Framework", framework == null || framework.Owner == null ? "" : framework.Owner.Name, null, rate, Paid(paid, SoftwareProduct.LossType.Framework, rate, sales));

        rate = 0.0;
        if (techs != null) { foreach (TechLevel tech in techs.Values) { if (tech != null && tech.HasToPay(row.Maker)) { rate += tech.Royalty; } } }
        all += rate;
        Add(row, "Patents", "", null, rate, Paid(paid, SoftwareProduct.LossType.Patents, rate, sales));

        rate = 0.0;
        if (partners != null) { foreach (KeyValuePair<Company, float> partner in partners) { rate += partner.Value; } }
        // They share what the others leave
        string terms = Percent(rate) + " of sales, after the other commissions";
        rate *= Math.Max(0.0, 1.0 - all);
        Add(row, "Partners", "", terms, rate, Paid(paid, SoftwareProduct.LossType.Deals, rate, sales));
    }

    private void AddCommission(CostRow row, SoftwareProduct product)
    {
        if (product.InHouse || Platforms.IsPlatform(product.Type)) { return; }
        if (product.Archived)
        {
            double before;
            _commission.TryGetValue(product.ID, out before);
            Add(row, "Publisher, stores and royalties", "", "Until it was archived", 0.0, before);
            return;
        }
        if (product.Price <= 0f) { return; }
        // The game only keeps books for what the player made. For products of subsidiaries and bought ones it is worked out from the sales.
        double[] paid = product.DevCompany.IsLocalPlayer && !product.Traded ? product.LossBreakdown : null;
        row.Estimated = paid == null && product.UnitSum > 0;
        AddCommission(row, product.Publishing, product.DesignerRoyalties ? product.LeadDesigner : null, product.Framework, product.FrameworkRoyalty,
            product.TechLevels, product.GetWorkRoyalties(), product.ExclusiveStore, Boxed(product), product.SubscriptionBased, paid);
    }
}
