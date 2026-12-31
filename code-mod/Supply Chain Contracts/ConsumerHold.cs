using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Ordinary people and apps that run on one maker's systems only.
// The choice is the one the game already has: the systems you pick for an app. If they are all yours, everybody else is turned away.
// Some of them buy your system to get the app, the others buy another app. The others stay with your system longer and put up with a higher price: the more they would miss your apps, and the bigger and better known you are.
// Counts for everyone in the same way: the player, their subsidiaries and all other companies.
public class ConsumerHold
{
    public bool On = true;
    // Whether other companies choose this too
    public bool Others = true;
    // Of the people who are turned away, the most that ever buy the system instead
    public double Follow = 0.7;
    // Of the people who would leave a system, the part that stays with a maker whose hold is complete
    public double Keep = 0.8;
    // Of those who stay although their old version has had its day, the most that buy the maker's newest one. The others go on with the old one.
    public double Renew = 0.05;
    // Word has to get around: a system never sells more than this many times what it would
    public double MostGain = 4.0;
    // Months at twice the fair price until people have had enough, up to twice as many for the biggest and best known, and months at a fair price until that is forgotten
    public double Tired = 12.0;
    public double Rest = 36.0;
    // The part of all other makers of systems that believe in keeping their apps to themselves, and how much more they think a new customer is worth: they count on what people buy later
    public double Believers = 0.3;
    public double Belief = 3.0;
    // How firmly the biggest and best known maker holds people, compared with what its apps alone would do
    public double Grip = 2.0;
    // Only for testing: writes down every month what happens to the player's apps
    public bool Tell = false;

    private const int Years = 5;
    // An app on a very small system sells next to nothing. The rule must be able to say so, or it takes what is sold too much for demand
    private const double Least = 0.01;

    private class Line
    {
        public uint Maker;
        public string Kind;
        public List<SoftwareProduct> Systems = new List<SoftwareProduct>();
        public double Users;
        public SoftwareProduct Newest;
        // How much its users would miss its exclusive apps, from 0 to 1, and what follows from it
        public double Reason;
        public double Extra;
        // Of its users, the part that is held: from 0 to 1
        public double Held;
    }

    // The factor in the sales of a product that belongs to the game, and what this rule made of it
    private Dictionary<uint, double> _own = new Dictionary<uint, double>();
    private Dictionary<uint, double> _wrote = new Dictionary<uint, double>();
    // How many times its usual sales a product should reach, as set yesterday
    private Dictionary<uint, double> _target = new Dictionary<uint, double>();
    // Sales a day without this rule, smoothed
    private Dictionary<uint, double> _usual = new Dictionary<uint, double>();
    // The part of its own systems' users who would choose an exclusive app. That is the market it competes in, not the whole one
    private Dictionary<uint, double> _part = new Dictionary<uint, double>();
    // The same part as in the months the usual sales come from, and yesterday's. A strong new app next door can change it overnight, long before the usual sales follow
    private Dictionary<uint, double> _reach = new Dictionary<uint, double>();
    private Dictionary<uint, double> _reachLast = new Dictionary<uint, double>();
    private Dictionary<uint, uint> _units = new Dictionary<uint, uint>();
    private Dictionary<uint, double> _users = new Dictionary<uint, double>();
    // By maker and kind of system, from 0 to 1
    private Dictionary<string, double> _patience = new Dictionary<string, double>();
    // Apps of other companies that are meant to stay exclusive, by maker and name
    private HashSet<string> _chosen = new HashSet<string>();
    private HashSet<uint> _told = new HashSet<uint>();
    // People a month who buy a system because of an app that only runs there, by app
    public Dictionary<uint, double> Drawn = new Dictionary<uint, double>();
    // Projects that were looked at already
    private HashSet<SimulatedCompany.ProductPrototype> _seen = new HashSet<SimulatedCompany.ProductPrototype>();
    // The same from a save, by maker and name
    private HashSet<string> _decided = new HashSet<string>();
    // The part of its users each maker held yesterday, by maker and kind of system
    private Dictionary<string, double> _held = new Dictionary<string, double>();
    private int _yes, _no, _most, _looked, _opened, _asked;
    private double _moved, _stayed, _renewed;

    public void Clear()
    {
        _own.Clear();
        _wrote.Clear();
        _target.Clear();
        _usual.Clear();
        _part.Clear();
        _reach.Clear();
        _reachLast.Clear();
        _units.Clear();
        _users.Clear();
        _patience.Clear();
        _chosen.Clear();
        _told.Clear();
        Drawn.Clear();
        _seen.Clear();
        _decided.Clear();
        _held.Clear();
        _yes = _no = _most = _looked = _opened = _asked = 0;
        _moved = _stayed = _renewed = 0.0;
    }

    private static double Get(Dictionary<uint, double> from, uint key, double usual)
    {
        double value;
        return from.TryGetValue(key, out value) ? value : usual;
    }

    private static bool Lives(SoftwareProduct p)
    {
        return !p.IsMock && !p.InHouse && p.DevCompany != null && !p.DevCompany.Bankrupt && p.Type != null && p.Category != null;
    }

    private static bool IsSystem(SoftwareProduct p)
    {
        return p.Type.Name == "Operating System";
    }

    // How much people want an app, before they look at what it runs on
    private double Appeal(SoftwareProduct p, SDateTime now)
    {
        double[] all = p.GetWeightedQualityAddition(now);
        double sum = 0.0;
        for (int i = 0; i < all.Length; i++) { sum += all[i]; }
        double own = Get(_own, p.ID, 1.0);
        double wrote = Get(_wrote, p.ID, own);
        return wrote > 0.0 ? sum * own / wrote : sum;
    }

    private static double Share(SoftwareProduct p, SDateTime now)
    {
        double[] all = p.GetQuality(now);
        double sum = 0.0;
        for (int i = 0; i < all.Length; i++) { sum += all[i]; }
        return PartChoice.Clamp(sum / Math.Max(1, all.Length));
    }

    private static List<Line> Lines(List<SoftwareProduct> all, SDateTime now)
    {
        List<Line> lines = new List<Line>();
        for (int i = 0; i < all.Count; i++)
        {
            SoftwareProduct p = all[i];
            if (!IsSystem(p) || p.Userbase <= 0) { continue; }
            uint maker = Hold.Who(p.DevCompany);
            Line line = Find(lines, maker, p.Category.Name);
            if (line == null)
            {
                line = new Line();
                line.Maker = maker;
                line.Kind = p.Category.Name;
                lines.Add(line);
            }
            line.Systems.Add(p);
            line.Users += p.Userbase;
            if (p.Price >= 1f && (line.Newest == null || p.Release > line.Newest.Release)) { line.Newest = p; }
        }
        return lines;
    }

    private static Line Find(List<Line> lines, uint maker, string kind)
    {
        for (int i = 0; i < lines.Count; i++) { if (lines[i].Maker == maker && (kind == null || lines[i].Kind == kind)) { return lines[i]; } }
        return null;
    }

    // How many of those who are turned away would rather have this system than go without the app: from 0 to 1.
    // They like this app best already. How much they would miss it depends on the best other app they can get: half as much if that one is just as good.
    // Then it matters how good and how fairly priced the system is compared with theirs.
    // Nobody buys a computer for the sake of a cheap little tool: below half the price of the system, an app draws fewer people the cheaper it is.
    private static double Pull(double price, double appeal, double other, SoftwareProduct mine, SoftwareProduct theirs, MarketSimulation sim, SDateTime now)
    {
        if (mine == null || appeal <= 0.0) { return 0.0; }
        double miss = Miss(appeal, other);
        double good = theirs == null ? 1.0 : PartChoice.Clamp(mine.RealQuality / Math.Max(0.1, theirs.RealQuality));
        double old = PartChoice.Clamp(1.0 - ((now - mine.Release).Year - 2) / 5.0);
        double dear = PartChoice.Clamp(GameVersions.UsualPrice(sim, mine, now) / Math.Max(1.0, mine.Price));
        double worth = PartChoice.Clamp(2.0 * price / Math.Max(1.0, mine.Price));
        return miss * Math.Pow(good, 1.5) * old * dear * dear * worth;
    }

    private static double Miss(double appeal, double other)
    {
        return appeal > 0.0 ? appeal / (appeal + other) : 0.0;
    }

    private static bool RunsOn(HashSet<SoftwareProduct> systems, Line line)
    {
        for (int i = 0; i < line.Systems.Count; i++) { if (systems.Contains(line.Systems[i])) { return true; } }
        return false;
    }

    public void OnDay(MarketSimulation sim, SDateTime now)
    {
        if (!On) { return; }
        List<SoftwareProduct> all = new List<SoftwareProduct>();
        foreach (SoftwareProduct p in sim.GetAllProducts(false)) { if (Lives(p)) { all.Add(p); } }
        List<Line> lines = Lines(all, now);
        // What every app runs on
        Dictionary<SoftwareProduct, HashSet<SoftwareProduct>> runs = new Dictionary<SoftwareProduct, HashSet<SoftwareProduct>>();
        Dictionary<SoftwareCategory, List<SoftwareProduct>> kinds = new Dictionary<SoftwareCategory, List<SoftwareProduct>>();
        for (int i = 0; i < all.Count; i++)
        {
            SoftwareProduct p = all[i];
            if (!p.Type.OSSpecific || p.OSCount == 0) { continue; }
            runs[p] = new HashSet<SoftwareProduct>(sim.GetCompatibleOS(p));
            List<SoftwareProduct> same;
            if (!kinds.TryGetValue(p.Category, out same))
            {
                same = new List<SoftwareProduct>();
                kinds[p.Category] = same;
            }
            same.Add(p);
        }
        if (Others) { Choose(sim, now, lines, runs, kinds); }

        _part.Clear();
        Drawn.Clear();
        Dictionary<uint, double> next = new Dictionary<uint, double>();
        Dictionary<uint, double> change = new Dictionary<uint, double>();
        int days = Math.Max(1, GameSettings.DaysPerMonth);
        for (int i = 0; i < all.Count; i++) { if (IsSystem(all[i])) { Learn(all[i], days, false); } }
        int exclusive = 0;
        foreach (KeyValuePair<SoftwareProduct, HashSet<SoftwareProduct>> app in runs)
        {
            SoftwareProduct p = app.Key;
            uint maker = Hold.Who(p.DevCompany);
            if (p.Price < 1f || (now - p.Release).Year >= Years || !OnlyOn(app.Value, maker)) { continue; }
            double mine = 0.0;
            double everybody = 0.0;
            double top = 0.0;
            double myTop = 0.0;
            double appeal = Appeal(p, now);
            // People who would choose this app, on its own systems and on those of every other maker: the game shares out each system among the apps that run on it
            double want = 0.0;
            double[] away = new double[lines.Count];
            List<SoftwareProduct> everywhere = new List<SoftwareProduct>();
            List<SoftwareProduct> here = new List<SoftwareProduct>();
            for (int i = 0; i < lines.Count; i++)
            {
                if (!p.Type.SupportsOS(lines[i].Kind)) { continue; }
                for (int j = 0; j < lines[i].Systems.Count; j++)
                {
                    SoftwareProduct s = lines[i].Systems[j];
                    everybody += s.Userbase;
                    top = Math.Max(top, s.Userbase);
                    everywhere.Add(s);
                    double rivals = Rivals(kinds[p.Category], p, s, runs, now);
                    double chosen = s.Userbase * (appeal > 0.0 ? appeal / (appeal + rivals) : 0.0);
                    if (!app.Value.Contains(s))
                    {
                        if (lines[i].Maker != maker) { away[i] += chosen; }
                        continue;
                    }
                    want += chosen;
                    here.Add(s);
                    mine += s.Userbase;
                    myTop = Math.Max(myTop, s.Userbase);
                }
            }
            if (mine <= 0.0 || everybody <= mine) { continue; }
            exclusive++;
            _part[p.ID] = want / mine;
            double usual = Learn(p, days, p.UnitSum >= mine * 0.98);
            double waiting = p.Followers * 0.1 / days;
            double kept;
            double each;
            double today = want / myTop;
            // What it would sell today without this rule
            double expected = usual;
            if (waiting > 0.0 && waiting >= usual * 0.8)
            {
                // It sells to those who waited for it. Only people it runs for ever did.
                kept = usual;
                each = usual * Math.Max(0.0, sim.GetFollowerReach(p.Type, p.Category, everywhere) / Math.Max(1.0, sim.GetFollowerReach(p.Type, p.Category, here)) - 1.0) / (everybody - mine);
                for (int i = 0; i < lines.Count; i++) { away[i] = lines[i].Maker != maker && p.Type.SupportsOS(lines[i].Kind) ? lines[i].Users : 0.0; }
            }
            else
            {
                // The game compares an app only with the biggest system it runs on, as if there were no others. This is what it would sell on all of them.
                double reach = Get(_reach, p.ID, today);
                reach += (Get(_reachLast, p.ID, today) - reach) * 0.5 / days;
                _reach[p.ID] = reach;
                _reachLast[p.ID] = today;
                each = reach > 0.0 ? usual / reach / top : 0.0;
                kept = each * want;
                expected = each * top * today;
            }
            double wanted = kept;
            for (int i = 0; i < away.Length; i++) { wanted += each * away[i]; }
            double moved = 0.0;
            double missed = 0.0;
            for (int i = 0; i < lines.Count; i++)
            {
                Line theirs = lines[i];
                if (theirs.Maker == maker || !p.Type.SupportsOS(theirs.Kind)) { continue; }
                Line to = Find(lines, maker, theirs.Kind);
                if (to == null || !RunsOn(app.Value, to)) { to = AnyOf(lines, maker, app.Value); }
                if (to == null) { continue; }
                double other = Best(kinds[p.Category], p, theirs, runs, now);
                double pull = Pull(p.Price, appeal, other, to.Newest, theirs.Newest, sim, now);
                double go = each * away[i] * Follow * pull * (1.0 - HeldBy(theirs));
                moved += go;
                missed += Miss(appeal, other) * theirs.Users / (everybody - mine);
                to.Extra += go;
                if (theirs.Newest != null) { Add(change, theirs.Newest.ID, -go); }
            }
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Maker != maker || !RunsOn(app.Value, lines[i])) { continue; }
                double fade = Math.Max(0.0, 1.0 - Months(p.Release, now) / (Years * 12.0));
                // The standard everybody uses counts most, one of many hardly. Nobody stays for a cheap little tool. Every further app adds a part of what is left.
                double worth = lines[i].Newest == null ? 0.0 : PartChoice.Clamp(2.0 * p.Price / Math.Max(1.0, lines[i].Newest.Price));
                lines[i].Reason = 1.0 - (1.0 - lines[i].Reason) * (1.0 - PartChoice.Clamp(want / mine) * fade * Math.Min(1.0, missed) * worth);
            }
            next[p.ID] = expected > 0.0 ? Math.Min(MostGain, (kept + moved) / expected) : 1.0;
            _moved += moved;
            Drawn[p.ID] = moved * days;
            Announce(p, wanted * days, kept * days, moved * days, now);
            if (Tell && CompanyPrices.InGroup(p.DevCompany)) { Debug.Log("Supply Chain Contracts: hold app " + p.ID + " usual " + N(usual) + ", wanted " + N(wanted) + ", kept " + N(kept) + ", moved " + N(moved) + ", missed " + N(missed) + ", target " + N(next[p.ID])); }
        }
        _most = Math.Max(_most, exclusive);

        for (int i = 0; i < lines.Count; i++)
        {
            Line line = lines[i];
            double held = Math.Min(0.8, Grip * Standing(line, lines) * line.Reason) * Patience(line, lines, sim, now, days);
            line.Held = held;
            _held[line.Maker + ":" + line.Kind] = held;
            Stay(line, held, days, sim, now);
            if (line.Newest != null)
            {
                if (line.Extra > 0.0) { Add(change, line.Newest.ID, line.Extra); }
                double left = Left(line.Newest, sim, now);
                if (held > 0.0 && left < 1.0) { next[line.Newest.ID] = Math.Min(MostGain, 1.0 - held + held / Math.Max(0.05, left)); }
            }
            if (Tell && held > 0.0 && line.Newest != null && CompanyPrices.InGroup(line.Newest.DevCompany)) { Debug.Log("Supply Chain Contracts: hold system " + line.Newest.ID + " held " + N(held) + ", users " + N(line.Users) + ", extra " + N(line.Extra) + ", usual " + N(Get(_usual, line.Newest.ID, 0.0))); }
        }
        foreach (KeyValuePair<uint, double> c in change)
        {
            double usual = Get(_usual, c.Key, 0.0);
            // In its first days nobody knows yet what a product sells without this rule. Then it changes nothing.
            double factor = usual > 0.0 ? 1.0 + c.Value / usual : 1.0;
            next[c.Key] = Math.Max(0.5, Math.Min(MostGain, factor)) * Get(next, c.Key, 1.0);
        }
        for (int i = 0; i < all.Count; i++) { Set(all[i], next, now, days); }
        _target = next;
        _units.Clear();
        _users.Clear();
        for (int i = 0; i < all.Count; i++)
        {
            _units[all[i].ID] = all[i].UnitSum;
            if (IsSystem(all[i])) { _users[all[i].ID] = all[i].Userbase; }
        }
    }

    private double HeldBy(Line line)
    {
        double held;
        return _held.TryGetValue(line.Maker + ":" + line.Kind, out held) ? held : 0.0;
    }

    // How big and how well known a maker is, from 0 to 1. Friends and colleagues use the same system, and everybody has heard of it.
    // Half of the market is as big as it gets. Known is what the game calls market recognition.
    private static double Standing(Line line, List<Line> lines)
    {
        if (line.Newest == null) { return 0.0; }
        double all = 0.0;
        for (int i = 0; i < lines.Count; i++) { if (lines[i].Kind == line.Kind) { all += lines[i].Users; } }
        double size = PartChoice.Clamp(2.0 * line.Users / Math.Max(1.0, all));
        double known = PartChoice.Clamp(line.Newest.DevCompany.GetReputation(line.Newest.Category));
        return (size + known) / 2.0;
    }

    private static string N(double x)
    {
        return x.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static double Months(SDateTime from, SDateTime to)
    {
        return Math.Max(0, (to.Year - from.Year) * 12 + to.Month - from.Month);
    }

    private static void Add(Dictionary<uint, double> to, uint key, double more)
    {
        to[key] = Get(to, key, 0.0) + more;
    }

    private double Rivals(List<SoftwareProduct> same, SoftwareProduct not, SoftwareProduct system, Dictionary<SoftwareProduct, HashSet<SoftwareProduct>> runs, SDateTime now)
    {
        double sum = 0.0;
        for (int i = 0; i < same.Count; i++) { if (same[i] != not && runs[same[i]].Contains(system)) { sum += Appeal(same[i], now); } }
        return sum;
    }

    // Systems nobody uses any more do not count
    private static bool OnlyOn(HashSet<SoftwareProduct> systems, uint maker)
    {
        bool any = false;
        foreach (SoftwareProduct s in systems)
        {
            if (s == null || s.Userbase <= 0) { continue; }
            if (s.DevCompany == null || Hold.Who(s.DevCompany) != maker) { return false; }
            any = true;
        }
        return any;
    }

    private static Line AnyOf(List<Line> lines, uint maker, HashSet<SoftwareProduct> systems)
    {
        Line best = null;
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Maker == maker && lines[i].Newest != null && RunsOn(systems, lines[i]) && (best == null || lines[i].Users > best.Users)) { best = lines[i]; }
        }
        return best;
    }

    // The app people on another system buy instead. An older version of the same app counts too.
    private double Best(List<SoftwareProduct> same, SoftwareProduct not, Line line, Dictionary<SoftwareProduct, HashSet<SoftwareProduct>> runs, SDateTime now)
    {
        double best = 0.0;
        for (int i = 0; i < same.Count; i++) { if (same[i] != not && RunsOn(runs[same[i]], line)) { best = Math.Max(best, Appeal(same[i], now)); } }
        return best;
    }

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
        double factor = followers > 0.0 && followers >= Get(_usual, p.ID, 0.0) * 0.8 ? Math.Max(Least, wanted) : _part.ContainsKey(p.ID) ? Solve(wanted, _part[p.ID], 1.0, 0.0) : Solve(wanted, Share(p, now), old, IsSystem(p) ? p.OSSalesBoost : 0.0);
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

    // Other companies with a system of their own. They always make their apps for it, and keep the next version of a popular one to themselves if they expect to earn more that way.
    private void Choose(MarketSimulation sim, SDateTime now, List<Line> lines, Dictionary<SoftwareProduct, HashSet<SoftwareProduct>> runs, Dictionary<SoftwareCategory, List<SoftwareProduct>> kinds)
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
                    if (s != null && (now - s.Release).Year < Years && project.Type.SupportsOS(lines[j].Kind) && SoftwareType.OSDependenciesMet(s, project.Features)) { own.Add(s); }
                }
                // Their own system may come out while they are still working on the app, so they ask again every day
                if (own.Count == 0) { continue; }
                still.Add(project);
                List<SoftwareProduct> on = new List<SoftwareProduct>(project.OSs);
                for (int j = 0; j < own.Count; j++) { if (!on.Contains(own[j])) { on.Add(own[j]); } }
                project.OSs = on.ToArray();
                // Without an earlier version they go by the last app of this kind they made
                SoftwareProduct last = project.SequelTo;
                for (int j = 0; last == null && j < ai.Products.Count; j++) { if (ai.Products[ai.Products.Count - 1 - j].Category == project.Category) { last = ai.Products[ai.Products.Count - 1 - j]; } }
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
                        ai.Name + " is working on " + project.Name + " (" + Press.Type(project.Type.Name) + "), which will only run on its own systems. Everybody else has to switch or find something else. It should be out in " + project.ReleaseDate.RealYear + ".");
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
                for (int i = 0; i < lines.Count; i++) { if (lines[i].Maker == Hold.Who(p.DevCompany) && lines[i].Newest != null && p.Type.SupportsOS(lines[i].Kind)) { systems.Add(lines[i].Newest); } }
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
    private void Commission(MarketSimulation sim, SDateTime now, List<Line> lines, Dictionary<SoftwareProduct, HashSet<SoftwareProduct>> runs, Dictionary<SoftwareCategory, List<SoftwareProduct>> kinds)
    {
        foreach (SimulatedCompany ai in sim.Companies.Values)
        {
            if (ai.Bankrupt || ai.IsPlayerOwned(true) || !Believes(ai)) { continue; }
            Line line = null;
            for (int i = 0; i < lines.Count; i++) { if (lines[i].Maker == Hold.Who(ai) && lines[i].Newest != null && (now - lines[i].Newest.Release).Year < 3 && (line == null || lines[i].Users > line.Users)) { line = lines[i]; } }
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
    private bool Pays(MarketSimulation sim, SDateTime now, SoftwareProduct last, SimulatedCompany ai, List<SoftwareProduct> own, List<Line> lines, Dictionary<SoftwareProduct, HashSet<SoftwareProduct>> runs, Dictionary<SoftwareCategory, List<SoftwareProduct>> kinds, double belief)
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
            p.Name + " only runs on the systems of " + maker + ". About " + moved.ToString("N0", c) + " people a month buy one because of it. Another " + Math.Max(0.0, wanted - kept - moved).ToString("N0", c) + " would like the app, but keep the system they have.");
    }

    public string Summary()
    {
        return "exclusive apps at most " + _most + ", others chose it " + _yes + " of " + (_yes + _no) + " times (of " + _looked + " apps of system makers), opened up " + _opened + ", had " + _asked + " made for it, bought a system for an app " + N(_moved) + ", stayed for one " + N(_stayed) + ", bought the next version " + N(_renewed);
    }

    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCAPPS1");
        foreach (KeyValuePair<uint, double> w in _wrote) { text.Append("\nW|").Append(w.Key).Append('|').Append(w.Value.ToString("R", c)).Append('|').Append(Get(_own, w.Key, 1.0).ToString("R", c)).Append('|').Append(Get(_target, w.Key, 1.0).ToString("R", c)); }
        foreach (KeyValuePair<uint, double> u in _usual) { text.Append("\nU|").Append(u.Key).Append('|').Append(u.Value.ToString("R", c)); }
        foreach (KeyValuePair<uint, double> u in _reach) { text.Append("\nR|").Append(u.Key).Append('|').Append(u.Value.ToString("R", c)).Append('|').Append(Get(_reachLast, u.Key, u.Value).ToString("R", c)); }
        foreach (KeyValuePair<string, double> p in _patience) { if (p.Value < 1.0) { text.Append("\nP|").Append(p.Key).Append('|').Append(p.Value.ToString("R", c)); } }
        foreach (KeyValuePair<string, double> h in _held) { if (h.Value > 0.0) { text.Append("\nH|").Append(h.Key).Append('|').Append(h.Value.ToString("R", c)); } }
        foreach (string name in _chosen) { text.Append("\nC|").Append(name); }
        foreach (SimulatedCompany.ProductPrototype project in _seen) { if (project.DevCompany != null) { text.Append("\nS|").Append(project.DevCompany.ID).Append(':').Append(project.Name); } }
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
                uint id = uint.Parse(f[1], c);
                _wrote[id] = double.Parse(f[2], c);
                _own[id] = double.Parse(f[3], c);
                _target[id] = double.Parse(f[4], c);
            }
            if (f[0] == "U" && f.Length == 3) { _usual[uint.Parse(f[1], c)] = double.Parse(f[2], c); }
            if (f[0] == "R" && f.Length == 4)
            {
                _reach[uint.Parse(f[1], c)] = double.Parse(f[2], c);
                _reachLast[uint.Parse(f[1], c)] = double.Parse(f[3], c);
            }
            if (f[0] == "P" && f.Length == 3) { _patience[f[1]] = double.Parse(f[2], c); }
            if (f[0] == "H" && f.Length == 3) { _held[f[1]] = double.Parse(f[2], c); }
            if (f[0] == "C") { _chosen.Add(lines[i].Substring(2)); }
            if (f[0] == "S") { _decided.Add(lines[i].Substring(2)); }
            if (f[0] == "T" && f.Length == 2) { _told.Add(uint.Parse(f[1], c)); }
            if (f[0] == "M" && f.Length == 3) { Drawn[uint.Parse(f[1], c)] = double.Parse(f[2], c); }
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
