using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Saving, loading and the start of a match.
public partial class ConsumerHold
{
    public string Summary()
    {
        return "exclusive apps at most " + _most + ", others chose it " + _yes + " of " + (_yes + _no) + " times (of " + _looked
            + " apps of system makers), opened up " + _opened + ", had " + _asked + " made for it, bought a system for an app " + N(_moved) + ", stayed for one "
            + N(_stayed) + ", bought the next version " + N(_renewed);
    }

    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCAPPS1");
        foreach (KeyValuePair<uint, double> w in _wrote) { text.Append("\nW|").Append(w.Key).Append('|').Append(w.Value.ToString("R", c)).Append('|')
            .Append(Get(_own, w.Key, 1.0).ToString("R", c)).Append('|').Append(Get(_target, w.Key, 1.0).ToString("R", c)); }
        foreach (KeyValuePair<uint, double> u in _usual) { text.Append("\nU|").Append(u.Key).Append('|').Append(u.Value.ToString("R", c)); }
        foreach (KeyValuePair<uint, double> u in _reach) { text.Append("\nR|").Append(u.Key).Append('|').Append(u.Value.ToString("R", c)).Append('|')
            .Append(Get(_reachLast, u.Key, u.Value).ToString("R", c)); }
        foreach (KeyValuePair<string, double> p in _patience) { if (p.Value < 1.0) { text.Append("\nP|").Append(p.Key).Append('|').Append(p.Value.ToString("R", c)); } }
        foreach (KeyValuePair<string, double> h in _held) { if (h.Value > 0.0) { text.Append("\nH|").Append(h.Key).Append('|').Append(h.Value.ToString("R", c)); } }
        foreach (string name in _chosen) { text.Append("\nC|").Append(name); }
        foreach (SimulatedCompany.ProductPrototype project in _seen) { if (project.DevCompany != null) { text.Append("\nS|").Append(project.DevCompany.ID)
            .Append(':').Append(project.Name); } }
        foreach (uint id in _told) { text.Append("\nT|").Append(id); }
        foreach (KeyValuePair<uint, double> d in Drawn) { text.Append("\nM|").Append(d.Key).Append('|').Append(d.Value.ToString("R", c)); }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        if (lines[0] != "SCAPPS1") { return; }
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f[0] == "W" && f.Length == 5)
            {
                uint id = Num.U(f[1]);
                _wrote[id] = Num.D(f[2]);
                _own[id] = Num.D(f[3]);
                _target[id] = Num.D(f[4]);
            }
            if (f[0] == "U" && f.Length == 3) { _usual[Num.U(f[1])] = Num.D(f[2]); }
            if (f[0] == "R" && f.Length == 4)
            {
                _reach[Num.U(f[1])] = Num.D(f[2]);
                _reachLast[Num.U(f[1])] = Num.D(f[3]);
            }
            if (f[0] == "P" && f.Length == 3) { _patience[f[1]] = Num.D(f[2]); }
            if (f[0] == "H" && f.Length == 3) { _held[f[1]] = Num.D(f[2]); }
            if (f[0] == "C") { _chosen.Add(lines[i].Substring(2)); }
            if (f[0] == "S") { _decided.Add(lines[i].Substring(2)); }
            if (f[0] == "T" && f.Length == 2) { _told.Add(Num.U(f[1])); }
            if (f[0] == "M" && f.Length == 3) { Drawn[Num.U(f[1])] = Num.D(f[2]); }
        }
    }

    // What was sold and who used what before the match was loaded
    public void Begin(MarketSimulation sim)
    {
        _units.Clear();
        _users.Clear();
        foreach (SoftwareProduct p in sim.GetAllProducts(false))
        {
            if (!Lives(p)) { continue; }
            _units[p.ID] = p.UnitSum;
            if (IsSystem(p)) { _users[p.ID] = p.Userbase; }
        }
        if (_decided.Count == 0) { return; }
        foreach (SimulatedCompany ai in sim.Companies.Values)
        {
            foreach (SimulatedCompany.ProductPrototype project in ai.ProjectQueue) { if (_decided.Contains(ai.ID + ":" + project.Name)) { _seen.Add(project); } }
            foreach (SimulatedCompany.ProductPrototype project in ai.Releases) { if (_decided.Contains(ai.ID + ":" + project.Name)) { _seen.Add(project); } }
        }
        _decided.Clear();
    }
}
