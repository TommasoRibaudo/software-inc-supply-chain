using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The same choice made for the player's side: distribution platforms and project leaders.
public partial class PartChoice
{
    // Whether this buyer could license any product of this type today
    public bool AnyOnSale(string type, Company buyer, SDateTime now)
    {
        foreach (SoftwareProduct offer in GameSettings.Instance.simulation.GetAllProducts(false)) { if (OnOffer(offer, type, buyer, now)) { return true; } }
        return false;
    }

    // A tool for the distribution platform of another company. The same trade-off as for its products, but there is no project to look at. null when nobody sells one.
    public SoftwareProduct PickForPlatform(SimulatedCompany ai, string type, SDateTime now, int parts)
    {
        MarketSimulation sim = GameSettings.Instance.simulation;
        List<SoftwareProduct> market = new List<SoftwareProduct>();
        double mostUsers = 1.0;
        foreach (SoftwareProduct offer in sim.GetAllProducts(false))
        {
            if (!OnOffer(offer, type, ai, now)) { continue; }
            market.Add(offer);
            mostUsers = Math.Max(mostUsers, offer.Userbase);
        }
        HashSet<uint> known = OldSuppliers(ai, type);
        double sense = GameVersions.BusinessSense(ai);
        SoftwareProduct best = null;
        _crowd = Crowd(market, null);
        double most = double.MinValue;
        for (int i = 0; i < market.Count; i++)
        {
            SoftwareProduct offer = market[i];
            Company owner = offer.DevCompany;
            if (Prices.Blocked(offer, ai)) { continue; }
            if (market.Count > 1 && owner != null && owner.Player && !ai.IsPlayerOwned(true) && sim.Random.NextDouble() >= Prices.Trust(owner, Prices.Mode(offer))) { continue; }
            bool pays = owner != null && Publishers.Pays(offer, ai);
            PartTerms terms = Terms(offer, market, ai, 0.0, parts, Prices.Mode(offer));
            double liking = 0.0;
            if (owner != null) { liking = Fit * (2.0 * Trait(ai.ID, owner.ID + 2u) - 1.0) + (known.Contains(owner.ID) ? Loyal : 0.0) + Habits.Feel * Habits.Of(ai, owner, type); }
            if (pays) { liking -= NameFeel * _crowd * Names.Short(offer, terms.Mode); }
            double quality = offer.RealQuality + (sim.Random.NextDouble() - sim.Random.NextDouble()) * Misjudge * (1.0 - sense);
            double value = (Worth * Taste(ai) * quality + liking + Fame * (1.0 - sense) * offer.Userbase / mostUsers) / parts - (pays ? terms.Share : 0.0);
            if (value > most)
            {
                most = value;
                best = offer;
            }
        }
        return best;
    }

    // For a product that a leader designed for the player. Same trade-off as for other companies: what quality is worth against what it costs.
    // skill: from 0 to 1, how well the leader judges quality
    public void PickForPlayer(DesignDocument design, int supply, double skill)
    {
        if (design.Needs == null || design.Needs.Count == 0) { return; }
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        List<SoftwareProduct> all = new List<SoftwareProduct>(_sim.GetAllProducts(false));
        double sales = Median(player.Products, design.Type, now);
        if (sales <= 0.0) { sales = Median(all, design.Type, now); }
        List<string> types = new List<string>(design.Needs.Keys);
        for (int i = 0; i < types.Count; i++)
        {
            SoftwareProduct current = design.Needs[types[i]];
            if (current == null) { continue; }
            double component = SupplyLedger.PartPrice(design.SWCategory, types[i]);
            List<SoftwareProduct> market = OnSale(current, types[i], player, now);
            SoftwareProduct ours = null;
            for (int j = 0; j < all.Count; j++)
            {
                if ((ours == null || all[j].RealQuality > ours.RealQuality) && IsOurs(all[j], types[i], player, now) && FitsDesign(all[j], types[i], design)) { ours = all[j]; }
            }
            SoftwareProduct best = current;
            if (supply != SubsidiarySupply.Free && ours != null && supply == SubsidiarySupply.Only) { best = ours; }
            else
            {
                double most = double.MinValue;
                for (int j = 0; j < market.Count; j++)
                {
                    SoftwareProduct offer = market[j];
                    if (offer != current && !FitsDesign(offer, types[i], design)) { continue; }
                    // Preferring ours: only for something clearly better
                    if (supply == SubsidiarySupply.Prefer && ours != null && offer != ours && offer.RealQuality < ours.RealQuality + Better) { continue; }
                    double cost = 0.0;
                    double fee = 0.0;
                    if (offer.HasToPay(player))
                    {
                        PartTerms terms = Terms(offer, types[i], player, now, component, types.Count);
                        cost = component > 0.0 ? (design.Price > 0f ? terms.Price * component / design.Price : 0.0) : terms.Share;
                        fee = (double)offer.GetLicenseCost(true) * Math.Max(1f, design.DevTime);
                    }
                    else if (component > 0.0 && design.Price > 0f) { cost = PartTerms.MakingCost * component / design.Price; }
                    if (offer != current && fee > player.Money * MaxFeeShare / types.Count) { continue; }
                    double quality = offer.RealQuality + (_sim.Random.NextDouble() - _sim.Random.NextDouble()) * Misjudge * (1.0 - skill);
                    double value = sales * (Worth * quality / types.Count - cost) - fee;
                    // Nobody knows what such a product sells: just take the better one
                    if (sales <= 0.0) { value = quality; }
                    if (value > most)
                    {
                        most = value;
                        best = offer;
                    }
                }
            }
            if (best == current) { continue; }
            // Licences are only paid from development on, and development takes them over from the design
            if (design.Tools != null && design.Tools.Remove(current) && !design.Tools.Contains(best)) { design.Tools.Add(best); }
            design.Needs[types[i]] = best;
            Debug.Log("Supply Chain Contracts: leader takes " + best.Name + " in place of " + current.Name + " for " + design.SoftwareName);
        }
    }

    private static bool FitsDesign(SoftwareProduct offer, string type, DesignDocument design)
    {
        for (int i = 0; i < design.Features.Length; i++)
        {
            SpecFeature group = design.Features[i].Feature as SpecFeature;
            if (group == null || group.Dependencies == null || Array.IndexOf(group.Dependencies, type) < 0) { continue; }
            TechLevel needed;
            TechLevel has;
            if (!design.TechLevels.TryGetValue(group.Spec, out needed) || needed == null) { continue; }
            if (!offer.TechLevels.TryGetValue(group.Spec, out has) || has == null || has.Year < needed.Year) { return false; }
        }
        return true;
    }
}
