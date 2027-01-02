using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// What the rule does to the sales of a system and of an app.
public partial class ConsumerHold
{
    // What a product sells without this rule. An app that everybody on the system has already says nothing about how many others want it.
    private double Learn(SoftwareProduct p, int days, bool full)
    {
        double before;
        bool known = _usual.TryGetValue(p.ID, out before);
        uint units;
        if (!_units.TryGetValue(p.ID, out units)) { return known ? before : 0.0; }
        double sold = p.UnitSum > units ? p.UnitSum - units : 0.0;
        double usual = sold / Math.Max(Least, Get(_target, p.ID, 1.0));
        if (full) { usual = Math.Max(usual, before * (1.0 - 0.05 / days)); }
        double fast = 0.5 / days;
        _usual[p.ID] = known ? before + (usual - before) * fast : usual;
        return _usual[p.ID];
    }

    // What the price leaves of the sales. What people buy a system for its apps for, the game counts apart, and there the price only matters from 1.75 times the fair one.
    private static double Left(SoftwareProduct p, MarketSimulation sim, SDateTime now)
    {
        double fair = GameVersions.UsualPrice(sim, p, now);
        if (fair <= 0.0 || p.Price <= fair) { return 1.0; }
        double curve = PartChoice.Clamp(MarketSimulation.PriceFact(p.Price, fair) / Math.Max(0.01, MarketSimulation.PriceFact((float)fair, fair)));
        double apps = Math.Max(0.0, p.OSSalesBoost);
        return PartChoice.Clamp((1.0 + apps) / (1.0 / Math.Max(0.01, curve) + apps) * MarketSimulation.PricePenalty(p.Price, fair));
    }

    private double Patience(Line line, List<Line> lines, MarketSimulation sim, SDateTime now, int days)
    {
        string key = line.Maker + ":" + line.Kind;
        double left;
        if (!_patience.TryGetValue(key, out left)) { left = 1.0; }
        if (line.Newest == null) { return left; }
        double over = line.Newest.Price / Math.Max(1.0, GameVersions.UsualPrice(sim, line.Newest, now)) - 1.0;
        left += over > 0.1 ? -over / Tired / (1.0 + Standing(line, lines)) / days : 1.0 / Rest / days;
        left = PartChoice.Clamp(left);
        _patience[key] = left;
        return left;
    }

    // Some of those who left since yesterday did not
    private void Stay(Line line, double held, int days, MarketSimulation sim, SDateTime now)
    {
        if (held <= 0.0) { return; }
        for (int i = 0; i < line.Systems.Count; i++)
        {
            SoftwareProduct s = line.Systems[i];
            double before = Get(_users, s.ID, 0.0);
            if (before <= 0.0) { continue; }
            double gone = before * (1.0 - Math.Pow(s.Category.GetRetentionFact(), 1.0 / days));
            double back = Math.Min(gone * Keep * held, (double)s.UnitSum - s.Userbase);
            if (back < 1.0) { continue; }
            // A new version is worth buying if it is at least as good as theirs, fairly priced and not old itself
            SoftwareProduct to = line.Newest;
            if (to != null && to != s && to.Release > s.Release)
            {
                double good = PartChoice.Clamp(to.RealQuality / Math.Max(0.1, s.RealQuality));
                double old = PartChoice.Clamp(1.0 - ((now - to.Release).Year - 2) / 5.0);
                double dear = PartChoice.Clamp(GameVersions.UsualPrice(sim, to, now) / Math.Max(1.0, to.Price));
                double buy = back * Renew * Math.Pow(good, 1.5) * old * dear * dear;
                line.Extra += buy;
                _renewed += buy;
                back -= buy;
            }
            GameVersions.SetUsers(s, s.Userbase + back);
            _stayed += back;
        }
    }

    // The game has one number for each product that takes part in every sale: how people took its last change of price. It goes back to 1 by itself.
    // This rule multiplies it, so stock, stores, taxes and publishers all follow the game's own way.
    private void Set(SoftwareProduct p, Dictionary<uint, double> next, SDateTime now, int days)
    {
        double wanted = Get(next, p.ID, 1.0);
        double wrote;
        bool mine = _wrote.TryGetValue(p.ID, out wrote);
        if (!mine && Math.Abs(wanted - 1.0) < 0.005) { return; }
        float back = 1f / days / 12f;
        double own = p.PriceChangeFact;
        if (mine)
        {
            // Unless the price was changed since
            if (Math.Abs(Mathf.Lerp((float)wrote, 1f, back) - own) < 0.0005) { own = Mathf.Lerp((float)Get(_own, p.ID, 1.0), 1f, back); }
            if (Math.Abs(wanted - 1.0) < 0.005)
            {
                p.PriceChangeFact = (float)own;
                _own.Remove(p.ID);
                _wrote.Remove(p.ID);
                return;
            }
        }
        double old = mine ? wrote / Math.Max(0.01, Get(_own, p.ID, 1.0)) : 1.0;
        double followers = p.Followers * 0.1 / days;
        // People who waited for a product come once, whatever its share of the market
        double factor = followers > 0.0 && followers >= Get(_usual, p.ID, 0.0) * 0.8 ? Math.Max(Least, wanted) : _part.ContainsKey(p.ID) ? Solve(wanted,
            _part[p.ID], 1.0, 0.0) : Solve(wanted, Share(p, now), old, IsSystem(p) ? p.OSSalesBoost : 0.0);
        _own[p.ID] = own;
        p.PriceChangeFact = (float)(own * factor);
        _wrote[p.ID] = p.PriceChangeFact;
    }

    // The number counts twice, in the share of the market and in the sales themselves. A share cannot grow beyond the whole market.
    private static double Solve(double wanted, double share, double old, double boost)
    {
        share = Math.Max(0.001, Math.Min(0.999, share));
        double before = share / (share + old * (1.0 - share));
        double apps = boost * share / old;
        double low = Least;
        double high = 5.0;
        for (int i = 0; i < 30; i++)
        {
            double x = (low + high) / 2.0;
            double sales = x * (before * x / (before * x + 1.0 - before) + apps * x) / (before + apps);
            if (sales < wanted) { low = x; }
            else { high = x; }
        }
        return (low + high) / 2.0;
    }
}
