using System;
using System.Collections.Generic;

// How well companies know a maker of a certain type of product, from 0 (nobody) to 1.
// Counts for everyone in the same way: the player, their subsidiaries and all other companies.
public class CompanyNames
{
    // With at least this name a price is taken seriously. Cheap needs none.
    public double ForNormal = 0.25;
    public double ForExpensive = 0.6;
    public double ForExtortion = 0.85;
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

    // How far customers who were disappointed hurt a maker's name, by maker and type of product, from 0 to 1. Fades slowly.
    public Dictionary<string, double> Doubts = new Dictionary<string, double>();
    private const double DoubtFades = 0.02;   // a month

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
        return mode == CompanyPrices.Normal ? ForNormal : (mode == CompanyPrices.Extortion ? ForExtortion : ForExpensive);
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
        name = fans + (1.0 - fans) * Math.Min(MostCustomers, Customers(maker, type) * PerCustomer);
        double thanks;
        if (Goodwill.TryGetValue(type.Name, out thanks) && CompanyPrices.InGroup(maker)) { name += (1.0 - name) * thanks; }
        double doubt;
        if (Doubts.TryGetValue(key, out doubt)) { name *= 1.0 - doubt; }
        _names[key] = name;
        return name;
    }

    // Customers got less than they expected: this part of the fans goes, and this part of the name
    public void Fall(Company maker, SoftwareType type, double part)
    {
        if (part <= 0.0 || (Fixed >= 0.0 && CompanyPrices.InGroup(maker))) { return; }
        double wanted = Of(maker, type) * (1.0 - part);
        string key = maker.ID + ":" + type.Name;
        ChangeFans(maker, type, null, -part);
        _names.Remove(key);
        Doubts.Remove(key);
        double name = Of(maker, type);
        if (name > wanted && name > 0.0) { Doubts[key] = 1.0 - wanted / name; }
        _names.Remove(key);
    }

    // They got more than they expected, and tell others: this part of everybody who is not a fan yet becomes one
    public void Rise(Company maker, SoftwareCategory category, double part)
    {
        if (part <= 0.0 || (Fixed >= 0.0 && CompanyPrices.InGroup(maker))) { return; }
        string key = maker.ID + ":" + category.Parent.Name;
        ChangeFans(maker, category.Parent, category, part);
        double doubt;
        if (Doubts.TryGetValue(key, out doubt)) { Doubts[key] = doubt * (1.0 - Math.Min(1.0, 4.0 * part)); }
        _names.Remove(key);
    }

    // A name recovers with time, but slowly
    public void Fade()
    {
        List<string> keys = new List<string>(Doubts.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            double left = Doubts[keys[i]] * (1.0 - DoubtFades);
            if (left < 0.01) { Doubts.Remove(keys[i]); }
            else { Doubts[keys[i]] = left; }
        }
    }

    // Below 0: a part of the fans of every category of this type. Above 0: a part of those who could still become a fan of one category.
    private static void ChangeFans(Company maker, SoftwareType type, SoftwareCategory only, double part)
    {
        if (part > 0.0)
        {
            uint now;
            maker.GetSoftwarePop().TryGetValue(only, out now);
            double most = only.Popularity * (double)MarketSimulation.FanPopulation;
            int more = (int)Math.Max(0.0, part * (most - now));
            if (more > 0) { maker.AddFans(more, only); }
            return;
        }
        List<KeyValuePair<SoftwareCategory, uint>> fans = new List<KeyValuePair<SoftwareCategory, uint>>(maker.GetSoftwarePop());
        for (int i = 0; i < fans.Count; i++)
        {
            if (fans[i].Key == null || fans[i].Key.Parent != type) { continue; }
            int gone = (int)(-part * fans[i].Value);
            if (gone > 0) { maker.AddFans(-gone, fans[i].Key); }
        }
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
            // Ordered from the player, but never delivered
            if (!SupplyLedger.Instance.Orders.Inside(links[i], buyer, part)) { continue; }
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
