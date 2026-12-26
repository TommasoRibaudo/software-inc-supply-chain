using System;
using System.Collections.Generic;

// How well companies know a maker of a certain type of product, from 0 (nobody) to 1.
// Counts for everyone in the same way: the player, their subsidiaries and all other companies.
public class CompanyNames
{
    // With at least this name a price is taken seriously. Cheap needs none.
    public double ForNormal = 0.25;
    public double ForExpensive = 0.6;
    // Fans of other types of products count for this much
    public double Elsewhere = 0.5;
    // What each product that other companies built with theirs adds, and the most it can add
    public double PerCustomer = 0.06;
    public double MostCustomers = 0.5;
    // Only for testing: whether a maker with too small a name gets less than it asks. Companies that hesitate to buy from it are the real limit.
    public bool Haggle = false;
    // Only for testing: the name of the player's group. Below 0 it is the real one.
    public double Fixed = -1.0;

    // What the player's name gains by paying for open source projects, by type of product, from 0 to 1
    public Dictionary<string, double> Goodwill = new Dictionary<string, double>();

    private const int Years = 5;
    private Dictionary<string, int> _customers = null;
    private Dictionary<string, double> _names = new Dictionary<string, double>();

    // Once a day is often enough
    public void Forget()
    {
        _customers = null;
        _names.Clear();
    }

    public double Needed(int mode)
    {
        if (mode == CompanyPrices.Cheap) { return 0.0; }
        return mode == CompanyPrices.Normal || mode == CompanyPrices.Raised ? ForNormal : ForExpensive;
    }

    // How far the name falls short of the price
    public double Short(SoftwareProduct part, int mode)
    {
        return part.DevCompany == null ? 0.0 : Math.Max(0.0, Needed(mode) - Of(part.DevCompany, part.Type));
    }

    public double Of(Company maker, SoftwareType type)
    {
        if (Fixed >= 0.0 && CompanyPrices.InGroup(maker)) { return Fixed; }
        string key = maker.ID + ":" + type.Name;
        double name;
        if (_names.TryGetValue(key, out name)) { return name; }
        double fans = 0.0;
        foreach (KeyValuePair<SoftwareCategory, float> known in maker.GetSoftwareRep())
        {
            if (known.Key == null) { continue; }
            fans = Math.Max(fans, known.Key.Parent == type ? known.Value : known.Value * Elsewhere);
        }
        fans = PartChoice.Clamp(fans);
        // Who paid a raised price warns the others instead of recommending the maker
        int angry = SupplyLedger.Instance.Choice.Habits.Angry(maker, type);
        name = fans + (1.0 - fans) * Math.Min(MostCustomers, Math.Max(0, Customers(maker, type) - angry) * PerCustomer);
        name *= 1.0 - Math.Min(MostCustomers, angry * PerCustomer);
        double thanks;
        if (Goodwill.TryGetValue(type.Name, out thanks) && CompanyPrices.InGroup(maker)) { name += (1.0 - name) * thanks; }
        _names[key] = name;
        return name;
    }

    // Products of other companies from the last years with a part of this maker inside
    public int Customers(Company maker, SoftwareType type)
    {
        if (_customers == null) { Count(); }
        int found;
        return _customers.TryGetValue(maker.ID + ":" + type.Name, out found) ? found : 0;
    }

    private void Count()
    {
        _customers = new Dictionary<string, int>();
        SDateTime now = SDateTime.Now();
        List<SupplyLink> links = SupplyLedger.Instance.Links;
        HashSet<string> seen = new HashSet<string>();
        for (int i = 0; i < links.Count; i++)
        {
            SoftwareProduct buyer = SupplyLedger.Find(links[i].BuyerID);
            SoftwareProduct part = SupplyLedger.Find(links[i].PartID);
            if (buyer == null || part == null || part.DevCompany == null || buyer.DevCompany == null) { continue; }
            if ((now - buyer.Release).Year >= Years || !part.HasToPay(buyer.DevCompany)) { continue; }
            string key = part.DevCompany.ID + ":" + links[i].PartType;
            if (!seen.Add(key + ":" + links[i].BuyerID)) { continue; }
            int n;
            _customers.TryGetValue(key, out n);
            _customers[key] = n + 1;
        }
    }

    // The name as far as it matters for this price, in steps of 5%. 1 when it is enough.
    public double ForPrice(SoftwareProduct part, int mode)
    {
        if (!Haggle || part.DevCompany == null || Short(part, mode) <= 0.0) { return 1.0; }
        return Math.Round(Of(part.DevCompany, part.Type) * 20.0) / 20.0;
    }

    public string Label(double name)
    {
        return name < ForNormal ? "Unknown" : (name < ForExpensive ? "Known" : "Famous");
    }
}
