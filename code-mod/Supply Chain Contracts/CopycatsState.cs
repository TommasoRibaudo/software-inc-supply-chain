using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// The list of what a company makes next, which is how a copy gets started, and saving.
public partial class Copycats
{
    private static SimulatedCompany Get(MarketSimulation sim, uint id)
    {
        foreach (Company company in sim.GetAllCompanies())
        {
            if (company.ID == id) { return company as SimulatedCompany; }
        }
        return null;
    }

    // Since 2.0 a company that gets a new CEO also gets a new list, and then ours is out of date
    private static bool IsNarrow(SimulatedCompany ai, CopyPlan plan)
    {
        return ai.Categories.Count == 1 && ai.Categories[0].Key == plan.Type && ai.Categories[0].Value == plan.Category;
    }

    // With one entry in its list, that is what the company makes next. The usual list is kept in our save until it is put back.
    private static void Narrow(SimulatedCompany ai, CopyPlan plan)
    {
        StringBuilder usual = new StringBuilder();
        for (int i = 0; i < ai.Categories.Count; i++)
        {
            if (i > 0) { usual.Append(';'); }
            usual.Append(ai.Categories[i].Key);
            if (ai.Categories[i].Value != null) { usual.Append('=').Append(ai.Categories[i].Value); }
        }
        plan.Usual = usual.ToString();
        ai.Categories.Clear();
        ai.Categories.Add(new KeyValuePair<string, string>(plan.Type, plan.Category));
    }

    private static void Restore(SimulatedCompany ai, CopyPlan plan)
    {
        if (plan.Usual == null) { return; }
        if (!IsNarrow(ai, plan))
        {
            plan.Usual = null;
            return;
        }
        ai.Categories.Clear();
        string[] usual = plan.Usual.Split(';');
        for (int i = 0; i < usual.Length; i++)
        {
            if (usual[i].Length == 0) { continue; }
            string[] parts = usual[i].Split('=');
            ai.Categories.Add(new KeyValuePair<string, string>(parts[0], parts.Length > 1 ? parts[1] : null));
        }
        plan.Usual = null;
    }

    // Right before the game saves, so that nobody is stuck with one kind of product when this mod is gone. Our save still knows who was waiting.
    public void Pause(MarketSimulation sim)
    {
        if (sim == null) { return; }
        for (int i = 0; i < _plans.Count; i++)
        {
            CopyPlan plan = _plans[i];
            SimulatedCompany ai = plan.Usual == null ? null : Get(sim, plan.CompanyID);
            if (ai == null || !IsNarrow(ai, plan)) { continue; }
            string usual = plan.Usual;
            Restore(ai, plan);
            plan.Usual = usual;
            _paused = true;
        }
    }

    // After saving and after loading
    public void OnFrame(MarketSimulation sim)
    {
        if (!_paused) { return; }
        _paused = false;
        for (int i = 0; i < _plans.Count; i++)
        {
            SimulatedCompany ai = _plans[i].Usual == null ? null : Get(sim, _plans[i].CompanyID);
            if (ai != null && !IsNarrow(ai, _plans[i])) { Narrow(ai, _plans[i]); }
        }
    }

    // After a time without the mod nobody knows what was earned in the last month
    public void StartCounting()
    {
        _before.Clear();
    }

    // When the mod is switched off during a game
    public void Stop(MarketSimulation sim)
    {
        if (sim == null) { return; }
        for (int i = 0; i < _plans.Count; i++)
        {
            SimulatedCompany ai = Get(sim, _plans[i].CompanyID);
            if (ai != null) { Restore(ai, _plans[i]); }
        }
        _plans.Clear();
    }

    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCCOPY1");
        foreach (KeyValuePair<string, double> y in _yearly) { text.Append("\nY|").Append(y.Key).Append('|').Append(y.Value.ToString("R", c)); }
        foreach (KeyValuePair<string, double> y in _lately) { text.Append("\nR|").Append(y.Key).Append('|').Append(y.Value.ToString("R", c)); }
        foreach (KeyValuePair<string, double> y in _known) { text.Append("\nK|").Append(y.Key).Append('|').Append(y.Value.ToString("R", c)); }
        foreach (KeyValuePair<uint, double> b in _before) { text.Append("\nB|").Append(b.Key).Append('|').Append(b.Value.ToString("R", c)); }
        foreach (KeyValuePair<string, int> l in _looked) { text.Append("\nL|").Append(l.Key).Append('|').Append(l.Value); }
        for (int i = 0; i < _plans.Count; i++)
        {
            CopyPlan p = _plans[i];
            text.Append("\nP|").Append(p.CompanyID).Append('|').Append(p.Type).Append('|').Append(p.Category).Append('|').Append(p.LeaderID);
            text.Append('|').Append(p.Decided).Append('|').Append(p.Tries).Append('|').Append(p.Usual == null ? "" : "=" + p.Usual);
            text.Append('|').Append(p.Own ? 2 : p.Keep ? 3 : p.Back ? 4 : p.Answer ? 1 : 0);
        }
        foreach (KeyValuePair<string, FormerLead> l in _led) { text.Append("\nF|").Append(l.Key).Append('|').Append(l.Value.Most.ToString("R", c)).Append('|')
            .Append(l.Value.Tried).Append('|').Append(l.Value.Times); }
        foreach (KeyValuePair<string, int> m in _copied) { text.Append("\nM|").Append(m.Key).Append('|').Append(m.Value); }
        return text.ToString();
    }

    public void Load(string text)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        if (lines[0] != "SCCOPY1") { return; }
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f[0] == "Y" && f.Length == 4) { _yearly[f[1] + "|" + f[2]] = Num.D(f[3]); }
            if (f[0] == "R" && f.Length == 4) { _lately[f[1] + "|" + f[2]] = Num.D(f[3]); }
            if (f[0] == "K" && f.Length == 4) { _known[f[1] + "|" + f[2]] = Num.D(f[3]); }
            if (f[0] == "B" && f.Length == 3) { _before[Num.U(f[1])] = Num.D(f[2]); }
            if (f[0] == "L" && f.Length == 3) { _looked[f[1]] = Num.I(f[2]); }
            if (f[0] == "M" && f.Length == 4) { _copied[f[1] + "|" + f[2]] = Num.I(f[3]); }
            if (f[0] == "F" && f.Length == 7)
            {
                FormerLead lead = new FormerLead();
                lead.Most = Num.D(f[4]);
                lead.Tried = Num.I(f[5]);
                lead.Times = Num.I(f[6]);
                _led[f[1] + "|" + f[2] + "|" + f[3]] = lead;
            }
            if (f[0] != "P" || f.Length < 8) { continue; }
            CopyPlan p = new CopyPlan();
            p.CompanyID = Num.U(f[1]);
            p.Type = f[2];
            p.Category = f[3];
            p.LeaderID = Num.U(f[4]);
            p.Decided = Num.I(f[5]);
            p.Tries = Num.I(f[6]);
            p.Usual = f[7].Length == 0 ? null : f[7].Substring(1);
            p.Keep = f.Length > 8 && f[8] == "3";
            p.Back = f.Length > 8 && f[8] == "4";
            p.Answer = p.Keep || p.Back || f.Length > 8 && f[8] == "1";
            p.Own = f.Length > 8 && f[8] == "2";
            _plans.Add(p);
            _paused = _paused || p.Usual != null;
        }
    }
}
