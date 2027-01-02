using System;
using System.Collections.Generic;
using UnityEngine;

// The player's side of part orders: what is left of the price, how many parts are needed, and the production jobs for them.
public partial class PartOrders
{
    private const double Box = 1000.0;         // the game packs hardware in boxes of this many

    // Production jobs that this mod started or raised: part -> the maximum it set. When the player changes that, the job is theirs again.
    private Dictionary<uint, uint> _goals = new Dictionary<uint, uint>();
    private Dictionary<uint, float> _paused = new Dictionary<uint, float>();
    // Types of products that are built into computers, by name
    private Dictionary<string, bool> _types = new Dictionary<string, bool>();

    // One of the player's products that goes into computers, so companies order it in batches
    public bool IsPart(SoftwareProduct product)
    {
        if (product == null || product.Type == null || product.Category == null || !product.Category.Hardware || product.DevCompany != GameSettings.Instance.MyCompany
            || !CompanyPrices.CanSet(product) || BusinessCustomers.Buys(product)) { return false; }
        bool found;
        if (_types.TryGetValue(product.Type.Name, out found)) { return found; }
        foreach (SoftwareType type in MarketSimulation.Active.SoftwareTypes.Values)
        {
            foreach (SoftwareCategory category in type.Categories.Values) { found = found || SupplyLedger.PartPrice(category, product.Type.Name) > 0f; }
        }
        _types[product.Type.Name] = found;
        return found;
    }

    // The publisher's part of what is left after the components, from 0 to 1
    public static double PublisherShare(SoftwareProduct part)
    {
        if (!Publishers.On || part == null || part.Archived) { return 0.0; }
        PublisherDeal deal = part.Publishing;
        if (deal == null || deal.Publisher == null || deal.Deals == null || !deal.Deals.Contains(Publishers.Licences)) { return 0.0; }
        return deal.GetApplicableRoyalty();
    }

    // What the player keeps of one part sold to a company, when getting it costs this much
    public static double Keeps(SoftwareProduct part, double price, double cost)
    {
        return price - cost - PublisherShare(part) * Math.Max(0.0, price - MakingCost(part));
    }

    private static string Money(double amount)
    {
        return Utilities.Currency(Math.Abs(amount), true, false);
    }

    // Is it worth selling this part to companies at this price?
    public static string Verdict(SoftwareProduct part, double price)
    {
        double make = Keeps(part, price, MakingCost(part));
        double order = Keeps(part, price, part.GetPrintPrice(false));
        string text;
        if (order >= 0.0) { text = "Profitable either way: you keep " + Money(make) + " on each one you make yourself, and " + Money(order) + " on each one you order as a copy."; }
        else if (make >= 0.0) { text = "Only profitable if you make them yourself: you keep " + Money(make) + " on each. If you order the copies, you lose " + Money(order) + " on each."; }
        else { text = "Not profitable: you lose " + Money(make) + " on each one you make yourself, and " + Money(order) + " on each one you order as a copy."; }
        double share = PublisherShare(part);
        return text + " That is after components" + (share > 0.0 ? " and your publisher, who gets " + ProductCosts.Percent(share) + " of what is left after them" : "") + ", before power and wages.";
    }

    public List<PartDeal> Deals(uint part)
    {
        List<PartDeal> found = new List<PartDeal>();
        foreach (PartDeal deal in _deals.Values) { if (deal.PartID == part) { found.Add(deal); } }
        return found;
    }

    public PartOrder OrderOf(uint buyer, uint part)
    {
        for (int i = 0; i < Orders.Count; i++) { if (Orders[i].BuyerID == buyer && Orders[i].PartID == part) { return Orders[i]; } }
        return null;
    }

    // Customers that wait for an answer or a delivery
    public int ToDo(uint part)
    {
        int n = 0;
        for (int i = 0; i < Orders.Count; i++) { if (Orders[i].PartID == part) { n++; } }
        return n;
    }

    // extra: an order that is only offered, as if it were accepted. Or null.
    public PartNeeds Needs(SoftwareProduct part, PartOrder extra)
    {
        SDateTime now = SDateTime.Now();
        PartNeeds needs = new PartNeeds();
        needs.Stock = part.PhysicalCopies;
        needs.Waiting = GameSettings.Instance.GetPrintsInStorage(part, false);
        double monthly = Math.Max(0, part.GetLastPhysicalSales()) * (double)GameSettings.DaysPerMonth;
        PrintJob job = GameSettings.Instance.GetPrintJob(part);
        double speed = job == null || job.Priority <= 0f ? 0.0 : job.PrintPerMonth();
        List<PartOrder> mine = new List<PartOrder>();
        for (int i = 0; i < Orders.Count; i++) { if (Orders[i].PartID == part.ID && (Orders[i].State == PartOrder.Accepted || Orders[i] == extra)) { mine.Add(Orders[i]); } }
        mine.Sort(delegate(PartOrder a, PartOrder b) { return a.Deadline.CompareTo(b.Deadline); });
        for (int i = 0; i < mine.Count; i++)
        {
            needs.Owed += Missing(mine[i]);
            // What is there already can go out today, before shops sell it
            if (needs.Owed <= needs.Stock) { continue; }
            double months = Math.Max(0.0, SDateTime.GetMonths(now, mine[i].Deadline));
            // They ship long before that when there are enough
            needs.Shops = monthly * Math.Min(months, Ahead);
            double lacks = needs.Owed + needs.Shops - needs.Stock - needs.Waiting;
            if (lacks <= 0.0) { continue; }
            needs.Make = Math.Max(needs.Make, Math.Ceiling(lacks / Box) * Box);
            if (needs.Short != null) { continue; }
            needs.Short = mine[i];
            needs.ShortBy = needs.Make;
            // Without any production there is time to decide until they are needed soon
            needs.Late = speed * months < lacks && (speed > 0.0 || months <= Ahead);
        }
        return needs;
    }

    // How many of this order still have to be made, when the nearest deadlines get the stock first
    public double ToMake(PartOrder order, SoftwareProduct part)
    {
        double owed = Missing(order);
        int place = Orders.IndexOf(order);
        for (int i = 0; i < Orders.Count; i++)
        {
            PartOrder other = Orders[i];
            if (other == order || other.PartID != order.PartID || other.State != PartOrder.Accepted) { continue; }
            int earlier = other.Deadline.CompareTo(order.Deadline);
            if (earlier < 0 || (earlier == 0 && i < place)) { owed += Missing(other); }
        }
        return Math.Min(Missing(order), Math.Max(0.0, owed - part.PhysicalCopies));
    }

    // Sends a whole order at once, instead of at the end of the day
    public bool DeliverNow(PartOrder order)
    {
        SoftwareProduct part = SupplyLedger.Find(order.PartID);
        if (order.State != PartOrder.Accepted || !Orders.Contains(order) || part == null || part.PhysicalCopies < Missing(order)) { return false; }
        Handle(order, SDateTime.Now(), SupplyLedger.Instance.Links, true);
        return order.State == PartOrder.Finished;
    }

    // Is there an assembly line that can make this part?
    public static bool CanMake(SoftwareProduct part)
    {
        PrintJob job = GameSettings.Instance.GetPrintJob(part);
        if (job == null) { job = new PrintJob(part); }
        foreach (AssemblyLine line in GameSettings.Instance.GetAssemblyLines()) { if (line.IsCompatible(job) > 0) { return true; } }
        return false;
    }

    // The production job that is running already makes this many more
    public static bool Covered(SoftwareProduct part, double more)
    {
        PrintJob job = GameSettings.Instance.GetPrintJob(part);
        return job != null && job.Priority > 0f && !job.Limit.HasValue && (!job.Maximum.HasValue
            || job.Maximum.Value + 1.0 >= part.PhysicalCopies + (double)GameSettings.Instance.GetPrintsInStorage(part, false) + more);
    }

    // Makes this many more with the game's own production job. A maximum and not a limit, so the job is still there for the next order.
    public void Produce(SoftwareProduct part, double more)
    {
        uint goal = (uint)(part.PhysicalCopies + (double)GameSettings.Instance.GetPrintsInStorage(part, false) + more);
        PrintJob job = GameSettings.Instance.GetPrintJob(part);
        if (job == null)
        {
            job = new PrintJob(part);
            job.Maximum = goal;
            _goals[part.ID] = goal;
            // The game picks the assembly lines
            GameSettings.Instance.AddPrintOrder(job, true);
        }
        else
        {
            if (job.Priority <= 0f) { Pause(part); }
            // Without any limit it already makes as many as it can
            if (job.Limit.HasValue || (job.Maximum.HasValue && job.Maximum.Value < goal))
            {
                job.Limit = null;
                job.Maximum = goal;
                _goals[part.ID] = goal;
            }
        }
        HUD.Instance.distributionWindow.RefreshOrders();
    }

    // Priority 0 is how the game pauses a job. Pausing again goes on with the priority it had.
    public void Pause(SoftwareProduct part)
    {
        PrintJob job = GameSettings.Instance.GetPrintJob(part);
        if (job == null) { return; }
        if (job.Priority > 0f)
        {
            _paused[part.ID] = job.Priority;
            job.Priority = 0f;
        }
        else
        {
            float before;
            job.Priority = _paused.TryGetValue(part.ID, out before) ? before : 1f;
        }
        DistributionWindow.RefreshHardwareStats();
        HUD.Instance.distributionWindow.RefreshOrders();
    }

    // What was delivered must not be made again before somebody orders it
    private void Shipped(SoftwareProduct part, uint amount)
    {
        uint goal;
        if (!_goals.TryGetValue(part.ID, out goal)) { return; }
        PrintJob job = GameSettings.Instance.GetPrintJob(part);
        if (job == null || !job.Maximum.HasValue || job.Maximum.Value != goal)
        {
            _goals.Remove(part.ID);
            return;
        }
        goal = goal > amount ? goal - amount : 0u;
        job.Maximum = goal;
        _goals[part.ID] = goal;
    }

    // They will not order again. Before the release they take another part, as long as none of ours was delivered.
    private void End(PartDeal deal, int why)
    {
        deal.Refused = GiveUp;
        deal.Why = why;
        SoftwareProduct part = SupplyLedger.Find(deal.PartID);
        SimulatedCompany.ProductPrototype project = Project(deal.BuyerID);
        if (part == null) { return; }
        if (project != null && deal.Delivered <= 0.0)
        {
            SoftwareProduct other = SupplyLedger.Instance.Choice.Drop(project, part);
            deal.After = other == null ? "" : other.Name;
            Tell(project.DevCompany.Name + " will build " + project.Name + " with " + (other == null ? "standard parts" : other.Name) + " instead of your " + part.Name + ".",
                NotificationManager.NotificationType.Neutral);
            return;
        }
        SoftwareProduct product = SupplyLedger.Find(deal.BuyerID);
        string name = product != null ? product.Name : (project == null ? "" : project.Name);
        Company buyer = product != null ? product.DevCompany : (project == null ? null : project.DevCompany);
        if (buyer != null) { Tell(buyer.Name + " will not order more " + part.Name + " for " + name + ". It uses standard parts from now on.", NotificationManager.NotificationType.Neutral); }
    }
}
