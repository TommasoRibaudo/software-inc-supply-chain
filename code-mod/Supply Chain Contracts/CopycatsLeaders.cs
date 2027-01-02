using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Leaders defend their markets, and companies that lost one try to win it back.
public partial class Copycats
{
    // A copy that comes out when nobody buys the original any more is late. Some companies then cut the time, and the product is worse for it.
    private void Hurry(MarketSimulation sim, SDateTime now, SimulatedCompany ai, CopyPlan plan, SimulatedCompany.ProductPrototype project)
    {
        if (Rush <= 0.0 || project.IsInDeal()) { return; }
        SoftwareProduct original = Newest(sim, Key(plan.LeaderID, plan.Type));
        if (original == null) { return; }
        int months = (int)SDateTime.GetMonths(now, project.ReleaseDate);
        int cut = months - (int)Math.Ceiling(months * RushedTime);
        if (cut < 3) { return; }
        double left = SellsFor - (SDateTime.GetMonths(original.Release, now) + months) / 12.0;
        double gained = Math.Max(0.0, left + cut / 12.0) - Math.Max(0.0, left);
        // With more than two years left there is no reason to
        if (left > 2.0 || gained <= 0.0 || sim.Random.NextDouble() > Rush * Math.Min(1.0, gained * 2.0)) { return; }
        int end = MonthOf(project.ReleaseDate) - cut;
        SDateTime date = project.ReleaseDate;
        project.ReleaseDate = new SDateTime(date.Minute, date.Hour, date.Day, end % 12, end / 12);
        project.DevTimeLeft = Math.Max(0f, project.DevTimeLeft - cut);
        project.SetQuality(project.CodeProgress, project.ArtProgress, project.CodeQuality * RushedQuality, project.ArtQuality * RushedQuality, false);
        _rushed++;
        Debug.Log("Supply Chain Contracts: rushed " + plan.Type + " by " + ai.ID + ", " + cut + " months of " + months);
    }

    // A copy that is still after customers
    public bool IsNewCopy(SoftwareProduct part, SDateTime now)
    {
        int started;
        if (!On || part.DevCompany == null || !_copied.TryGetValue(Key(part.DevCompany.ID, part.Type.Name), out started)) { return false; }
        return MonthOf(part.Release) >= started && MonthOf(now) - MonthOf(part.Release) < NewFor;
    }

    // A company that sees somebody copy it makes a new version, when it has the money and the room. Its next project is then not something else.
    private void Defend(MarketSimulation sim, SDateTime now, CopyPlan copy)
    {
        SimulatedCompany ai = Get(sim, copy.LeaderID);
        if (!Answers || ai == null || ai.Bankrupt || !ai.Autonomous || ai.IsPlayerOwned(true) || ai.IsSubsidiary()) { return; }
        if (_normal <= 0.0 || ai.Money < Capital * _normal || Busy(ai) || Working(ai, copy.Type) != null || !HasRoom(ai, now)) { return; }
        SoftwareProduct own = Newest(sim, Key(ai.ID, copy.Type));
        if (own == null || SDateTime.GetMonths(own.Release, now) < 12f || sim.Random.NextDouble() > GameVersions.BusinessSense(ai)) { return; }
        CopyPlan plan = new CopyPlan();
        plan.CompanyID = plan.LeaderID = ai.ID;
        plan.Type = copy.Type;
        plan.Category = own.Category.Name;
        plan.Decided = MonthOf(now);
        plan.Answer = true;
        _plans.Add(plan);
    }

    // Share of a business market by maker
    private static Dictionary<uint, double> Shares(BusinessMarket market)
    {
        Dictionary<uint, double> shares = new Dictionary<uint, double>();
        for (int i = 0; i < market.Customers.Count; i++)
        {
            BusinessCustomer customer = market.Customers[i];
            if (customer.Product == 0u) { continue; }
            double sum;
            shares.TryGetValue(customer.Maker, out sum);
            shares[customer.Maker] = sum + SupplyLedger.Instance.Businesses.Weight(market, customer);
        }
        return shares;
    }

    // Leaders bring out a new version before the old one is outdated, and who lost a market may try to win it back. Both only with the money, the room and the sense for it.
    private void WatchBusinesses(MarketSimulation sim, SDateTime now, int month)
    {
        BusinessCustomers businesses = SupplyLedger.Instance.Businesses;
        if (!businesses.On) { return; }
        for (int i = 0; i < businesses.Markets.Count; i++)
        {
            BusinessMarket market = businesses.Markets[i];
            Dictionary<uint, double> shares = Shares(market);
            foreach (KeyValuePair<uint, double> s in shares)
            {
                string key = s.Key + "|" + market.Type + "|" + market.Category;
                FormerLead lead;
                if (!_led.TryGetValue(key, out lead))
                {
                    if (s.Value < Led) { continue; }
                    _led[key] = lead = new FormerLead();
                }
                lead.Most = Math.Max(lead.Most, s.Value);
                // Back on top: the next fall counts anew
                if (s.Value >= Led) { lead.Times = 0; }
                if (s.Value >= Leads && Defence > 0.0) { Start(sim, now, market, s.Key, DefendAfter, Defence, false); }
            }
            if (Comeback <= 0.0) { continue; }
            foreach (KeyValuePair<string, FormerLead> l in _led)
            {
                string[] f = l.Key.Split('|');
                if (f[1] != market.Type || f[2] != market.Category || l.Value.Times >= MostReturns) { continue; }
                uint maker = Num.U(f[0]);
                double share;
                shares.TryGetValue(maker, out share);
                if (share >= Lost || (l.Value.Times > 0 && month - l.Value.Tried < TryAgain)) { continue; }
                if (!Start(sim, now, market, maker, 12.0, Comeback, true)) { continue; }
                l.Value.Times++;
                l.Value.Tried = month;
            }
        }
    }

    // months: how old its newest product must be
    private bool Start(MarketSimulation sim, SDateTime now, BusinessMarket market, uint maker, double months, double chance, bool back)
    {
        SimulatedCompany ai = Get(sim, maker);
        if (ai == null || ai.Bankrupt || !ai.Autonomous || ai.IsPlayerOwned(true) || ai.IsSubsidiary()) { return false; }
        for (int i = 0; i < ai.Products.Count; i++)
        {
            SoftwareProduct own = ai.Products[i];
            if (own.Type.Name == market.Type && own.Category.Name == market.Category && SDateTime.GetMonths(own.Release, now) < months) { return false; }
        }
        bool making = Working(ai, market.Type) != null;
        bool busy = Busy(ai);
        bool poor = ai.Money < Capital * _normal;
        bool full = (back || !DefendFirst) && !HasRoom(ai, now);
        if (!back)
        {
            _ageing++;
            if (making) { _making++; }
            else if (busy) { _busy++; }
            else if (poor) { _poor++; }
            else if (full) { _full++; }
        }
        if (making || busy || poor || full) { return false; }
        if (sim.Random.NextDouble() > chance * GameVersions.BusinessSense(ai)) { return false; }
        CopyPlan plan = new CopyPlan();
        plan.CompanyID = plan.LeaderID = ai.ID;
        plan.Type = market.Type;
        plan.Category = market.Category;
        plan.Decided = MonthOf(now);
        plan.Answer = true;
        plan.Keep = !back;
        plan.Back = back;
        _plans.Add(plan);
        return true;
    }
}
