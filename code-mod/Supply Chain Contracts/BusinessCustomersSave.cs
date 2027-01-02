using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Saving and loading the business customers.
public partial class BusinessCustomers
{
    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCBUS1");
        if (!_loaded) { return ""; }
        text.Append("\nT|").Append(_month);
        text.Append("\nV|").Append(_seed).Append('|').Append(_start);
        for (int i = 0; i < Markets.Count; i++)
        {
            BusinessMarket m = Markets[i];
            text.Append("\nM|").Append(m.Type).Append('|').Append(m.Category).Append('|').Append(m.ThisMonth.ToString("R", c));
            for (int j = 0; j < m.Months.Count; j++) { text.Append('|').Append(m.Months[j].ToString("R", c)); }
            for (int j = 0; j < m.Customers.Count; j++)
            {
                BusinessCustomer b = m.Customers[j];
                text.Append("\nC|").Append(b.Index).Append('|').Append(b.Large ? 1 : 0).Append('|').Append(b.Product).Append('|').Append(b.Maker).Append('|')
                    .Append(b.Mode).Append('|').Append(b.Price.ToString("R", c));
                text.Append('|').Append(b.Until).Append('|').Append(b.Held.ToString("R", c)).Append('|').Append(b.Choices).Append('|')
                    .Append(b.PaidTotal.ToString("R", c)).Append('|').Append(b.PaidThisMonth.ToString("R", c)).Append('|').Append(b.PaidLastMonth.ToString("R", c));
                text.Append('|').Append(b.Expected.ToString("R", c)).Append('|').Append(b.Left);
            }
        }
        foreach (KeyValuePair<uint, double> s in _signedUp)
        {
            double told;
            _told.TryGetValue(s.Key, out told);
            text.Append("\nR|").Append(s.Key).Append('|').Append(s.Value.ToString("R", c)).Append('|').Append(told.ToString("R", c));
        }
        foreach (KeyValuePair<string, double> d in SupplyLedger.Instance.Choice.Names.Doubts) { text.Append("\nD|").Append(d.Key).Append('|').Append(d.Value.ToString("R", c)); }
        foreach (KeyValuePair<uint, double> p in _seen)
        {
            double cut;
            _cut.TryGetValue(p.Key, out cut);
            text.Append("\nP|").Append(p.Key).Append('|').Append(p.Value.ToString("R", c)).Append('|').Append(cut.ToString("R", c));
        }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        if (string.IsNullOrEmpty(text)) { return; }
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        if (lines[0] != "SCBUS1") { return; }
        BusinessMarket market = null;
        _start = -1;
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            // A line that was cut short is left out
            int least = f[0] == "C" ? 13 : f[0] == "M" || f[0] == "R" || f[0] == "P" ? 4 : f[0] == "V" || f[0] == "D" ? 3 : 2;
            if (f.Length < least)
            {
                Num.Bad++;
                continue;
            }
            if (f[0] == "T") { _month = Num.I(f[1]); }
            else if (f[0] == "V")
            {
                _seed = Num.U(f[1]);
                _start = Num.I(f[2]);
            }
            else if (f[0] == "M")
            {
                market = new BusinessMarket();
                market.Type = f[1];
                market.Category = f[2];
                market.ThisMonth = Num.D(f[3]);
                for (int j = 4; j < f.Length; j++) { market.Months.Add(Num.D(f[j])); }
                Markets.Add(market);
            }
            else if (f[0] == "C" && market != null)
            {
                BusinessCustomer b = new BusinessCustomer();
                b.Index = Num.I(f[1]);
                b.Large = f[2] == "1";
                b.Product = Num.U(f[3]);
                b.Maker = Num.U(f[4]);
                b.Mode = Num.I(f[5]);
                b.Price = Num.D(f[6]);
                b.Until = Num.I(f[7]);
                b.Held = Num.D(f[8]);
                b.Choices = Num.I(f[9]);
                b.PaidTotal = Num.D(f[10]);
                b.PaidThisMonth = Num.D(f[11]);
                b.PaidLastMonth = Num.D(f[12]);
                if (f.Length > 14)
                {
                    b.Expected = Num.D(f[13]);
                    b.Left = Num.U(f[14]);
                }
                market.Customers.Add(b);
            }
            else if (f[0] == "R")
            {
                _signedUp[Num.U(f[1])] = Num.D(f[2]);
                _told[Num.U(f[1])] = Num.D(f[3]);
            }
            else if (f[0] == "D") { SupplyLedger.Instance.Choice.Names.Doubts[f[1]] = Num.D(f[2]); }
            else if (f[0] == "P")
            {
                _seen[Num.U(f[1])] = Num.D(f[2]);
                _cut[Num.U(f[1])] = Num.D(f[3]);
            }
        }
        // From before they differed
        if (_start < 0) { _start = _month; }
        _loaded = true;
    }
}
