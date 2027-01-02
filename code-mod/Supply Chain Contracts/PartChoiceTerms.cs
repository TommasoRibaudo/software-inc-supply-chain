using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// What a part costs, and what it is worth to the company that could build on it.
public partial class PartChoice
{
    // What a set of parts does to the quality of a product, compared with what was on sale at that time
    public double Change(Dictionary<string, SoftwareProduct> parts, Company buyer, SDateTime when)
    {
        if (_sim == null || parts.Count == 0) { return 0.0; }
        double gap = 0.0;
        foreach (KeyValuePair<string, SoftwareProduct> need in parts)
        {
            double sum = 0.0;
            int count = 0;
            foreach (SoftwareProduct offer in _sim.GetAllProducts(false))
            {
                if (offer != need.Value && (offer.Release > when || !OnOffer(offer, need.Key, buyer, when))) { continue; }
                sum += offer.RealQuality;
                count++;
            }
            if (count > 0) { gap += need.Value.RealQuality - sum / count; }
        }
        return Effect * (gap / parts.Count - UsualGap);
    }

    // Everything of this type a buyer could have licensed at that time
    private List<SoftwareProduct> OnSale(SoftwareProduct part, string type, Company buyer, SDateTime when)
    {
        List<SoftwareProduct> market = new List<SoftwareProduct>();
        foreach (SoftwareProduct offer in _sim.GetAllProducts(false))
        {
            if (offer == part || (offer.Release <= when && OnOffer(offer, type, buyer, when))) { market.Add(offer); }
        }
        return market;
    }

    // By how many years an offer would hold this project back
    private static int YearsBehind(SoftwareProduct offer, SimulatedCompany.ProductPrototype project)
    {
        int years = 0;
        for (int i = 0; i < project.Features.Length; i++)
        {
            SpecFeature group = project.Features[i] as SpecFeature;
            if (group == null || group.Dependencies == null || Array.IndexOf(group.Dependencies, offer.Type.Name) < 0) { continue; }
            TechLevel needed;
            TechLevel has;
            if (!project.Techs.TryGetValue(group.Spec, out needed) || needed == null || !offer.TechLevels.TryGetValue(group.Spec, out has) || has == null) { continue; }
            years = Math.Max(years, needed.Year - has.Year);
        }
        return years;
    }

    // What the maker asks of a buyer that has to pay. Many parts share the work, so each tool asks its part of the total.
    public PartTerms Terms(SoftwareProduct part, string type, Company buyer, SDateTime when, double standard, int parts)
    {
        return Terms(part, OnSale(part, type, buyer, when), buyer, standard, parts, Prices.ModeOn(part, when), Prices.NameOn(part, when), when);
    }

    // For a product that is already out: the market and the price of the day it was started, but no more than the maker's name allows today
    public PartTerms LateTerms(SoftwareProduct part, Company buyer, SDateTime when, double standard, int parts)
    {
        return Terms(part, OnSale(part, part.Type.Name, buyer, when), buyer, standard, parts, Prices.ModeOn(part, when), Names.ForPrice(part, Prices.ModeOn(part, when)), when);
    }

    // At today's name
    private PartTerms Terms(SoftwareProduct part, List<SoftwareProduct> market, Company buyer, double standard, int parts, int mode)
    {
        return Terms(part, market, buyer, standard, parts, mode, Names.ForPrice(part, mode), null);
    }

    // The lowest price another company asks for a computer part that could be used in place of this one. Free parts and much older ones do not count.
    // average: quality of everything on sale. when: null for today's prices. MaxValue when there is no such part.
    private double CheapestRival(SoftwareProduct part, List<SoftwareProduct> market, double average, int parts, SDateTime? when)
    {
        double lowest = double.MaxValue;
        for (int i = 0; i < market.Count; i++)
        {
            SoftwareProduct rival = market[i];
            if (rival == part || rival.DevCompany == null || InGroup(rival.DevCompany) || SupplyLedger.IsFree(rival) || MuchOlder(rival, part)) { continue; }
            int mode = when.HasValue ? Prices.ModeOn(rival, when.Value) : Prices.Mode(rival);
            PartTerms theirs = new PartTerms();
            theirs.Price = ByQuality(QualityOf(rival), average);
            Prices.Apply(theirs, mode, true, parts, when.HasValue ? Prices.NameOn(rival, when.Value) : Names.ForPrice(rival, mode), Names);
            lowest = Math.Min(lowest, theirs.Price);
        }
        return lowest;
    }

    // Further behind in technology than companies accept
    private bool MuchOlder(SoftwareProduct rival, SoftwareProduct part)
    {
        foreach (KeyValuePair<string, TechLevel> ours in part.TechLevels)
        {
            TechLevel theirs;
            if (ours.Value != null && rival.TechLevels.TryGetValue(ours.Key, out theirs) && theirs != null && theirs.Year < ours.Value.Year - LookBack) { return true; }
        }
        return false;
    }

    private static double Place(double quality, double average)
    {
        return Clamp(0.5 + (quality - average) / (2.0 * Reach));
    }

    // Normal price of a computer part, times the standard component
    private double ByQuality(double quality, double average)
    {
        double place = Place(quality, average);
        return PartTerms.LowPrice + PriceRise * place * place;
    }

    // Nobody else sells this type of product. Older versions of the same maker are no competition.
    private static bool OnlySeller(SoftwareProduct part, List<SoftwareProduct> market)
    {
        for (int i = 0; i < market.Count; i++) { if (market[i].DevCompany != part.DevCompany) { return false; } }
        return true;
    }

    private PartTerms Terms(SoftwareProduct part, List<SoftwareProduct> market, Company buyer, double standard, int parts, int mode, double name, SDateTime? when)
    {
        bool component = standard > 0.0;
        double sum = 0.0;
        for (int i = 0; i < market.Count; i++) { sum += QualityOf(market[i]); }
        double average = market.Count == 0 ? QualityOf(part) : sum / market.Count;
        double place = Place(QualityOf(part), average);
        // There is nothing to compare a tool without a rival with, so only its own quality counts
        if (!component && OnlySeller(part, market)) { place = Clamp(0.5 + QualityOf(part) / 2.0); }
        PartTerms terms = new PartTerms();
        if (component)
        {
            terms.Price = ByQuality(QualityOf(part), average);
            // The player really has to make these, so the normal price covers the components and a little more
            if (part.DevCompany == GameSettings.Instance.MyCompany) { terms.Price = Math.Max(terms.Price, PartOrders.MakingCost(part) * MinMargin / standard); }
        }
        else { terms.Share = TopShare * place * place / Math.Max(1, parts); }
        double usual = terms.Price;
        double usualShare = terms.Share;
        Prices.Apply(terms, mode, component, parts, name, Names);
        // Cheap for your own computer parts means no more than the cheapest rival asks, but always a little above the components
        if (MatchRivals && component && mode == CompanyPrices.Cheap && part.DevCompany == GameSettings.Instance.MyCompany)
        {
            terms.Price = Math.Max(PartOrders.MakingCost(part) * CheapMargin / standard, Math.Min(terms.Price, CheapestRival(part, market, average, parts, when)));
        }
        terms.Mode = mode;
        terms.Extra = component ? terms.Price - usual : 0.0;
        double paid = component ? terms.Price : terms.Share;
        terms.Over = paid <= 0.0 ? 0.0 : Clamp(1.0 - (component ? usual : usualShare) / paid);
        return terms;
    }

    private static bool IsBest(SoftwareProduct part, List<SoftwareProduct> offers)
    {
        for (int i = 0; i < offers.Count; i++)
        {
            if (offers[i].RealQuality > part.RealQuality) { return false; }
        }
        return true;
    }

    private static double Fee(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, SoftwareProduct offer)
    {
        if (offer.DevCompany == null || !Publishers.Pays(offer, ai)) { return 0.0; }
        return (double)offer.GetLicenseCost(ai.Player) * project.GetLicenseAmount() * Math.Max(1f, project.DevTimeLeft);
    }

    // What a company thinks it gains by building on this offer. error: how it misjudges the quality, from -1 to 1.
    private double Value(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, SoftwareProduct offer, PartTerms terms, double component, double sales,
        double error, HashSet<uint> known, double mostUsers)
    {
        Company owner = offer.DevCompany;
        double sense = GameVersions.BusinessSense(ai);
        // The standard component's share of the retail price
        double weight = component > 0.0 && project.Price > 0f ? component / project.Price : 0.0;
        double cost = PartTerms.MakingCost * weight;
        if (owner != null && Publishers.Pays(offer, ai)) { cost = component > 0.0 ? terms.Price * weight : terms.Share; }
        double quality = QualityOf(offer) + error * Misjudge * (1.0 - sense);
        // One part of many only does its share of the good
        double liking = 0.0;
        if (owner != null) { liking = Fit * (2.0 * Trait(ai.ID, owner.ID + 2u) - 1.0) + (known.Contains(owner.ID) ? Loyal : 0.0) + Habits.Feel * Habits.Of(ai,
            owner, offer.Type.Name); }
        // Budget companies hardly mind older technology when it is cheap
        liking -= YearBehind * YearsBehind(offer, project) * (terms.Mode == CompanyPrices.Cheap && OnBudget(ai) ? 1.0 - Focus : 1.0);
        if (component > 0.0 && Publishers.Pays(offer, ai)) { liking -= PriceFeel * terms.Extra; }
        // Nobody pays a high price to a company they have never heard of
        if (owner != null && Publishers.Pays(offer, ai)) { liking -= NameFeel * _crowd * Names.Short(offer, terms.Mode); }
        return sales * ((Worth * Taste(ai) * quality + liking + Fame * (1.0 - sense) * offer.Userbase / mostUsers) / project.Needs.Count - cost) - Fee(ai, project, offer);
    }

    // What a misjudgement of 1 adds to Value for this project: the only part of it that differs between two tries
    private double Sway(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, double sales)
    {
        return sales * Worth * Taste(ai) * Misjudge * (1.0 - GameVersions.BusinessSense(ai)) / project.Needs.Count;
    }

    // The same company always gets the same answer, so nothing has to be saved. From 0 to 1.
    public static double Trait(uint company, uint other)
    {
        unchecked
        {
            uint x = company * 2654435761u + other * 2246822519u + 374761393u;
            x = (x ^ (x >> 15)) * 2246822519u;
            x = (x ^ (x >> 13)) * 3266489917u;
            x = x ^ (x >> 16);
            return (x >> 8) / 16777216.0;
        }
    }

    // A third are budget makers, a third premium makers
    private double Taste(Company company)
    {
        double kind = Trait(company.ID, 0u);
        return kind < 1.0 / 3.0 ? 1.0 - Focus : (kind < 2.0 / 3.0 ? 1.0 : 1.0 + Focus);
    }

    // Makers whose products of this type a company has used before. One company in three cares.
    private HashSet<uint> OldSuppliers(Company company, string type)
    {
        HashSet<uint> makers = new HashSet<uint>();
        if (Loyal <= 0.0 || Trait(company.ID, 1u) >= 1.0 / 3.0) { return makers; }
        for (int i = 0; i < company.Products.Count; i++)
        {
            foreach (ValueTuple<SoftwareProduct, float> tool in company.Products[i].GetTools())
            {
                if (tool.Item1 != null && tool.Item1.Type != null && tool.Item1.Type.Name == type && tool.Item1.DevCompany != null) { makers.Add(tool.Item1.DevCompany.ID); }
            }
        }
        return makers;
    }

    public double SalesForecast(SimulatedCompany ai, SoftwareType type, SDateTime now)
    {
        if (_all != null) { return ExpectedSales(ai, type, now); }
        _all = new List<SoftwareProduct>(_sim.GetAllProducts(false));
        _typicalSales.Clear();
        double sales = ExpectedSales(ai, type, now);
        _all = null;
        return sales;
    }

    // From the company's own earlier products of this type, or else what is usual in the market
    private double ExpectedSales(SimulatedCompany ai, SoftwareType type, SDateTime now)
    {
        double own = Median(ai.Products, type, now);
        if (own > 0.0) { return own; }
        double typical;
        if (!_typicalSales.TryGetValue(type, out typical))
        {
            typical = Median(_all, type, now);
            _typicalSales[type] = typical;
        }
        return typical;
    }

    // Products of one to eleven years old: younger ones are still selling
    private static double Median(List<SoftwareProduct> products, SoftwareType type, SDateTime now)
    {
        List<double> sums = new List<double>();
        for (int i = 0; i < products.Count; i++)
        {
            SoftwareProduct product = products[i];
            if (product.Type != type || product.InHouse || (product.Sum <= 0.0 && SupplyLedger.IsFree(product)) || product.OpenSource) { continue; }
            int age = (now - product.Release).Year;
            if (age >= 1 && age <= 10) { sums.Add(product.Sum); }
        }
        if (sums.Count == 0) { return 0.0; }
        sums.Sort();
        return sums[sums.Count / 2];
    }
}
