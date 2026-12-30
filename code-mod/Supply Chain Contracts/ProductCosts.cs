using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// One part, tool or licence inside one product
public class CostLine
{
    public SoftwareProduct Buyer;
    // null for the standard parts that no product stands behind
    public SoftwareProduct Part;
    public SupplyLink Link;
    public double PerUnit;
    public double Licence;
    public double Total;
    public bool Own;
    public bool MakerGone;
    // Commission: the part of the price that goes to somebody else, from 0 to 1
    public double Rate;
    // What the maker of a tool asked for, when it takes less because of the limit. Otherwise 0.
    public double Asked;
    // Only for commission that no part or tool stands behind, such as the publisher's
    public string Name;
    public string By;
    public string Terms;
}

// What one product costs its maker in parts, licences and commission
public class CostRow
{
    // null while it is in development
    public SoftwareProduct Product;
    public SoftwareWorkItem Project;
    public Company Maker;
    public string Name;
    public double Price;
    // Filled in Row: the game's compiler trips over a "new" here, in a class without methods
    public List<CostLine> Lines;
    public double PerUnit;
    public double Licence;
    public double Total;
    public double LastMonth;
    // All commission together, as a part of the price
    public double Rate;
    // How much of their share the makers of tools still take, from 0 to 1. Less than 1 when all commission together went over the limit.
    public double ToolsTake;
    // Commission without the shares of tools, paid so far
    public double Commission;
    public double Publisher;
    // The game keeps no books for it, so what it paid is worked out from its sales
    public bool Estimated;
    // The price is paid every month, so Rate and PerUnit are for each payment
    public bool Subscription;
}

// What the products of the player and the player's subsidiaries cost in parts, licences and commission
public class ProductCosts
{
    // Above this the makers of tools take less, so a sale does not cost more than it brings in. 0 switches it off.
    public static double Limit = 0.999;

    private Dictionary<uint, double> _monthStart = new Dictionary<uint, double>();
    private Dictionary<uint, double> _lastMonth = new Dictionary<uint, double>();
    // The game forgets what a product paid when it archives it
    private Dictionary<uint, double> _commission = new Dictionary<uint, double>();
    // From a save where the start of the month did not count commission yet
    private HashSet<uint> _old = new HashSet<uint>();
    // What the publisher of a product took, and what it paid for copies and marketing. The game forgets both.
    private Dictionary<uint, double[]> _published = new Dictionary<uint, double[]>();
    // What tools took in each month with sales, in the same order as the game's own list of income. The game does not count it there.
    private Dictionary<uint, List<double>> _tools = new Dictionary<uint, List<double>>();

    public void Clear()
    {
        _monthStart.Clear();
        _lastMonth.Clear();
        _commission.Clear();
        _old.Clear();
        _published.Clear();
        _tools.Clear();
    }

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

    // For saves from before this was counted
    public void Begin(List<SupplyLink> links)
    {
        for (int i = 0; i < links.Count; i++)
        {
            if (links[i].PaidTotal < 0.5 || _tools.ContainsKey(links[i].BuyerID)) { continue; }
            SoftwareProduct product = SupplyLedger.Find(links[i].BuyerID);
            if (product == null || !Ours(product) || product.GetCashflow(false).Count == 0) { continue; }
            List<double> months = History(product, links, false);
            _tools[product.ID] = months;
            // Only the part of the last day, when a month has several days
            double day = product.LastMonthGross > 0f ? Math.Min(1.0, (double)product.LastDayGross / product.LastMonthGross) : 0.0;
            if (Recent(product, links) >= 0.5) { product.LastDayLoss += (float)(months[months.Count - 1] * day); }
        }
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
        double rest = deal.Invested - paid;
        float[] press = HUD.Instance.marketingWindow.PressOptionCost;
        for (int i = 0; i < press.Length; i++) { rest -= press[i]; }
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

    public static double Left(CostRow row)
    {
        return row.Price - row.PerUnit;
    }

    // Less than half a cent is rounding
    public static bool Loses(CostRow row)
    {
        return row.Price > 0.0 && Left(row) < -0.005 && (row.Product == null || !row.Product.Archived);
    }

    private static bool Ours(SoftwareProduct product)
    {
        Company maker = product.DevCompany;
        return maker != null && !product.IsMock && (maker == GameSettings.Instance.MyCompany || maker.IsPlayerOwned(true));
    }

    // Products that use nothing are left out
    public List<CostRow> Rows(List<SupplyLink> links)
    {
        Dictionary<uint, List<SupplyLink>> byBuyer = new Dictionary<uint, List<SupplyLink>>();
        for (int i = 0; i < links.Count; i++)
        {
            List<SupplyLink> some;
            if (!byBuyer.TryGetValue(links[i].BuyerID, out some))
            {
                some = new List<SupplyLink>();
                byBuyer[links[i].BuyerID] = some;
            }
            some.Add(links[i]);
        }
        List<CostRow> rows = new List<CostRow>();
        foreach (SoftwareProduct product in GameSettings.Instance.simulation.GetAllProducts(true))
        {
            if (product == null || !Ours(product)) { continue; }
            List<SupplyLink> used;
            byBuyer.TryGetValue(product.ID, out used);
            CostRow row = Row(product, used);
            if (row.Lines.Count == 0) { continue; }
            _lastMonth.TryGetValue(product.ID, out row.LastMonth);
            rows.Add(row);
        }
        foreach (WorkItem work in GameSettings.Instance.MyCompany.WorkItems)
        {
            SoftwareWorkItem project = work as SoftwareWorkItem;
            // Work for others, add-ons and platforms are not sold like this
            if (project == null || project.AddOn || project.contract != null || project.ActiveDeal != null || project.InHouse || project.SWCategory == null || Platforms.IsPlatform(project.Type)) { continue; }
            SoftwareAlpha alpha = project as SoftwareAlpha;
            if (alpha != null && alpha.Released) { continue; }
            CostRow row = Row(project);
            if (row.Lines.Count > 0) { rows.Add(row); }
        }
        return rows;
    }

    // What a project will pay once it is out, with the deals agreed so far
    private static CostRow Row(SoftwareWorkItem project)
    {
        CostRow row = new CostRow();
        row.Project = project;
        row.Maker = GameSettings.Instance.MyCompany;
        row.Name = project.SoftwareName;
        row.Price = project.Price;
        row.Lines = new List<CostLine>();
        SupplyLedger ledger = SupplyLedger.Instance;
        List<SupplyLink> links = new List<SupplyLink>();
        if (project.Needs != null)
        {
            foreach (SoftwareProduct need in project.Needs.Values)
            {
                SoftwareProduct part = need != null && need.IsMock ? need.MockSucceeded : need;
                if (part == null || part.Type == null) { continue; }
                SupplyLink link = new SupplyLink();
                link.PartID = part.ID;
                link.PartType = part.Type.Name;
                link.BasePrice = SupplyLedger.PartPrice(project.SWCategory, link.PartType);
                PartAgreement deal = project.SWID.HasValue ? ledger.Agreements.Find(project.SWID.Value, part.ID) : null;
                if (deal != null)
                {
                    link.UnitPrice = deal.UnitPrice;
                    link.Share = deal.Share;
                }
                else
                {
                    // Written down at the end of the day, at this price
                    PartTerms terms = ledger.Choice.Terms(part, link.PartType, row.Maker, project.DevStart, link.BasePrice, project.Needs.Count);
                    link.UnitPrice = (float)(link.BasePrice * terms.Price);
                    link.Share = terms.Share;
                }
                links.Add(link);
            }
        }
        SoftwareAlpha alpha = project as SoftwareAlpha;
        double other = alpha != null && project.SWCategory.Hardware ? alpha.HardwarePrice : 0.0;
        for (int i = 0; i < links.Count; i++)
        {
            row.Lines.Add(Line(null, links[i], row));
            other -= SupplyLedger.Standard(links[i]);
        }
        AddOther(row, other, 0.0);
        if (row.Price > 0.0)
        {
            Employee lead = project.GetLeadDesigner();
            if (lead != null && !lead.HasDemanded(LeadDesignDemands.Demand.Royalties)) { lead = null; }
            // Nothing is sold yet, so boxes and downloads as the whole market buys them now
            double boxed = project.SWCategory.Hardware ? 1.0 : MarketSimulation.GetPhysicalVsDigital(SDateTime.Now());
            AddCommission(row, project.Publishing, lead, project.Framework, project.FrameworkRoyalty, project.TechLevels, project.GetWorkRoyalties(), null, boxed, project.SubscriptionBased, null);
        }
        Sum(row);
        return row;
    }

    private static CostLine Line(SoftwareProduct buyer, SupplyLink link, CostRow row)
    {
        CostLine line = new CostLine();
        line.Buyer = buyer;
        line.Link = link;
        line.Part = SupplyLedger.Find(link.PartID);
        line.MakerGone = SupplyLedger.NoMaker(line.Part);
        line.Own = !line.MakerGone && !line.Part.HasToPay(row.Maker);
        line.PerUnit = SupplyLedger.UnitCost(link, line.MakerGone, line.Own);
        if (link.Share > 0.0 && !line.Own && !line.MakerGone)
        {
            line.Rate = link.Share;
            line.PerUnit += link.Share * row.Price;
        }
        return line;
    }

    private static void AddOther(CostRow row, double other, double units)
    {
        if (other <= 0.005) { return; }
        CostLine line = new CostLine();
        line.Buyer = row.Product;
        line.PerUnit = other;
        line.Total = other * units;
        row.Lines.Add(line);
    }

    // Only the makers of tools give way. The game takes the other commission itself.
    private static void Lower(CostRow row)
    {
        row.ToolsTake = 1.0;
        double tools = 0.0;
        double others = 0.0;
        for (int i = 0; i < row.Lines.Count; i++)
        {
            if (row.Lines[i].Name == null) { tools += row.Lines[i].Rate; }
            else { others += row.Lines[i].Rate; }
        }
        if (Limit <= 0.0 || tools <= 0.0 || tools + others <= Limit) { return; }
        row.ToolsTake = Math.Max(0.0, Limit - others) / tools;
        for (int i = 0; i < row.Lines.Count; i++)
        {
            CostLine line = row.Lines[i];
            if (line.Name != null || line.Rate <= 0.0) { continue; }
            line.Asked = line.Rate;
            line.Rate *= row.ToolsTake;
            line.PerUnit -= (line.Asked - line.Rate) * row.Price;
        }
    }

    // For the payments: how much of their share the makers of this product's tools still take
    public double ToolsTake(SoftwareProduct product, List<SupplyLink> links)
    {
        if (Limit <= 0.0 || !Ours(product)) { return 1.0; }
        List<SupplyLink> used = new List<SupplyLink>();
        for (int i = 0; i < links.Count; i++) { if (links[i].BuyerID == product.ID) { used.Add(links[i]); } }
        return Row(product, used).ToolsTake;
    }

    private static void Sum(CostRow row)
    {
        Lower(row);
        for (int i = 0; i < row.Lines.Count; i++)
        {
            row.PerUnit += row.Lines[i].PerUnit;
            row.Licence += row.Lines[i].Licence;
            row.Total += row.Lines[i].Total;
            row.Rate += row.Lines[i].Rate;
            if (row.Lines[i].Name != null) { row.Commission += row.Lines[i].Total; }
        }
    }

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
        List<int> boxes = product.GetUnitSales(false);
        List<int> downloads = product.GetUnitSales(true);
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
    private static void AddCommission(CostRow row, PublisherDeal deal, Employee lead, SoftwareFramework framework, double frameworkShare, Dictionary<string, TechLevel> techs, IEnumerable<KeyValuePair<Company, float>> partners, DistributionPlatform only, double boxed, bool subscription, double[] paid)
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
            AddAlways(row, "Shops and online stores", "", first, rate, paid != null || row.Product == null ? Paid(paid, SoftwareProduct.LossType.Distribution, rate, sales) : StoresTook(row.Product, sales, online));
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
        string terms = Percent(rate) + " of what the others leave";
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
        AddCommission(row, product.Publishing, product.DesignerRoyalties ? product.LeadDesigner : null, product.Framework, product.FrameworkRoyalty, product.TechLevels, product.GetWorkRoyalties(), product.ExclusiveStore, Boxed(product), product.SubscriptionBased, paid);
    }

    // Kept for when the game archives a product. What a product loses is shown in the windows, never as a message.
    public void OnDay(List<SupplyLink> links)
    {
        List<CostRow> rows = Rows(links);
        for (int i = 0; i < rows.Count; i++)
        {
            CostRow row = rows[i];
            if (row.Product == null) { continue; }
            if (!row.Product.Archived) { _commission[row.Product.ID] = row.Commission; }
            double[] published = Published(row.Product);
            if (published != null) { _published[row.Product.ID] = published; }
        }
    }

    // For the log
    public string Summary(List<SupplyLink> links)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("commission");
        List<CostRow> rows = Rows(links);
        for (int i = 0; i < rows.Count; i++)
        {
            CostRow row = rows[i];
            text.Append(i == 0 ? " " : "; ").Append(row.Product != null ? row.Product.ID.ToString() : "project " + row.Name).Append(' ').Append(row.Rate.ToString("0.0000", c)).Append(" left ").Append(Left(row).ToString("0.00", c));
            text.Append(" paid ").Append(row.Commission.ToString("0", c)).Append(" total ").Append(row.Total.ToString("0", c));
            if (row.Product != null && row.Publisher >= 0.5) { text.Append(" profit ").Append((row.Product.Sum - row.Product.Loss - MissingExpenses(row.Product)).ToString("0", c)); }
            List<double> tools = row.Product == null ? null : ToolsByMonth(row.Product);
            if (tools == null) { continue; }
            List<float> income = row.Product.GetCashflow(false);
            text.Append(" last ").Append(row.Product.GetLastDayIncome(false).ToString("0", c)).Append(" months");
            for (int j = 0; j < income.Count; j++) { text.Append(' ').Append((income[j] - (j < tools.Count ? tools[j] : 0.0)).ToString("0", c)); }
        }
        return text.ToString();
    }

    private CostRow Row(SoftwareProduct product, List<SupplyLink> links)
    {
        CostRow row = new CostRow();
        row.Product = product;
        row.Maker = product.DevCompany;
        row.Name = product.Name;
        row.Price = product.Price;
        row.Lines = new List<CostLine>();
        // The game's price for all standard components together
        double other = product.Category != null && product.Category.Hardware ? product.HardwarePrice : 0.0;
        HashSet<uint> done = new HashSet<uint>();
        if (links != null)
        {
            for (int i = 0; i < links.Count; i++)
            {
                CostLine line = Line(product, links[i], row);
                line.Licence = line.Part == null ? 0.0 : product.GetToolValue(line.Part);
                line.Total = links[i].Spent + line.Licence;
                other -= SupplyLedger.Standard(links[i]);
                done.Add(links[i].PartID);
                row.Lines.Add(line);
            }
        }
        // Licences the game asked for during development, for things the finished product does not use
        foreach (ValueTuple<SoftwareProduct, float> tool in product.GetTools())
        {
            if (tool.Item1 == null || tool.Item2 <= 0f || !done.Add(tool.Item1.ID)) { continue; }
            CostLine line = new CostLine();
            line.Buyer = product;
            line.Part = tool.Item1;
            line.Licence = tool.Item2;
            line.Total = tool.Item2;
            row.Lines.Add(line);
        }
        AddOther(row, other, product.UnitSum);
        AddCommission(row, product);
        Sum(row);
        return row;
    }

    public void OnMonth(List<SupplyLink> links)
    {
        List<CostRow> rows = Rows(links);
        SDateTime now = SDateTime.Now();
        Dictionary<uint, double> start = new Dictionary<uint, double>();
        _lastMonth.Clear();
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Product == null) { continue; }
            uint id = rows[i].Product.ID;
            double before;
            // Not seen a month ago: new this month, or older and just bought. Only the first really cost something last month.
            if (!_monthStart.TryGetValue(id, out before)) { before = SDateTime.GetMonthsFlat(rows[i].Product.Release, now) <= 1 ? 0.0 : rows[i].Total; }
            else if (_old.Contains(id)) { before += rows[i].Commission; }
            _lastMonth[id] = Math.Max(0.0, rows[i].Total - before);
            start[id] = rows[i].Total;
        }
        _monthStart = start;
        _old.Clear();
    }

    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SC2");
        foreach (KeyValuePair<uint, double> m in _monthStart)
        {
            double last;
            _lastMonth.TryGetValue(m.Key, out last);
            text.Append('|').Append(m.Key).Append(':').Append(m.Value.ToString("R", c)).Append(':').Append(last.ToString("R", c));
            if (_old.Contains(m.Key)) { continue; }
            double commission;
            _commission.TryGetValue(m.Key, out commission);
            text.Append(':').Append(commission.ToString("R", c));
        }
        foreach (KeyValuePair<uint, double[]> p in _published) { text.Append("|P:").Append(p.Key).Append(':').Append(p.Value[0].ToString("R", c)).Append(':').Append(p.Value[1].ToString("R", c)); }
        foreach (KeyValuePair<uint, List<double>> t in _tools)
        {
            text.Append("|M:").Append(t.Key).Append(':');
            for (int i = 0; i < t.Value.Count; i++) { text.Append(i == 0 ? "" : ";").Append(t.Value[i].ToString("0.##", c)); }
        }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] all = text.Split('|');
        for (int i = 1; i < all.Length; i++)
        {
            string[] m = all[i].Split(':');
            uint id;
            // Older versions kept here which products they had sent a message about
            if (m[0] == "T") { continue; }
            double start;
            double last;
            if (m[0] == "M")
            {
                if (m.Length != 3 || !uint.TryParse(m[1], NumberStyles.Integer, c, out id)) { continue; }
                List<double> months = new List<double>();
                string[] values = m[2].Split(';');
                for (int j = 0; j < values.Length; j++)
                {
                    double value;
                    months.Add(double.TryParse(values[j], NumberStyles.Float, c, out value) ? value : 0.0);
                }
                _tools[id] = months;
                continue;
            }
            if (m[0] == "P")
            {
                if (m.Length == 4 && uint.TryParse(m[1], NumberStyles.Integer, c, out id) && double.TryParse(m[2], NumberStyles.Float, c, out start) && double.TryParse(m[3], NumberStyles.Float, c, out last)) { _published[id] = new double[] { start, last }; }
                continue;
            }
            if (m.Length < 3 || !uint.TryParse(m[0], NumberStyles.Integer, c, out id)) { continue; }
            if (!double.TryParse(m[1], NumberStyles.Float, c, out start) || !double.TryParse(m[2], NumberStyles.Float, c, out last)) { continue; }
            _monthStart[id] = start;
            _lastMonth[id] = last;
            double commission;
            // From before commission counted. Otherwise all of it would seem to be paid in one month.
            if (m.Length < 4 || !double.TryParse(m[3], NumberStyles.Float, c, out commission)) { _old.Add(id); }
            else { _commission[id] = commission; }
        }
    }
}
