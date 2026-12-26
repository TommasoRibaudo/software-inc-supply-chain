using System;
using System.Collections.Generic;
using System.Text;

// How used companies are to a maker's products, from 0 to 1. The more they are, the harder it is to leave.
// Counts for everyone in the same way: the player, their subsidiaries and all other companies.
public class Hold
{
    // What leaving costs a company that cannot do without the maker, on the same scale as PartChoice.Worth
    public double Feel = 0.1;
    // Each product in a row built with theirs adds this much
    public double PerProduct = 0.25;
    public double MostProducts = 0.75;
    // Each other type of product from the same maker that they use too, because it all works together
    public double PerOther = 0.125;
    public double MostOthers = 0.25;
    // What is left of the habit after paying a raised price: they start to look around
    public double Anger = 0.5;
    // Asked on top of the normal price from somebody who cannot do without. Tools: a share of sales for all tools together. Computer parts: in standard component prices.
    public double RaiseShare = 0.075;
    public double RaiseUnit = 0.3;
    // How much a company with perfect business sense holds back, because it thinks of later
    public double Patience = 0.4;

    private const int Years = 10;
    private const int OtherYears = 5;

    // Products that agreed to a raised price: buyer and part
    private HashSet<string> _raised = new HashSet<string>();
    // The same for the Expensive price: whoever pays that does not get attached
    private HashSet<string> _dear = new HashSet<string>();
    // By buyer, type and maker
    private Dictionary<string, double> _used = null;
    // By buyer and maker: the types
    private Dictionary<string, HashSet<string>> _types = null;
    // By maker and type: customers of the last years who paid a raised price
    private Dictionary<string, int> _angry = null;

    public void Clear()
    {
        _raised.Clear();
        _dear.Clear();
        Forget();
    }

    // Once a day is often enough
    public void Forget()
    {
        _used = null;
        _types = null;
        _angry = null;
    }

    // The player and their subsidiaries count as one
    private static uint Who(Company company)
    {
        Company player = GameSettings.Instance.MyCompany;
        return player != null && CompanyPrices.InGroup(company) ? player.ID : company.ID;
    }

    public double Of(Company buyer, Company maker, string type)
    {
        // Nobody asks more for what is free
        if (buyer == null || maker == null || maker == GameSettings.Instance.simulation.PublicDomain) { return 0.0; }
        if (_used == null) { Count(); }
        uint b = Who(buyer);
        uint m = Who(maker);
        if (b == m) { return 0.0; }
        double used;
        _used.TryGetValue(b + ":" + type + ":" + m, out used);
        int others = 0;
        HashSet<string> types;
        if (_types.TryGetValue(b + ":" + m, out types)) { others = types.Contains(type) ? types.Count - 1 : types.Count; }
        return Math.Min(1.0, used + Math.Min(MostOthers, others * PerOther));
    }

    public int Angry(Company maker, SoftwareType type)
    {
        if (_angry == null) { Count(); }
        int found;
        return _angry.TryGetValue(Who(maker) + ":" + type.Name, out found) ? found : 0;
    }

    public bool Raised(uint buyer, uint part)
    {
        return _raised.Contains(buyer + ":" + part);
    }

    // Written down with the deal, because the price can change afterwards
    public void Remember(uint buyer, uint part, PartTerms terms)
    {
        if (terms.Raise > 0.0) { _raised.Add(buyer + ":" + part); }
        else if (terms.Mode == CompanyPrices.Expensive) { _dear.Add(buyer + ":" + part); }
    }

    private class Use
    {
        public SoftwareProduct Buyer;
        public SoftwareProduct Part;
        public string Type;
    }

    private static int ByRelease(Use a, Use b)
    {
        int order = a.Buyer.Release.CompareTo(b.Buyer.Release);
        return order != 0 ? order : a.Buyer.ID.CompareTo(b.Buyer.ID);
    }

    // From the oldest product to the newest
    private void Count()
    {
        _used = new Dictionary<string, double>();
        _types = new Dictionary<string, HashSet<string>>();
        _angry = new Dictionary<string, int>();
        SDateTime now = SDateTime.Now();
        Company free = GameSettings.Instance.simulation.PublicDomain;
        List<SupplyLink> links = SupplyLedger.Instance.Links;
        List<Use> uses = new List<Use>();
        for (int i = 0; i < links.Count; i++)
        {
            Use use = new Use();
            use.Buyer = SupplyLedger.Find(links[i].BuyerID);
            use.Part = SupplyLedger.Find(links[i].PartID);
            use.Type = links[i].PartType;
            if (use.Buyer == null || use.Part == null || use.Buyer.DevCompany == null || use.Part.DevCompany == null) { continue; }
            if ((now - use.Buyer.Release).Year >= Years) { continue; }
            uses.Add(use);
        }
        uses.Sort(ByRelease);
        // Whose product each company used last, by type
        Dictionary<string, uint> last = new Dictionary<string, uint>();
        for (int i = 0; i < uses.Count; i++)
        {
            Use use = uses[i];
            uint b = Who(use.Buyer.DevCompany);
            uint m = Who(use.Part.DevCompany);
            string place = b + ":" + use.Type;
            uint before;
            if (last.TryGetValue(place, out before) && before != m) { _used.Remove(place + ":" + before); }
            last[place] = m;
            if (use.Part.DevCompany == free || b == m) { continue; }
            double used;
            _used.TryGetValue(place + ":" + m, out used);
            bool raised = Raised(use.Buyer.ID, use.Part.ID);
            double more = _dear.Contains(use.Buyer.ID + ":" + use.Part.ID) ? 0.0 : PerProduct;
            _used[place + ":" + m] = raised ? used * Anger : Math.Min(MostProducts, used + more);
            if ((now - use.Buyer.Release).Year >= OtherYears) { continue; }
            if (raised)
            {
                int n;
                string angry = m + ":" + use.Type;
                _angry.TryGetValue(angry, out n);
                _angry[angry] = n + 1;
            }
            string pair = b + ":" + m;
            HashSet<string> types;
            if (!_types.TryGetValue(pair, out types))
            {
                types = new HashSet<string>();
                _types[pair] = types;
            }
            types.Add(use.Type);
        }
    }

    // Only the price that is raised for old customers. A name that suffered allows less.
    public void Apply(PartTerms terms, int mode, bool component, int parts, double hold, double name, CompanyNames names)
    {
        terms.Raise = 0.0;
        if (mode != CompanyPrices.Raised || hold <= 0.0) { return; }
        double most = component ? RaiseUnit : RaiseShare / Math.Max(1, parts);
        terms.Raise = most * hold * Math.Min(1.0, name / Math.Max(0.01, names.ForNormal));
        if (component) { terms.Price += terms.Raise; }
        else { terms.Share += terms.Raise; }
    }

    public string Save()
    {
        StringBuilder text = new StringBuilder("SCHOLD1");
        foreach (string key in _raised) { text.Append('|').Append(key); }
        foreach (string key in _dear) { text.Append("|E").Append(key); }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        string[] all = text.Split('|');
        if (all[0] != "SCHOLD1") { return; }
        for (int i = 1; i < all.Length; i++)
        {
            if (all[i].StartsWith("E")) { _dear.Add(all[i].Substring(1)); }
            else if (all[i] != "") { _raised.Add(all[i]); }
        }
    }
}
