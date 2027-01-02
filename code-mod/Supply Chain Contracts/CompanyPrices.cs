using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// From this day on, a product has this price for companies that build on it
public class PriceChange
{
    public int Mode;
    public int Year;
    public int Month;
    public int Day;
    // How well known the maker was, or 1 when that was enough for this price
    public double Name = 1.0;
}

// What makers ask of other companies for building on a product. The player chooses in a window, other companies think for themselves. Projects keep the price of the day they started.
public class CompanyPrices
{
    public const int Normal = 0;
    public const int Cheap = 1;
    public const int Expensive = 2;
    public const int NotForSale = 3;
    // Well above Expensive
    public const int Extortion = 4;
    public const int Count = 5;

    // Only for testing: the choice for products where nothing was chosen
    public int Usual = Normal;
    // Only for testing: after this many months the group's products change to another price. 0 is never.
    public int LaterMonths = 0;
    public int Later = Normal;
    // Computer parts, in standard component prices
    public double CheapUnit = 0.15;
    public double ExpensiveUnit = 0.3;
    public double ExtortionUnit = 0.6;
    // Tools: times the usual share, and a little on top because poor tools usually ask nothing
    public double CheapShare = 0.5;
    public double ExpensiveShare = 1.5;
    public double ExpensiveExtra = 0.01;
    public double ExtortionShare = 2.0;
    public double ExtortionExtra = 0.02;

    // A low price takes away this much of the doubt about a company with a bad reputation
    public double CheapTrust = 0.5;

    private Dictionary<uint, List<PriceChange>> _changes = new Dictionary<uint, List<PriceChange>>();

    public static string Name(int mode)
    {
        if (mode == Cheap) { return "Cheap"; }
        if (mode == Expensive) { return "Expensive"; }
        if (mode == Extortion) { return "Extortion"; }
        return mode == NotForSale ? "Not for sale" : "Normal";
    }

    public static bool InGroup(Company company)
    {
        return company != null && (company == GameSettings.Instance.MyCompany || company.IsPlayerOwned(true));
    }

    // Something other companies build on, and yours to decide about
    public static bool CanSet(SoftwareProduct product)
    {
        return product != null && !product.IsMock && !product.InHouse && product.Type != null && InGroup(product.DevCompany) && (product.Type.Licensable()
            || BusinessCustomers.Buys(product));
    }

    public void Clear()
    {
        _changes.Clear();
    }

    public int Mode(SoftwareProduct product)
    {
        List<PriceChange> all;
        if (_changes.TryGetValue(product.ID, out all)) { return all[all.Count - 1].Mode; }
        return Usual != Normal && InGroup(product.DevCompany) ? Usual : Normal;
    }

    // The choice of that day. Companies decide at the end of the day, so a change on the same day counts.
    public int ModeOn(SoftwareProduct product, SDateTime when)
    {
        List<PriceChange> all;
        if (!_changes.TryGetValue(product.ID, out all)) { return Mode(product); }
        PriceChange then = On(all, when);
        return then == null ? Normal : then.Mode;
    }

    // How well known the maker was that day, or 1 when it was enough
    public double NameOn(SoftwareProduct product, SDateTime when)
    {
        List<PriceChange> all;
        if (!_changes.TryGetValue(product.ID, out all)) { return 1.0; }
        PriceChange then = On(all, when);
        return then == null ? 1.0 : then.Name;
    }

    private static PriceChange On(List<PriceChange> all, SDateTime when)
    {
        PriceChange found = null;
        for (int i = 0; i < all.Count; i++)
        {
            PriceChange c = all[i];
            bool later = c.Year != when.Year ? c.Year > when.Year : (c.Month != when.Month ? c.Month > when.Month : c.Day > when.Day);
            if (!later) { found = c; }
        }
        return found;
    }

    public void ChangeLater(int month, List<SoftwareProduct> all, CompanyNames names)
    {
        if (LaterMonths <= 0 || month < LaterMonths) { return; }
        Usual = Later;
        for (int i = 0; i < all.Count; i++) { if (CanSet(all[i])) { Set(all[i], Later, names.ForPrice(all[i], Later)); } }
    }

    // name: how well known the maker is, as far as it matters for the new price
    public void Set(SoftwareProduct product, int mode, double name)
    {
        if (Mode(product) != mode) { Write(product, mode, name); }
    }

    // For a project that has a number but is not out yet
    public void SetProject(uint id, int mode)
    {
        _changes.Remove(id);
        Write(id, mode, 1.0);
    }

    // Normal for a project nobody chose a price for
    public int OfProject(uint id)
    {
        List<PriceChange> all;
        return _changes.TryGetValue(id, out all) ? all[all.Count - 1].Mode : Normal;
    }

    // Once a day, before companies choose: a project keeps the price that the name allowed on the day it started
    // Whether any product has a price that was lowered because its maker was not known well enough
    public bool HasNames()
    {
        foreach (List<PriceChange> all in _changes.Values) { if (Math.Abs(all[all.Count - 1].Name - 1.0) > 0.001) { return true; } }
        return false;
    }

    public void SetName(SoftwareProduct product, double name)
    {
        List<PriceChange> all;
        double last = _changes.TryGetValue(product.ID, out all) ? all[all.Count - 1].Name : 1.0;
        if (Math.Abs(last - name) > 0.001) { Write(product, Mode(product), name); }
    }

    private void Write(SoftwareProduct product, int mode, double name)
    {
        Write(product.ID, mode, name);
    }

    private void Write(uint id, int mode, double name)
    {
        SDateTime now = SDateTime.Now();
        List<PriceChange> all;
        if (!_changes.TryGetValue(id, out all))
        {
            all = new List<PriceChange>();
            _changes[id] = all;
        }
        PriceChange last = all.Count == 0 ? null : all[all.Count - 1];
        if (last == null || last.Year != now.Year || last.Month != now.Month || last.Day != now.Day)
        {
            last = new PriceChange();
            all.Add(last);
        }
        last.Mode = mode;
        last.Name = name;
        last.Year = now.Year;
        last.Month = now.Month;
        last.Day = now.Day;
    }

    // Share of companies that deal with the player at this price
    public double Trust(Company maker, int mode)
    {
        if (GameSettings.IgnoreBusinessRep || maker == null || !maker.Player) { return 1.0; }
        double trust = PartChoice.Clamp(maker.BusinessReputation);
        return mode == Cheap ? trust + (1.0 - trust) * CheapTrust : trust;
    }

    // Nobody outside the group may start building on it
    public bool Blocked(SoftwareProduct offer, Company buyer)
    {
        return Mode(offer) == NotForSale && InGroup(offer.DevCompany) && !InGroup(buyer) && !Publishers.Free(offer, buyer);
    }

    // Who has no other option may still use a product that is not for sale, at the high price
    // A maker with too small a name is beaten down: it never gets more than its name allows
    public void Apply(PartTerms terms, int mode, bool component, int parts, double name, CompanyNames names)
    {
        double normal = component ? terms.Price : terms.Share;
        double cheap = component ? normal - CheapUnit : normal * CheapShare;
        double expensive = component ? normal + ExpensiveUnit : normal * ExpensiveShare + ExpensiveExtra / Math.Max(1, parts);
        double extortion = component ? normal + ExtortionUnit : normal * ExtortionShare + ExtortionExtra / Math.Max(1, parts);
        double paid = mode == Cheap ? cheap : (mode == Normal ? normal : (mode == Extortion ? extortion : expensive));
        if (name < names.ForNormal) { paid = Math.Min(paid, cheap + (normal - cheap) * name / names.ForNormal); }
        else if (name < names.ForExpensive) { paid = Math.Min(paid, normal + (expensive - normal) * (name - names.ForNormal) / (names.ForExpensive - names.ForNormal)); }
        if (component) { terms.Price = paid; }
        else { terms.Share = paid; }
    }

    public string Save()
    {
        StringBuilder text = new StringBuilder("SC1");
        foreach (KeyValuePair<uint, List<PriceChange>> p in _changes)
        {
            for (int i = 0; i < p.Value.Count; i++)
            {
                PriceChange c = p.Value[i];
                text.Append('|').Append(p.Key).Append(':').Append(c.Mode).Append(':').Append(c.Year).Append(':').Append(c.Month).Append(':').Append(c.Day)
                    .Append(':').Append((int)Math.Round(c.Name * 100.0));
            }
        }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        string[] all = text.Split('|');
        for (int i = 1; i < all.Length; i++)
        {
            string[] f = all[i].Split(':');
            uint id;
            PriceChange c = new PriceChange();
            if (f.Length < 5 || !uint.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) { continue; }
            if (!int.TryParse(f[1], out c.Mode) || !int.TryParse(f[2], out c.Year) || !int.TryParse(f[3], out c.Month) || !int.TryParse(f[4], out c.Day)) { continue; }
            int percent;
            if (f.Length > 5 && int.TryParse(f[5], out percent)) { c.Name = percent / 100.0; }
            if (!_changes.ContainsKey(id)) { _changes[id] = new List<PriceChange>(); }
            _changes[id].Add(c);
        }
    }
}
