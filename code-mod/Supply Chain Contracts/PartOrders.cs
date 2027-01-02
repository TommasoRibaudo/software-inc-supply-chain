using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Companies that build computers with a part of the player order it in batches. The player says yes or no once,
// and orders ship from the player's own stock. Units without a delivered part use a standard one, and pay the player nothing.
public partial class PartOrders
{
    public List<PartOrder> Orders = new List<PartOrder>();
    // Delivered in full in the last year, only to look at
    public List<PartOrder> Finished = new List<PartOrder>();

    // Only for testing. 1: accept everything and make the parts at factory cost. 2: accept everything and make nothing.
    public int Auto = 0;

    public const float Ahead = 4f;            // months before the release the first order ships by itself
    private const int AnswerMonths = 1;
    private const int DeliverMonths = 3;
    private const double FirstShare = 0.2;     // of the units they expect to sell in total
    private const double MonthsCovered = 3.0;  // a repeat order is for this many months of sales
    private const double SmallestOrder = 1000.0;
    private const double LargestOrder = 1000000.0;
    private const double MoneyShare = 0.5;     // of their cash in one order, at most
    private const int GiveUp = 2;              // refusals in a row before they stop asking
    private const double Penalty = 0.1;        // of the value that is missing, like the game's own printing deals

    private Dictionary<string, PartDeal> _deals = new Dictionary<string, PartDeal>();
    private uint _nextID = 1u;
    // Computers whose project began before there were orders are still paid per computer sold
    private bool _hasSince = false;
    private SDateTime _since;

    private int _offers, _accepted, _done, _late;
    private double _paid, _made, _fines;

    public void Clear()
    {
        Orders.Clear();
        Finished.Clear();
        _deals.Clear();
        _goals.Clear();
        _paused.Clear();
        _types.Clear();
        _guests.Clear();
        _atDesk.Clear();
        _nextID = 1u;
        _hasSince = false;
        _offers = _accepted = _done = _late = 0;
        _paid = _made = _fines = 0.0;
    }

    public void Begin()
    {
        if (_hasSince) { return; }
        _since = SDateTime.Now();
        _hasSince = true;
    }

    public string Summary()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        return "part orders " + _offers + ", accepted " + _accepted + ", completed " + _done + ", late " + _late + ", paid " + _paid.ToString("0", c)
            + ", making cost " + _made.ToString("0", c) + ", penalties " + _fines.ToString("0", c);
    }

    private static string Key(uint buyer, uint part)
    {
        return buyer + ":" + part;
    }

    private PartDeal Find(uint buyer, uint part)
    {
        PartDeal deal;
        return _deals.TryGetValue(Key(buyer, part), out deal) ? deal : null;
    }

    // They were turned down, and will not order this part again
    public static bool Ended(PartDeal deal)
    {
        return deal != null && deal.Refused >= GiveUp;
    }

    // How many sold products of this buyer have the part inside
    public double Used(SupplyLink link, SoftwareProduct buyer, SoftwareProduct part)
    {
        PartDeal deal = Find(link.BuyerID, link.PartID);
        if (deal != null) { return deal.Delivered - deal.Stock; }
        return Applies(link, buyer, part) ? 0.0 : buyer.UnitSum;
    }

    // Daily users of the products that have the part inside
    public double UsersOf(SupplyLink link, SoftwareProduct buyer, SoftwareProduct part)
    {
        return buyer.UnitSum == 0u ? 0.0 : buyer.Userbase * Math.Min(1.0, Used(link, buyer, part) / buyer.UnitSum);
    }

    // Turned down before it ever got one of our parts
    public bool Gone(SupplyLink link, SoftwareProduct buyer, SoftwareProduct part)
    {
        return Ended(Find(link.BuyerID, link.PartID)) && !Inside(link, buyer, part);
    }

    // Is a part of ours really inside, or only planned to be? Without orders it is in every one.
    public bool Inside(SupplyLink link, SoftwareProduct buyer, SoftwareProduct part)
    {
        return !Applies(link, buyer, part) || Delivered(link.BuyerID, link.PartID) > 0.0;
    }

    // Is this part supplied by order, instead of paid for every computer sold?
    public bool Applies(SoftwareProduct part, Company buyer, SDateTime started, double standard)
    {
        return _hasSince && standard > 0.0 && !SupplyLedger.NoMaker(part) && part.DevCompany == GameSettings.Instance.MyCompany && buyer != null
            && started >= _since && Publishers.Pays(part, buyer);
    }

    public bool Applies(SupplyLink link, SoftwareProduct buyer, SoftwareProduct part)
    {
        return buyer != null && link.BasePrice > 0f && Applies(part, buyer.DevCompany, buyer.DevStart, link.BasePrice);
    }

    // The price of the first order also counts after the release
    public float AgreedPrice(uint buyer, uint part, float otherwise)
    {
        PartDeal deal = Find(buyer, part);
        return deal == null ? otherwise : deal.UnitPrice;
    }

    public double Delivered(uint buyer, uint part)
    {
        PartDeal deal = Find(buyer, part);
        return deal == null ? 0.0 : deal.Delivered;
    }

    // Computers were sold. Those with a delivered part cost the agreed price, the others the standard one.
    public void Sold(SupplyLink link, double units)
    {
        PartDeal deal = DealFor(link.BuyerID, link.PartID, link.UnitPrice, link.BasePrice);
        double used = Math.Min(deal.Stock, units);
        deal.Stock -= used;
        deal.SoldThisMonth += units;
        link.Spent += used * link.UnitPrice + (units - used) * link.BasePrice;
    }

    // Takes parts that are already delivered and paid. Returns how many there were.
    public uint UseStock(SupplyLink link, uint units)
    {
        PartDeal deal = Find(link.BuyerID, link.PartID);
        if (deal == null || deal.Stock < 1.0) { return 0u; }
        uint used = (uint)Math.Min(Math.Floor(deal.Stock), (double)units);
        deal.Stock -= used;
        link.Spent += used * link.UnitPrice;
        return used;
    }

    private PartDeal DealFor(uint buyer, uint part, float price, float standard)
    {
        PartDeal deal = Find(buyer, part);
        if (deal != null) { return deal; }
        deal = new PartDeal();
        deal.BuyerID = buyer;
        deal.PartID = part;
        deal.UnitPrice = price;
        deal.BasePrice = standard;
        deal.NextAsk = SDateTime.Now();
        _deals[Key(buyer, part)] = deal;
        return deal;
    }

    // What one unit costs in the player's own factory, in components
    public static double MakingCost(SoftwareProduct part)
    {
        return part.HardwarePrice;
    }

    public static double Missing(PartOrder order)
    {
        return order.Amount - order.Delivered;
    }

    public static double Fine(PartOrder order)
    {
        return Missing(order) * order.UnitPrice * Penalty;
    }

    public SimulatedCompany.ProductPrototype Project(uint id)
    {
        List<SimulatedCompany.ProductPrototype> running = SupplyLedger.Instance.Choice.Running();
        for (int i = 0; i < running.Count; i++) { if (running[i].SWID.HasValue && running[i].SWID.Value == id) { return running[i]; } }
        return null;
    }

    public void OnDay(SDateTime now, List<SupplyLink> links)
    {
        for (int i = 0; i < links.Count; i++)
        {
            PartDeal deal = Find(links[i].BuyerID, links[i].PartID);
            if (deal == null || deal.Early <= 0.0) { continue; }
            links[i].PaidTotal += deal.Early;
            links[i].PaidThisMonth += deal.Early;
            deal.Early = 0.0;
        }
        AskForProjects(now);
        // The nearest deadline is served first
        Orders.Sort(delegate(PartOrder a, PartOrder b) { return a.Deadline.CompareTo(b.Deadline); });
        List<PartOrder> all = new List<PartOrder>(Orders);
        for (int i = 0; i < all.Count; i++) { Handle(all[i], now, links, Auto > 0); }
    }

    // early: the player sends it now, and not when they need it
    private void Handle(PartOrder order, SDateTime now, List<SupplyLink> links, bool early)
    {
        SoftwareProduct part = SupplyLedger.Find(order.PartID);
        SoftwareProduct product = SupplyLedger.Find(order.BuyerID);
        SimulatedCompany.ProductPrototype project = product == null ? Project(order.BuyerID) : null;
        Company buyer = product != null ? product.DevCompany : (project == null ? null : project.DevCompany);
        // The part was sold to someone else, the computer was cancelled or left the market, or its maker is gone: nobody is to blame
        if (SupplyLedger.NoMaker(part) || part.DevCompany != GameSettings.Instance.MyCompany || buyer == null || buyer.Bankrupt || (product != null
            && product.Archived) || !Publishers.Pays(part, buyer))
        {
            Orders.Remove(order);
            if (order.State == PartOrder.Accepted) { Tell("An order for " + Missing(order).ToString("N0") + " of your " + (part == null ? "parts" : part.Name)
                + " was cancelled, because the customer no longer needs it.", NotificationManager.NotificationType.Neutral); }
            return;
        }
        PartDeal deal = DealFor(order.BuyerID, order.PartID, order.UnitPrice, SupplyLedger.PartPrice(product != null ? product.Category : project.Category, part.Type.Name));
        // They need the first parts when the computer comes out, also when that takes longer than planned
        if (project != null && project.ReleaseDate > order.Deadline) { order.Deadline = project.ReleaseDate; }
        if (order.State == PartOrder.Offered)
        {
            if (Auto > 0) { Accept(order); }
            else
            {
                if (now > order.AnswerBy) { Turn(order, deal, now); }
                return;
            }
        }
        // Shops can still sell them until then
        if (!early && project != null && SDateTime.GetMonths(now, order.Deadline) > Ahead) { return; }
        uint amount = Math.Min(order.Amount - order.Delivered, part.PhysicalCopies);
        if (amount > 0u) { Ship(order, deal, part, product, project, buyer, amount, now, links); }
        if (order.Delivered >= order.Amount)
        {
            Orders.Remove(order);
            deal.Refused = 0;
            _done++;
            part.DevCompany.ChangeBusinessRep(order.Amount / 100000000f, "Printing", 1f);
            order.State = PartOrder.Finished;
            order.AnswerBy = now;
            Finished.Add(order);
        }
        else if (now > order.Deadline)
        {
            double missing = Missing(order);
            double fine = Punish(order, part, buyer);
            _late++;
            Turn(order, deal, now);
            Tell("You delivered " + missing.ToString("N0") + " " + part.Name + " too few to " + buyer.Name + ", so you had to pay them " + Utilities.Currency(fine, true,
                false) + ".", NotificationManager.NotificationType.Issue);
        }
    }

    private void Ship(PartOrder order, PartDeal deal, SoftwareProduct part, SoftwareProduct product, SimulatedCompany.ProductPrototype project, Company buyer,
        uint amount, SDateTime now, List<SupplyLink> links)
    {
        part.PhysicalCopies = part.PhysicalCopies - amount;
        order.Delivered += amount;
        Shipped(part, amount);
        deal.Stock += amount;
        deal.Delivered += amount;
        double pay = (double)amount * order.UnitPrice;
        _paid += pay;
        part.DevCompany.MakeTransaction(pay, Company.TransactionCategory.Deals, true, part.Name, true);
        part.AddToCashflow(0, 0, 0, 0f, (float)pay, now);
        SupplyLedger.Instance.Publishing.Used(part, amount * MakingCost(part));
        // The game charges the buyer the standard price when it buys its computers, so only the difference is new
        double extra = amount * ((double)order.UnitPrice - deal.BasePrice);
        if (product != null) { SupplyLedger.ChangePartsBill(product, part, extra); }
        else
        {
            buyer.MakeTransaction(-extra, Company.TransactionCategory.Distribution, true, part.Name, true);
            project.AddLoss((float)extra, SoftwareProduct.LossType.Copies, true, false);
        }
        for (int i = 0; i < links.Count; i++)
        {
            if (links[i].BuyerID != order.BuyerID || links[i].PartID != order.PartID) { continue; }
            links[i].PaidTotal += pay;
            links[i].PaidThisMonth += pay;
            return;
        }
        deal.Early += pay;
    }

    public void Accept(PartOrder order)
    {
        if (order.State != PartOrder.Offered || !Orders.Contains(order)) { return; }
        order.State = PartOrder.Accepted;
        PartDeal deal = Find(order.BuyerID, order.PartID);
        if (deal != null) { deal.Agreed = true; }
        _accepted++;
        if (Auto != 1) { return; }
        SoftwareProduct part = SupplyLedger.Find(order.PartID);
        double cost = order.Amount * MakingCost(part);
        part.PhysicalCopies = part.PhysicalCopies + order.Amount;
        part.DevCompany.MakeTransaction(-cost, Company.TransactionCategory.Distribution, true, part.Name, true);
        _made += cost;
    }

    public void Decline(PartOrder order)
    {
        if (order.State != PartOrder.Offered || !Orders.Contains(order)) { return; }
        Orders.Remove(order);
        End(DealFor(order.BuyerID, order.PartID, order.UnitPrice, 0f), 1);
    }

    // No answer, or not delivered in time. They use standard parts for now and ask once more later.
    private void Turn(PartOrder order, PartDeal deal, SDateTime now)
    {
        Orders.Remove(order);
        deal.Refused++;
        deal.NextAsk = now + DeliverMonths;
        if (Ended(deal)) { End(deal, 2); }
    }

    // Whoever starts a computer with the player's part offers a deal, more than a year before they need the first parts
    private void AskForProjects(SDateTime now)
    {
        List<SimulatedCompany.ProductPrototype> running = SupplyLedger.Instance.Choice.Running();
        for (int i = 0; i < running.Count; i++)
        {
            SimulatedCompany.ProductPrototype project = running[i];
            if (!project.DevStarted) { continue; }
            foreach (KeyValuePair<string, SoftwareProduct> need in project.Needs)
            {
                SoftwareProduct part = need.Value;
                float standard = SupplyLedger.PartPrice(project.Category, need.Key);
                if (part == null || part.IsMock || !Applies(part, project.DevCompany, project.DevStart, standard) || !SupplyLedger.Requires(project.Features,
                    need.Key)) { continue; }
                uint id = project.ForceID();
                PartDeal deal = Find(id, part.ID);
                if (deal != null && (deal.Agreed || Ended(deal) || deal.Delivered > 0.0 || deal.Visit != NoVisit || now < deal.NextAsk || HasOrder(deal))) { continue; }
                PartAgreement agreed = SupplyLedger.Instance.Agreements.Agree(SupplyLedger.Instance.Choice, id, part, project.DevCompany, project.DevStart,
                    project.Category, project.Needs.Count);
                deal = DealFor(id, part.ID, agreed.UnitPrice, standard);
                deal.Expected = project.Price > 0f ? SupplyLedger.Instance.Choice.SalesForecast(project.DevCompany, project.Type, now) / project.Price : 0.0;
                if (deal.Expected * FirstShare < SmallestOrder) { deal.NextAsk = now + DeliverMonths; }
                else if (Auto > 0) { Propose(deal, false); }
                else { deal.Visit = Planned; }
            }
        }
    }

    // Computers that sell keep needing parts
    public void OnMonth(SDateTime now, List<SupplyLink> links)
    {
        for (int i = Finished.Count - 1; i >= 0; i--) { if (SDateTime.GetMonths(Finished[i].AnswerBy, now) > 12f) { Finished.RemoveAt(i); } }
        for (int i = 0; i < links.Count; i++)
        {
            PartDeal deal = Find(links[i].BuyerID, links[i].PartID);
            if (deal == null) { continue; }
            double sold = deal.SoldThisMonth;
            deal.SoldThisMonth = 0.0;
            if (Ended(deal) || now < deal.NextAsk || HasOrder(deal)) { continue; }
            SoftwareProduct buyer = SupplyLedger.Find(deal.BuyerID);
            SoftwareProduct part = SupplyLedger.Find(deal.PartID);
            if (buyer == null || !Applies(links[i], buyer, part)) { continue; }
            if (deal.Stock >= 2.0 * sold) { continue; }
            PartOrder order = Offer(deal.BuyerID, part, buyer.DevCompany, MonthsCovered * sold - deal.Stock, now, now + DeliverMonths);
            if (order == null) { continue; }
            string what = order.Amount.ToString("N0") + " " + part.Name + " for " + buyer.Name;
            string price = Utilities.Currency(order.UnitPrice, true, false) + " for each. ";
            if (deal.Agreed)
            {
                Accept(order);
                Tell(buyer.DevCompany.Name + " ordered another " + what + " and pays " + price + "Deliver them by " + order.Deadline.ToCompactString() + ".",
                    NotificationManager.NotificationType.Neutral);
            }
            else { Tell(buyer.DevCompany.Name + " wants " + what + " and pays " + price + "Answer in " + UsedInWindow.Title + " by " + order.AnswerBy.ToCompactString() + ".",
                NotificationManager.NotificationType.Neutral); }
        }
    }

    private bool HasOrder(PartDeal deal)
    {
        for (int i = 0; i < Orders.Count; i++) { if (Orders[i].BuyerID == deal.BuyerID && Orders[i].PartID == deal.PartID) { return true; } }
        return false;
    }

    // Returns null when it is too small, or they cannot pay for it
    private PartOrder Offer(uint buyerID, SoftwareProduct part, Company buyer, double units, SDateTime now, SDateTime deadline)
    {
        PartDeal deal = Find(buyerID, part.ID);
        if (deal == null || deal.UnitPrice <= 0f) { return null; }
        units = Math.Min(units, Math.Min(LargestOrder, Math.Max(0.0, buyer.Money) * MoneyShare / deal.UnitPrice));
        if (units < SmallestOrder) { return null; }
        // Two digits are enough: 23,000 instead of 22,871
        double step = Math.Pow(10.0, Math.Floor(Math.Log10(units)) - 1.0);
        PartOrder order = new PartOrder();
        order.ID = _nextID++;
        order.BuyerID = buyerID;
        order.PartID = part.ID;
        order.Amount = (uint)Math.Round(Math.Round(units / step) * step);
        order.UnitPrice = deal.UnitPrice;
        order.State = PartOrder.Offered;
        order.AnswerBy = now + AnswerMonths;
        order.Deadline = deadline;
        Orders.Add(order);
        _offers++;
        return order;
    }

    private static void Tell(string text, NotificationManager.NotificationType kind)
    {
        NotificationManager.AddNotification(text, Icons.Name, kind);
    }

    private static string Date(SDateTime d)
    {
        return d.Minute + "," + d.Hour + "," + d.Day + "," + d.Month + "," + d.Year;
    }

    private static SDateTime Date(string text)
    {
        string[] f = text.Split(',');
        if (f.Length < 5)
        {
            Num.Bad++;
            return SDateTime.Now();
        }
        return new SDateTime(Num.I(f[0]), Num.I(f[1]), Num.I(f[2]), Num.I(f[3]), Num.I(f[4]));
    }

    public string Save()
    {
        if (!_hasSince) { return ""; }
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCORDERS1|" + Date(_since) + "|" + _nextID);
        foreach (PartDeal d in _deals.Values)
        {
            text.Append("\nD|").Append(d.BuyerID).Append('|').Append(d.PartID).Append('|').Append(d.UnitPrice.ToString("R", c)).Append('|').Append(d.BasePrice.ToString("R", c));
            text.Append('|').Append(d.Stock.ToString("R", c)).Append('|').Append(d.Delivered.ToString("R", c)).Append('|').Append(d.Early.ToString("R", c));
            text.Append('|').Append(d.SoldThisMonth.ToString("R", c)).Append('|').Append(d.Refused).Append('|').Append(Date(d.NextAsk));
        }
        // Older versions of the mod skip the lines they do not know
        foreach (PartDeal d in _deals.Values)
        {
            if (d.Why != 0) { text.Append("\nE|").Append(d.BuyerID).Append('|').Append(d.PartID).Append('|').Append(d.Why).Append('|')
                .Append(d.After.Replace('|', '/').Replace('\n', ' ')); }
        }
        foreach (PartDeal d in _deals.Values)
        {
            if (!d.Agreed && d.Expected <= 0.0 && d.Visit == NoVisit) { continue; }
            text.Append("\nA|").Append(d.BuyerID).Append('|').Append(d.PartID).Append('|').Append(d.Agreed ? 1 : 0).Append('|').Append(d.Expected.ToString("R", c));
            text.Append('|').Append(d.Visit).Append('|').Append(d.Guest).Append('|').Append(Date(d.VisitBy));
        }
        foreach (KeyValuePair<uint, uint> goal in _goals) { text.Append("\nP|").Append(goal.Key).Append('|').Append(goal.Value); }
        for (int i = 0; i < Orders.Count + Finished.Count; i++)
        {
            PartOrder o = i < Orders.Count ? Orders[i] : Finished[i - Orders.Count];
            text.Append(o.State == PartOrder.Finished ? "\nF|" : "\nO|").Append(o.ID).Append('|').Append(o.BuyerID).Append('|').Append(o.PartID).Append('|')
                .Append(o.Amount).Append('|').Append(o.Delivered);
            text.Append('|').Append(o.UnitPrice.ToString("R", c)).Append('|').Append(o.State).Append('|').Append(Date(o.AnswerBy)).Append('|').Append(Date(o.Deadline));
        }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        if (!text.StartsWith("SCORDERS1|")) { return; }
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        string[] head = lines[0].Split('|');
        if (head.Length < 3) { return; }
        _since = Date(head[1]);
        _nextID = Num.U(head[2]);
        _hasSince = true;
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f[0] == "D" && f.Length == 11)
            {
                PartDeal d = new PartDeal();
                d.BuyerID = Num.U(f[1]);
                d.PartID = Num.U(f[2]);
                d.UnitPrice = Num.F(f[3]);
                d.BasePrice = Num.F(f[4]);
                d.Stock = Num.D(f[5]);
                d.Delivered = Num.D(f[6]);
                d.Early = Num.D(f[7]);
                d.SoldThisMonth = Num.D(f[8]);
                d.Refused = Num.I(f[9]);
                d.NextAsk = Date(f[10]);
                _deals[Key(d.BuyerID, d.PartID)] = d;
            }
            else if (f[0] == "E" && f.Length == 5)
            {
                PartDeal d = Find(Num.U(f[1]), Num.U(f[2]));
                if (d != null)
                {
                    d.Why = Num.I(f[3]);
                    d.After = f[4];
                }
            }
            else if (f[0] == "A" && f.Length == 8)
            {
                PartDeal d = Find(Num.U(f[1]), Num.U(f[2]));
                if (d != null)
                {
                    d.Agreed = Num.I(f[3]) == 1;
                    d.Expected = Num.D(f[4]);
                    d.Visit = Num.I(f[5]);
                    d.Guest = Num.U(f[6]);
                    d.VisitBy = Date(f[7]);
                }
            }
            else if (f[0] == "P" && f.Length == 3) { _goals[Num.U(f[1])] = Num.U(f[2]); }
            else if ((f[0] == "O" || f[0] == "F") && f.Length == 10)
            {
                PartOrder o = new PartOrder();
                o.ID = Num.U(f[1]);
                o.BuyerID = Num.U(f[2]);
                o.PartID = Num.U(f[3]);
                o.Amount = Num.U(f[4]);
                o.Delivered = Num.U(f[5]);
                o.UnitPrice = Num.F(f[6]);
                o.State = Num.I(f[7]);
                o.AnswerBy = Date(f[8]);
                o.Deadline = Date(f[9]);
                if (o.State == PartOrder.Finished) { Finished.Add(o); }
                else { Orders.Add(o); }
            }
        }
    }
}
