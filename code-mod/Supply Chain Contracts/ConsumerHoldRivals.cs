using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Other companies with a system of their own: who keeps an app to it, and who has one made.
public partial class ConsumerHold
{
    // Other companies with a system of their own. They always make their apps for it, and keep the next version of a popular one to themselves if they expect to earn more that way.
    private void Choose(MarketSimulation sim, SDateTime now, List<Line> lines, Dictionary<SoftwareProduct, HashSet<SoftwareProduct>> runs,
        Dictionary<SoftwareCategory, List<SoftwareProduct>> kinds)
    {
        HashSet<SimulatedCompany.ProductPrototype> still = new HashSet<SimulatedCompany.ProductPrototype>();
        foreach (SimulatedCompany ai in sim.Companies.Values)
        {
            if (ai.Bankrupt || ai.IsPlayerOwned(true)) { continue; }
            uint maker = Hold.Who(ai);
            if (Find(lines, maker, null) == null) { continue; }
            for (int i = 0; i < ai.ProjectQueue.Count + ai.Releases.Count; i++)
            {
                SimulatedCompany.ProductPrototype project = i < ai.ProjectQueue.Count ? ai.ProjectQueue[i] : ai.Releases[i - ai.ProjectQueue.Count];
                if (_seen.Contains(project)) { still.Add(project); }
                if (_seen.Contains(project) || project.Type == null || !project.Type.OSSpecific || project.OSs == null) { continue; }
                List<SoftwareProduct> own = new List<SoftwareProduct>();
                for (int j = 0; j < lines.Count; j++)
                {
                    SoftwareProduct s = lines[j].Maker == maker ? lines[j].Newest : null;
                    if (s != null && (now - s.Release).Year < Years && project.Type.SupportsOS(lines[j].Kind) && SoftwareType.OSDependenciesMet(s,
                        project.Features)) { own.Add(s); }
                }
                // Their own system may come out while they are still working on the app, so they ask again every day
                if (own.Count == 0) { continue; }
                still.Add(project);
                List<SoftwareProduct> on = new List<SoftwareProduct>(project.OSs);
                for (int j = 0; j < own.Count; j++) { if (!on.Contains(own[j])) { on.Add(own[j]); } }
                project.OSs = on.ToArray();
                // Without an earlier version they go by the last app of this kind they made
                SoftwareProduct last = project.SequelTo;
                for (int j = 0; last == null
                    && j < ai.Products.Count; j++) { if (ai.Products[ai.Products.Count - 1 - j].Category == project.Category) { last = ai.Products[ai.Products.Count - 1 - j]; } }
                _looked++;
                bool believer = Believes(ai);
                // A believer starts a new line of apps for its own system without asking what it costs
                if (last == null || !runs.ContainsKey(last) ? believer : Pays(sim, now, last, ai, own, lines, runs, kinds, believer ? Belief : 1.0))
                {
                    Debug.Log("Supply Chain Contracts: exclusive " + project.Type.Name + " by " + ai.ID + (believer ? " who believes in it" : " by the numbers"));
                    project.OSs = own.ToArray();
                    _chosen.Add(ai.ID + ":" + project.Name);
                    _yes++;
                    SupplyLedger.Instance.News.Hear("exclusive", Newspaper.Section.Industry, 0.4 + 0.5 * Press.Size(ai.Money), ai, null,
                        Press.Either(ai.ID, ai.Name + " keeps " + project.Name + " to itself", "Want " + project.Name + "? Buy a system from " + ai.Name),
                        ai.Name + " is working on " + project.Name + " (" + Press.Type(project.Type.Name)
                            + "), which will only run on its own systems. Everybody else has to switch or find something else. It should be out in "
                            + project.ReleaseDate.RealYear + ".");
                }
                else { _no++; }
            }
        }
        // The rest is finished or was dropped
        _seen = still;
        if (now.Day == 0) { Commission(sim, now, lines, runs, kinds); }
        foreach (KeyValuePair<SoftwareProduct, HashSet<SoftwareProduct>> app in runs)
        {
            SoftwareProduct p = app.Key;
            if (!_chosen.Contains(p.DevCompany.ID + ":" + p.Name)) { continue; }
            // After a year the numbers of the app itself are in. If it does not pay, the game may bring it to other systems again.
            if (Months(p.Release, now) == 12.0 && now.Day == 0)
            {
                List<SoftwareProduct> systems = new List<SoftwareProduct>();
                for (int i = 0; i < lines.Count; i++) { if (lines[i].Maker == Hold.Who(p.DevCompany) && lines[i].Newest != null
                    && p.Type.SupportsOS(lines[i].Kind)) { systems.Add(lines[i].Newest); } }
                SimulatedCompany owner = p.DevCompany as SimulatedCompany;
                if (owner == null || systems.Count == 0 || !Pays(sim, now, p, owner, systems, lines, runs, kinds, Believes(owner) ? Belief : 1.0))
                {
                    Debug.Log("Supply Chain Contracts: exclusive " + p.Type.Name + " by " + p.DevCompany.ID + " opened up");
                    _chosen.Remove(p.DevCompany.ID + ":" + p.Name);
                    _opened++;
                    continue;
                }
            }
            // After two years it is free to go to other systems, as the game lets companies do at random
            if ((now - p.Release).Year >= 2)
            {
                _chosen.Remove(p.DevCompany.ID + ":" + p.Name);
                continue;
            }
            uint maker = Hold.Who(p.DevCompany);
            List<SoftwareProduct> not = new List<SoftwareProduct>();
            foreach (SoftwareProduct s in p.GetOSs()) { if (s.DevCompany == null || Hold.Who(s.DevCompany) != maker) { not.Add(s); } }
            for (int i = 0; i < not.Count; i++) { p.RemoveOS(not[i]); }
            if (not.Count > 0) { app.Value.RemoveWhere(delegate(SoftwareProduct s) { return s.DevCompany == null || Hold.Who(s.DevCompany) != maker; }); }
        }
    }

    // Those who believe in it have an app made for their system, one at a time: something people pay well for on such systems and that they do not make yet
    private void Commission(MarketSimulation sim, SDateTime now, List<Line> lines, Dictionary<SoftwareProduct, HashSet<SoftwareProduct>> runs,
        Dictionary<SoftwareCategory, List<SoftwareProduct>> kinds)
    {
        foreach (SimulatedCompany ai in sim.Companies.Values)
        {
            if (ai.Bankrupt || ai.IsPlayerOwned(true) || !Believes(ai)) { continue; }
            Line line = null;
            for (int i = 0; i < lines.Count; i++) { if (lines[i].Maker == Hold.Who(ai) && lines[i].Newest != null && (now - lines[i].Newest.Release).Year < 3
                && (line == null || lines[i].Users > line.Users)) { line = lines[i]; } }
            if (line == null || sim.Random.NextDouble() > 1.0 / 6.0) { continue; }
            bool has = false;
            for (int i = 0; i < ai.Releases.Count; i++) { has = has || _chosen.Contains(ai.ID + ":" + ai.Releases[i].Name); }
            foreach (SoftwareProduct p in runs.Keys) { has = has || p.DevCompany == ai && _chosen.Contains(ai.ID + ":" + p.Name); }
            if (has) { continue; }
            List<SoftwareCategory> good = new List<SoftwareCategory>();
            List<double> money = new List<double>();
            double all = 0.0;
            foreach (KeyValuePair<SoftwareCategory, List<SoftwareProduct>> kind in kinds)
            {
                double sum = 0.0;
                bool mine = false;
                for (int i = 0; i < kind.Value.Count; i++)
                {
                    SoftwareProduct p = kind.Value[i];
                    if ((now - p.Release).Year >= 3) { continue; }
                    mine = mine || p.DevCompany == ai;
                    // Nobody buys a system for a cheap little tool
                    if (p.Price * 10.0 >= line.Newest.Price) { sum += Math.Max(0.0, (double)p.Sum - (double)p.UnitSum * p.HardwarePrice); }
                }
                if (mine || sum <= 0.0 || kind.Key.Hardware || !kind.Value[0].Type.SupportsOS(line.Kind)) { continue; }
                good.Add(kind.Key);
                money.Add(sum);
                all += sum;
            }
            double pick = sim.Random.NextDouble() * all;
            for (int i = 0; i < good.Count; i++)
            {
                pick -= money[i];
                if (pick > 0.0) { continue; }
                if (SupplyLedger.Instance.Copies.Commission(sim, now, ai, kinds[good[i]][0].Type.Name, good[i].Name)) { _asked++; }
                break;
            }
        }
    }

    // Always the same companies, so the player can get to know them
    private bool Believes(SimulatedCompany ai)
    {
        return PartChoice.Trait(ai.ID, 77u) < Believers;
    }

    // From what the last version sold. Good managers see it as it is, others are off by up to half.
    private bool Pays(MarketSimulation sim, SDateTime now, SoftwareProduct last, SimulatedCompany ai, List<SoftwareProduct> own, List<Line> lines,
        Dictionary<SoftwareProduct, HashSet<SoftwareProduct>> runs, Dictionary<SoftwareCategory, List<SoftwareProduct>> kinds, double belief)
    {
        double everybody = 0.0;
        for (int i = 0; i < lines.Count; i++) { if (last.Type.SupportsOS(lines[i].Kind)) { everybody += lines[i].Users; } }
        if (everybody <= 0.0 || last.Price < 1f) { return false; }
        uint maker = Hold.Who(ai);
        double appeal = Appeal(last, now);
        double gain = 0.0;
        double loss = 0.0;
        for (int i = 0; i < lines.Count; i++)
        {
            Line theirs = lines[i];
            if (theirs.Maker == maker || !last.Type.SupportsOS(theirs.Kind)) { continue; }
            SoftwareProduct to = own[0];
            for (int j = 1; j < own.Count; j++) { if (own[j].Category.Name == theirs.Kind) { to = own[j]; } }
            double part = 0.0;
            for (int j = 0; j < theirs.Systems.Count; j++)
            {
                double rivals = Rivals(kinds[last.Category], last, theirs.Systems[j], runs, now);
                part += theirs.Systems[j].Userbase / everybody * (appeal > 0.0 ? appeal / (appeal + rivals) : 0.0);
            }
            double go = part * Follow * Pull(last.Price, appeal, Best(kinds[last.Category], last, theirs, runs, now), to, theirs.Newest, sim, now);
            // Devices cost money to make
            gain += go * (to.Price * (to.Category.Hardware ? 0.4 : 0.8) + last.Price);
            loss += part * last.Price;
        }
        double luck = 1.0 + (1.0 - GameVersions.BusinessSense(ai)) * (PartChoice.Trait(ai.ID, last.ID + 3u) - 0.5);
        return gain * luck * belief > loss;
    }

    // Two months after the release the numbers mean something
    private void Announce(SoftwareProduct p, double wanted, double kept, double moved, SDateTime now)
    {
        if (_told.Contains(p.ID) || Months(p.Release, now) < 2.0) { return; }
        _told.Add(p.ID);
        if (moved < 1000.0) { return; }
        CultureInfo c = CultureInfo.InvariantCulture;
        string maker = p.DevCompany.Name;
        SupplyLedger.Instance.News.Hear("draws", Newspaper.Section.Industry, 0.4 + 0.5 * PartChoice.Clamp(moved / 20000.0), p.DevCompany, null,
            Press.Either(p.ID, p.Name + " brings people to " + maker, "People change systems for " + p.Name),
            p.Name + " only runs on the systems of " + maker + ". About " + moved.ToString("N0", c) + " people a month buy one because of it. Another "
                + Math.Max(0.0, wanted - kept - moved).ToString("N0", c) + " would like the app, but keep the system they have.");
    }
}
