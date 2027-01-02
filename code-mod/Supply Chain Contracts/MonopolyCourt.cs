using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// What the customers of one maker have against it, for one type of product
public class MonopolyCase
{
    public uint Maker;
    public string Type = "";
    // How long this has been going on. It goes back down when the maker stops.
    public int Months;
    public bool Warned;
    // What each company paid above the normal price in that time
    public Dictionary<uint, double> Extra = new Dictionary<uint, double>();

    public double Sum()
    {
        double sum = 0.0;
        foreach (double extra in Extra.Values) { sum += extra; }
        return sum;
    }

    // A month without a reason to complain
    public void Calm()
    {
        double left = Months <= 1 ? 0.0 : (Months - 1.0) / Months;
        List<uint> customers = new List<uint>(Extra.Keys);
        for (int i = 0; i < customers.Count; i++) { Extra[customers[i]] *= left; }
        Months--;
        if (Months < 6) { Warned = false; }
    }
}

// Owning a market is allowed, and asking a high price too. Doing both for long ends in court.
// The player gets the game's own lawsuit. Other companies give the money back, also to the player, and are watched for some years.
public class MonopolyCourt
{
    public bool On = true;
    // Only for testing: 1 settles for the player at once, because nobody can click in a test match
    public int Auto = 0;
    // From this share of the products that companies built in the last years
    public double Share = 0.7;
    public double Months = 24.0;
    // What the customers want back, as a part of what they paid too much
    public double Claim = 1.5;
    // What other companies agree to give back
    public double Refund = 0.75;

    private const string Subject = "SupplyChainMonopoly";
    private const int Years = 3;
    private const int Fewest = 8;              // products, or it is not a market
    private const double Least = 100000.0;     // not worth a lawsuit below this
    private const double Chance = 0.17;        // a month, once they had enough
    private const int WatchedMonths = 60;

    private List<MonopolyCase> _cases = new List<MonopolyCase>();
    // Deals above the normal price, by buyer and part: which part of what they pay is extra
    private Dictionary<string, double> _over = new Dictionary<string, double>();
    // By maker and type: the month until which it has to behave
    private Dictionary<string, int> _watched = new Dictionary<string, int>();
    private int _suits, _settled;
    private double _claimed, _refunded;

    // The game looks up the name of a lawsuit in its language files, also after loading. Without this it would show an error there.
    public static void AddTexts()
    {
        if (Localization.CurrentTranslation != null) { Localization.CurrentTranslation.GetAllValues()[Subject] = new string[] { "abusing a monopoly" }; }
    }

    public void Clear()
    {
        _cases.Clear();
        _over.Clear();
        _watched.Clear();
        _suits = _settled = 0;
        _claimed = _refunded = 0.0;
    }

    public string Summary()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        return "player sued " + _suits + " for " + _claimed.ToString("0", c) + ", others gave back " + _settled + " times " + _refunded.ToString("0", c)
            + ", open complaints " + _cases.Count;
    }

    private static int MonthOf(SDateTime time)
    {
        return time.Year * 12 + time.Month;
    }

    public void Remember(uint buyer, uint part, PartTerms terms)
    {
        if (terms.Over > 0.0) { _over[buyer + ":" + part] = terms.Over; }
    }

    public bool Watched(Company maker, string type)
    {
        int until;
        return maker != null && _watched.TryGetValue(Hold.Who(maker) + ":" + type, out until) && MonthOf(SDateTime.Now()) < until;
    }

    public int MonthsSoFar(Company maker, string type)
    {
        MonopolyCase found = Find(Hold.Who(maker), type);
        return found == null ? 0 : found.Months;
    }

    private MonopolyCase Find(uint maker, string type)
    {
        for (int i = 0; i < _cases.Count; i++) { if (_cases[i].Maker == maker && _cases[i].Type == type) { return _cases[i]; } }
        return null;
    }

    // How many products of other companies were built in the last years with each maker's products of a type
    private static Dictionary<string, int> Uses(List<SupplyLink> links, SDateTime now, string only)
    {
        Dictionary<string, int> uses = new Dictionary<string, int>();
        for (int i = 0; i < links.Count; i++)
        {
            if (only != null && links[i].PartType != only) { continue; }
            SoftwareProduct buyer = SupplyLedger.Find(links[i].BuyerID);
            SoftwareProduct part = SupplyLedger.Find(links[i].PartID);
            if (buyer == null || part == null || buyer.DevCompany == null || part.DevCompany == null || (now - buyer.Release).Year >= Years) { continue; }
            uint maker = Hold.Who(part.DevCompany);
            if (Hold.Who(buyer.DevCompany) == maker) { continue; }
            Add(uses, maker + ":" + links[i].PartType);
            Add(uses, links[i].PartType);
        }
        return uses;
    }

    private static void Add(Dictionary<string, int> uses, string key)
    {
        int n;
        uses.TryGetValue(key, out n);
        uses[key] = n + 1;
    }

    // From 0 to 1. 0 while the market is too small to matter.
    private static double ShareOf(Dictionary<string, int> uses, uint maker, string type)
    {
        int all;
        int own;
        if (!uses.TryGetValue(type, out all) || all < Fewest || !uses.TryGetValue(maker + ":" + type, out own)) { return 0.0; }
        return (double)own / all;
    }

    public double ShareOf(Company maker, string type)
    {
        return maker == null ? 0.0 : ShareOf(Uses(SupplyLedger.Instance.Links, SDateTime.Now(), type), Hold.Who(maker), type);
    }

    // Called when the links hold the month that just ended
    public void OnMonth(MarketSimulation sim, SDateTime now, List<SupplyLink> links, PartChoice choice)
    {
        if (!On) { return; }
        Dictionary<string, int> uses = Uses(links, now, null);
        // Who still asks more than normal today. Going back to a normal price is enough to calm everybody down, even while old deals run on.
        HashSet<string> asking = new HashSet<string>();
        foreach (SoftwareProduct product in sim.GetAllProducts(false))
        {
            if (product.IsMock || product.InHouse || product.Type == null || product.DevCompany == null || (now - product.Release).Year >= 5) { continue; }
            int mode = choice.Prices.Mode(product);
            if (mode == CompanyPrices.Extortion || mode == CompanyPrices.Expensive) { asking.Add(Hold.Who(product.DevCompany) + ":" + product.Type.Name); }
        }
        HashSet<MonopolyCase> growing = new HashSet<MonopolyCase>();
        for (int i = 0; i < links.Count; i++)
        {
            double over;
            if (links[i].PaidLastMonth <= 0.0 || !_over.TryGetValue(links[i].BuyerID + ":" + links[i].PartID, out over)) { continue; }
            SoftwareProduct buyer = SupplyLedger.Find(links[i].BuyerID);
            SoftwareProduct part = SupplyLedger.Find(links[i].PartID);
            if (buyer == null || part == null || buyer.DevCompany == null || part.DevCompany == null) { continue; }
            uint maker = Hold.Who(part.DevCompany);
            uint customer = Hold.Who(buyer.DevCompany);
            if (maker == customer || !asking.Contains(maker + ":" + links[i].PartType) || ShareOf(uses, maker, links[i].PartType) < Share) { continue; }
            MonopolyCase found = Find(maker, links[i].PartType);
            if (found == null)
            {
                found = new MonopolyCase();
                found.Maker = maker;
                found.Type = links[i].PartType;
                _cases.Add(found);
            }
            growing.Add(found);
            double sum;
            found.Extra.TryGetValue(customer, out sum);
            found.Extra[customer] = sum + links[i].PaidLastMonth * over;
        }
        for (int i = _cases.Count - 1; i >= 0; i--)
        {
            MonopolyCase c = _cases[i];
            Company maker = sim.GetCompany(c.Maker);
            if (maker == null || maker.Bankrupt)
            {
                _cases.RemoveAt(i);
                continue;
            }
            if (!growing.Contains(c))
            {
                c.Calm();
                if (c.Months <= 0) { _cases.RemoveAt(i); }
                continue;
            }
            c.Months++;
            double share = ShareOf(uses, c.Maker, c.Type);
            if (!c.Warned && c.Months * 2 >= Months && maker == GameSettings.Instance.MyCompany)
            {
                c.Warned = true;
                NotificationManager.AddNotification("Companies complain about you: " + Math.Round(share * 100.0) + "% of new products are built with your "
                    + Localization.LocTry(c.Type) + ", and you ask more than normal. If this goes on, they will take you to court. Lower the price, or hire lawyers",
                    Icons.Name, NotificationManager.NotificationType.Warning);
            }
            if (c.Months < Months || c.Sum() < Least || sim.Random.NextDouble() >= Chance) { continue; }
            bool done = maker == GameSettings.Instance.MyCompany ? Sue(sim, c, share) : GiveBack(sim, now, choice, c, maker);
            if (done) { _cases.RemoveAt(i); }
        }
        List<string> old = new List<string>(_watched.Keys);
        for (int i = 0; i < old.Count; i++) { if (_watched[old[i]] <= MonthOf(now)) { _watched.Remove(old[i]); } }
        if (now.Month == 0) { ForgetOld(links); }
    }

    // The game's own lawsuit: settle, or let your lawyers work on it
    private bool Sue(MarketSimulation sim, MonopolyCase c, double share)
    {
        Company angriest = null;
        double most = 0.0;
        foreach (KeyValuePair<uint, double> paid in c.Extra)
        {
            Company customer = sim.GetCompany(paid.Key);
            if (customer == null || customer.Bankrupt || customer.IsPlayerOwned(true) || paid.Value <= most) { continue; }
            angriest = customer;
            most = paid.Value;
        }
        if (angriest == null) { return false; }
        double claim = Math.Round(c.Sum() * Claim / 1000.0) * 1000.0;
        _suits++;
        _claimed += claim;
        Debug.Log("Supply Chain Contracts: court " + c.Type + ", player sued by " + angriest.ID + " for " + claim.ToString("0", CultureInfo.InvariantCulture)
            + " after " + c.Months + " months, share " + share.ToString("0.00", CultureInfo.InvariantCulture));
        if (Auto > 0)
        {
            GameSettings.Instance.MyCompany.MakeTransaction(-claim, Company.TransactionCategory.Legal, true, "Lawsuit", false);
            angriest.MakeTransaction(claim, Company.TransactionCategory.Legal, true, "Lawsuit", false);
            return true;
        }
        // The more of the market, the harder to defend
        float difficulty = (float)PartChoice.Clamp(0.4 + 2.0 * (share - Share));
        GameSettings.Lawsuit suit = new GameSettings.Lawsuit(angriest, Subject, claim, difficulty);
        AddTexts();
        string reason = "SupplyChainMonopoly" + c.Type.Replace(" ", "");
        Localization.CurrentTranslation.GetAllValues()[reason] = new string[] { Math.Round(share * 100.0) + "% of new products are built with your "
            + Localization.LocTry(c.Type) + ", and you asked more than normal for " + c.Months + " months" };
        suit.Reasons.Add(reason);
        GameSettings.Instance.LaunchSuit(suit, true);
        return true;
    }

    // Other companies have no lawyers in the game, so they always settle
    private bool GiveBack(MarketSimulation sim, SDateTime now, PartChoice choice, MonopolyCase c, Company maker)
    {
        double all = c.Sum() * Refund;
        if (!maker.CanMakeTransaction(-all)) { return false; }
        double ours = 0.0;
        foreach (KeyValuePair<uint, double> paid in c.Extra)
        {
            Company customer = sim.GetCompany(paid.Key);
            if (customer == null || customer.Bankrupt) { continue; }
            double back = paid.Value * Refund;
            maker.MakeTransaction(-back, Company.TransactionCategory.Legal, true, "Lawsuit", false);
            customer.MakeTransaction(back, Company.TransactionCategory.Legal, true, "Lawsuit", false);
            _refunded += back;
            if (customer == GameSettings.Instance.MyCompany) { ours = back; }
        }
        _settled++;
        _watched[c.Maker + ":" + c.Type] = MonthOf(now) + WatchedMonths;
        foreach (SoftwareProduct product in sim.GetAllProducts(false))
        {
            if (product.Type == null || product.Type.Name != c.Type || product.DevCompany == null || product.IsMock) { continue; }
            int mode = choice.Prices.Mode(product);
            if (product.DevCompany == maker && (mode == CompanyPrices.Extortion || mode == CompanyPrices.Expensive)) { choice.Prices.Set(product,
                CompanyPrices.Normal, choice.Names.ForPrice(product, CompanyPrices.Normal)); }
        }
        Debug.Log("Supply Chain Contracts: court " + c.Type + ", " + maker.ID + " gave back " + all.ToString("0", CultureInfo.InvariantCulture) + " after " + c.Months + " months");
        string type = Localization.LocTry(c.Type);
        if (ours > 0.0)
        {
            NotificationManager.AddNotification(maker.Name + " asked too much for its " + type + " and had to give money back. You get " + Utilities.Currency(ours,
                true, false) + ". It asks normal prices for the next five years", Icons.Name, NotificationManager.NotificationType.Good);
        }
        else
        {
            SupplyLedger.Instance.News.Hear("refund", Newspaper.Section.Business, 0.7 + 0.5 * Press.Size(all), maker, null, maker.Name + " has to pay its customers back",
                maker.Name + " asked too much for its " + type + " and had to return " + BusinessCustomers.Money(all)
                    + " to its customers. It has to ask normal prices for the next five years.");
        }
        return true;
    }

    // Deals of products that are gone, or of projects that never came out
    private void ForgetOld(List<SupplyLink> links)
    {
        HashSet<string> alive = new HashSet<string>();
        for (int i = 0; i < links.Count; i++) { alive.Add(links[i].BuyerID + ":" + links[i].PartID); }
        List<string> keys = new List<string>(_over.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            string[] ids = keys[i].Split(':');
            if (alive.Contains(keys[i]) || SupplyLedger.Instance.Agreements.Find(Num.U(ids[0]), Num.U(ids[1])) != null) { continue; }
            _over.Remove(keys[i]);
        }
    }

    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCCOURT1");
        foreach (KeyValuePair<string, double> o in _over) { text.Append("\nO|").Append(o.Key).Append('|').Append(o.Value.ToString("R", c)); }
        foreach (KeyValuePair<string, int> w in _watched) { text.Append("\nW|").Append(w.Key).Append('|').Append(w.Value); }
        for (int i = 0; i < _cases.Count; i++)
        {
            MonopolyCase x = _cases[i];
            text.Append("\nC|").Append(x.Maker).Append('|').Append(x.Type).Append('|').Append(x.Months).Append('|').Append(x.Warned ? 1 : 0);
            foreach (KeyValuePair<uint, double> paid in x.Extra) { text.Append('|').Append(paid.Key).Append(':').Append(paid.Value.ToString("R", c)); }
        }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        if (lines[0] != "SCCOURT1") { return; }
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f[0] == "O" && f.Length == 3) { _over[f[1]] = Num.D(f[2]); }
            else if (f[0] == "W" && f.Length == 3) { _watched[f[1]] = Num.I(f[2]); }
            else if (f[0] == "C" && f.Length >= 5)
            {
                MonopolyCase x = new MonopolyCase();
                x.Maker = Num.U(f[1]);
                x.Type = f[2];
                x.Months = Num.I(f[3]);
                x.Warned = f[4] == "1";
                for (int j = 5; j < f.Length; j++)
                {
                    string[] paid = f[j].Split(':');
                    x.Extra[Num.U(paid[0])] = Num.D(paid[1]);
                }
                _cases.Add(x);
            }
        }
    }
}
