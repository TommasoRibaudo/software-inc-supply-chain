using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// How other companies set their own prices, and the forecast that "Price for companies" shows the player.
public partial class PartChoice
{
    // Other companies look at the market when a product is new and once a year after that, with the same forecast the player sees
    private void ThinkAboutPrices(SDateTime now)
    {
        HashSet<string> wanted = new HashSet<string>();
        List<SimulatedCompany.ProductPrototype> running = Running();
        for (int i = 0; i < running.Count; i++) { foreach (string type in running[i].Needs.Keys) { wanted.Add(type); } }
        List<SoftwareProduct> all = new List<SoftwareProduct>(_sim.GetAllProducts(false));
        int left = ThoughtsADay;
        for (int i = 0; i < all.Count && left > 0; i++)
        {
            SoftwareProduct part = all[i];
            SimulatedCompany maker = part.DevCompany as SimulatedCompany;
            if (maker == null || maker.Bankrupt || part.IsMock || part.InHouse || part.Type == null) { continue; }
            // The cheap questions first: most products were thought about less than a year ago
            SDateTime last;
            if (_thought.TryGetValue(part.ID, out last) && SDateTime.GetMonths(last, now) < 12f) { continue; }
            if ((now - part.Release).Year >= MaxAge) { continue; }
            if ((!wanted.Contains(part.Type.Name) && !BusinessCustomers.Buys(part)) || InGroup(maker)) { continue; }
            _thought[part.ID] = now;
            left--;
            int mode = BestPrice(maker, part);
            _aiModes[mode]++;
            Prices.Set(part, mode, Names.ForPrice(part, mode));
            // Older versions get the same price, or the maker would compete with itself
            for (int j = 0; j < all.Count; j++)
            {
                if (!SameLine(all[j], part) || (now - all[j].Release).Year >= MaxAge) { continue; }
                _thought[all[j].ID] = now;
                Prices.Set(all[j], mode, Names.ForPrice(all[j], mode));
            }
        }
        _all = null;
        _typicalSales.Clear();
    }

    // From 0 (one maker owns the market) to 1. also: a maker that is not in the list, or null.
    public double Crowd(List<SoftwareProduct> offers, Company also)
    {
        if (Crowded <= 0.0) { return 1.0; }
        HashSet<uint> makers = new HashSet<uint>();
        if (also != null) { makers.Add(Hold.Who(also)); }
        for (int i = 0; i < offers.Count; i++) { if (offers[i].DevCompany != null) { makers.Add(Hold.Who(offers[i].DevCompany)); } }
        return Clamp((makers.Count - 1) / Crowded);
    }

    // Another version of the same thing by the same maker
    private static bool SameLine(SoftwareProduct a, SoftwareProduct b)
    {
        return a != b && !a.IsMock && !a.InHouse && a.DevCompany == b.DevCompany && a.Type == b.Type && a.Category == b.Category;
    }

    private void RememberNames(SDateTime now)
    {
        // Names only change a price when makers haggle. Without that every name is "enough", and there is nothing to write down.
        if (!Names.Haggle && !Prices.HasNames()) { return; }
        List<SoftwareProduct> all = new List<SoftwareProduct>(_sim.GetAllProducts(false));
        for (int i = 0; i < all.Count; i++)
        {
            SoftwareProduct part = all[i];
            if (part.IsMock || part.InHouse || part.Type == null || part.DevCompany == null || SupplyLedger.IsFree(part) || !part.Type.Licensable()
                || (now - part.Release).Year >= MaxAge) { continue; }
            Prices.SetName(part, Names.ForPrice(part, Prices.Mode(part)));
        }
    }

    private int BestPrice(SimulatedCompany maker, SoftwareProduct part)
    {
        Forecast f = Ask(part);
        int mode = BestPrice(maker, part, f);
        if (!SupplyLedger.Instance.Court.Watched(maker, part.Type.Name)) { Record(f, mode); }
        return mode;
    }

    private int BestPrice(SimulatedCompany maker, SoftwareProduct part, Forecast f)
    {
        bool business = false;
        if (f.Business != null)
        {
            for (int m = 0; m < CompanyPrices.Count; m++)
            {
                f.Income[m] += f.Business.Income[m];
                if (f.Business.Income[m] > 0.0) { business = true; }
            }
            f.Makers.UnionWith(f.Business.Makers);
        }
        // Only for testing
        if (!Raises) { f.Income[CompanyPrices.Extortion] = 0.0; }
        // After a lawsuit it has to behave for some years
        if (SupplyLedger.Instance.Court.Watched(maker, part.Type.Name)) { f.Income[CompanyPrices.Extortion] = f.Income[CompanyPrices.Expensive] = 0.0; }
        double doubt = 0.4 * (1.0 - GameVersions.BusinessSense(maker));
        int best = -1;
        double most = 0.0;
        for (int mode = 0; mode < CompanyPrices.Count; mode++)
        {
            double income = f.Income[mode] * (1.0 + doubt * (2.0 * Trait(part.ID, maker.ID + (uint)mode) - 1.0));
            if (income > most)
            {
                most = income;
                best = mode;
            }
        }
        // Whoever is alone needs no crowd of customers to know that they have no choice
        if (best >= 0 && (f.Projects >= 3 || (f.Projects > 0 && f.Makers.Count == 0)))
        {
            if (!SupplyLedger.Instance.Copies.IsNewCopy(part, SDateTime.Now())) { return best; }
            // A copy still has to win its customers: it goes cheaper when that brings clearly more of them and costs at most half the income
            int low = best;
            if (best == CompanyPrices.Extortion && Wins(f, CompanyPrices.Expensive, best, low)) { low = CompanyPrices.Expensive; }
            if ((best == CompanyPrices.Expensive || best == CompanyPrices.Extortion) && Wins(f, CompanyPrices.Normal, best, low)) { low = CompanyPrices.Normal; }
            if (best != CompanyPrices.Cheap && Wins(f, CompanyPrices.Cheap, best, low)) { low = CompanyPrices.Cheap; }
            if (low != best) { _undercut++; }
            return low;
        }
        if (best >= 0 && business) { return best; }
        // Too little to go by: what the company's name allows
        if (f.Name < Names.ForNormal) { return CompanyPrices.Cheap; }
        return CompanyPrices.Normal;
    }

    private static bool Wins(Forecast f, int mode, int best, int now)
    {
        return f.Income[mode] >= 0.5 * f.Income[best] && f.Picks[mode] > 1.1 * f.Picks[now] && f.Picks[mode] >= f.Picks[now] + 0.5;
    }

    // Asks every project that started recently whether it would have picked this product, for each price
    public Forecast Ask(SoftwareProduct part)
    {
        const int Tries = 20;
        SDateTime now = SDateTime.Now();
        string type = part.Type.Name;
        Forecast f = new Forecast();
        f.Picks = new double[CompanyPrices.Count];
        f.Deals = new double[CompanyPrices.Count];
        f.Income = new double[CompanyPrices.Count];
        f.Low = new double[] { double.MaxValue, double.MaxValue, double.MaxValue, 0.0, double.MaxValue };
        f.High = new double[CompanyPrices.Count];
        f.RivalLow = double.MaxValue;
        f.AskLow = new double[] { double.MaxValue, double.MaxValue, double.MaxValue, 0.0, double.MaxValue };
        f.AskHigh = new double[CompanyPrices.Count];
        f.RivalFeeLow = double.MaxValue;
        f.Fee = part.GetLicenseCost(false);
        f.Name = Names.Of(part.DevCompany, part.Type);
        f.Trust = new double[CompanyPrices.Count];
        for (int m = 0; m < CompanyPrices.Count; m++) { f.Trust[m] = Prices.Trust(part.DevCompany, m); }
        _all = new List<SoftwareProduct>(_sim.GetAllProducts(false));
        _typicalSales.Clear();
        HashSet<uint> rivals = new HashSet<uint>();
        // Every project below chooses among products of this type only
        List<SoftwareProduct> typed = new List<SoftwareProduct>();
        for (int i = 0; i < _all.Count; i++) { if (_all[i] == part || (_all[i].Type != null && _all[i].Type.Name == type)) { typed.Add(_all[i]); } }
        foreach (Company company in _sim.GetAllCompanies())
        {
            SimulatedCompany ai = company as SimulatedCompany;
            if (ai == null || ai.Bankrupt || InGroup(ai)) { continue; }
            for (int r = 0; r < ai.Releases.Count; r++)
            {
                SimulatedCompany.ProductPrototype project = ai.Releases[r];
                SoftwareProduct used;
                if (project.Final != null || project.Needs == null || !project.Needs.TryGetValue(type, out used) || used == null) { continue; }
                // Older projects chose from another market, and for older technology
                if (SDateTime.GetMonths(project.DevStart, now) > AskMonths) { continue; }
                Dictionary<string, TechLevel> techs = project.Techs;
                Dictionary<string, TechLevel> first;
                if (_needed.TryGetValue(project, out first)) { project.Techs = first; }
                List<SoftwareProduct> market = new List<SoftwareProduct>();
                List<SoftwareProduct> offers = new List<SoftwareProduct>();
                for (int i = 0; i < typed.Count; i++)
                {
                    SoftwareProduct other = typed[i];
                    if (other != part && !OnOffer(other, type, ai, now)) { continue; }
                    market.Add(other);
                    // Other companies set one price for all their versions. The player sets them one by one.
                    bool sameLine = SameLine(other, part) && !InGroup(part.DevCompany);
                    if (other != part && !sameLine && !Prices.Blocked(other, ai) && Usable(other, type, project)) { offers.Add(other); }
                }
                f.Projects++;
                int parts = project.Needs.Count;
                double standard = SupplyLedger.PartPrice(project.Category, type);
                bool component = standard > 0.0;
                if (component) { f.PerUnit = true; }
                // The terms of an offer are the same in every try
                PartTerms[] terms = new PartTerms[offers.Count];
                for (int i = 0; i < offers.Count; i++) { terms[i] = Terms(offers[i], market, ai, standard, parts, Prices.Mode(offers[i])); }
                for (int i = 0; i < offers.Count; i++)
                {
                    if (InGroup(offers[i].DevCompany) || offers[i].DevCompany == part.DevCompany) { continue; }
                    PartTerms theirs = terms[i];
                    bool free = SupplyLedger.IsFree(offers[i]);
                    double ask = free ? 0.0 : (component ? theirs.Price * standard : theirs.Share);
                    if (free) { f.FreeRival = offers[i]; }
                    f.RivalFeeLow = Math.Min(f.RivalFeeLow, free ? 0.0 : offers[i].GetLicenseCost(false));
                    rivals.Add(offers[i].ID);
                    if (offers[i].DevCompany != null) { f.Makers.Add(Hold.Who(offers[i].DevCompany)); }
                    f.RivalLow = Math.Min(f.RivalLow, ask);
                    f.RivalHigh = Math.Max(f.RivalHigh, ask);
                }
                bool usable = OnOffer(part, type, ai, now) && Usable(part, type, project);
                if (!usable) { f.TooOld++; }
                double sales = ExpectedSales(ai, project.Type, now);
                HashSet<uint> known = OldSuppliers(ai, type);
                double mostUsers = Math.Max(1.0, part.Userbase);
                for (int i = 0; i < offers.Count; i++) { mostUsers = Math.Max(mostUsers, offers[i].Userbase); }
                _crowd = Crowd(offers, part.DevCompany);
                // What the others are worth to this company, once per try
                // A try only changes how the quality is misjudged, so the rest of the value is worked out once
                double sway = Sway(ai, project, sales);
                double[] best = new double[Tries];
                for (int t = 0; t < Tries; t++) { best[t] = double.MinValue; }
                for (int i = 0; i < offers.Count; i++)
                {
                    double plain = Value(ai, project, offers[i], terms[i], standard, sales, 0.0, known, mostUsers);
                    for (int t = 0; t < Tries; t++)
                    {
                        double error = Trait(ai.ID + 7919u * (uint)t, offers[i].ID) - Trait(ai.ID + 7919u * (uint)t, offers[i].ID + 1000003u);
                        best[t] = Math.Max(best[t], plain + sway * error);
                    }
                }
                for (int mode = 0; mode < CompanyPrices.Count; mode++)
                {
                    if (mode == CompanyPrices.NotForSale) { continue; }
                    PartTerms ours = Terms(part, market, ai, standard, parts, mode);
                    double pay = component ? ours.Price * standard : ours.Share;
                    f.Low[mode] = Math.Min(f.Low[mode], pay);
                    f.High[mode] = Math.Max(f.High[mode], pay);
                    PartTerms full = Terms(part, market, ai, standard, parts, mode, 1.0, null);
                    double asked = component ? full.Price * standard : full.Share;
                    f.AskLow[mode] = Math.Min(f.AskLow[mode], asked);
                    f.AskHigh[mode] = Math.Max(f.AskHigh[mode], asked);
                    if (!usable) { continue; }
                    int wins = 0;
                    double mine = Value(ai, project, part, ours, standard, sales, 0.0, known, mostUsers);
                    for (int t = 0; t < Tries; t++)
                    {
                        double error = Trait(ai.ID + 7919u * (uint)t, part.ID) - Trait(ai.ID + 7919u * (uint)t, part.ID + 1000003u);
                        if (mine + sway * error > best[t]) { wins++; }
                    }
                    double chance = (double)wins / Tries;
                    f.Picks[mode] += chance;
                    // Without another option they deal with anyone
                    if (offers.Count > 0) { chance *= f.Trust[mode]; }
                    f.Deals[mode] += chance;
                    // Computer parts have to be made
                    double left = component && part.DevCompany == GameSettings.Instance.MyCompany ? PartOrders.Keeps(part, pay, PartOrders.MakingCost(part)) : (component
                        ? pay - PartTerms.MakingCost * standard : pay);
                    if (component) { f.Income[mode] += project.Price > 0f ? chance * sales / project.Price * left : 0.0; }
                    else { f.Income[mode] += chance * sales * pay; }
                }
                project.Techs = techs;
            }
        }
        f.Rivals = rivals.Count;
        f.Business = SupplyLedger.Instance.Businesses.Ask(part, _all, now);
        _all = null;
        return f;
    }
}
