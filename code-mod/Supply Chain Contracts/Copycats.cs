using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// A company that decided to make its own version of something that earns a lot
public class CopyPlan
{
    public uint CompanyID;
    public string Type;
    public string Category;
    // Whose success it saw
    public uint LeaderID;
    public int Decided;
    // Days it tried to start
    public int Tries;
    // What the company normally makes, while its list is set to the copy. Otherwise null.
    public string Usual;
    // A maker that brings out a new version because somebody copies it
    public bool Answer;
    // A maker of systems that wants an app only its own system has
    public bool Own;
    // The leader of a business market that replaces its ageing product in time
    public bool Keep;
    // A company that once led a business market and wants it back
    public bool Back;
}

// What a company once had of a business market
public class FormerLead
{
    public double Most;
    // Months in which it last tried to win the market back, and how often it did
    public int Tried;
    public int Times;
}

// The game's companies start products where the fewest are planned and never look at who earns what.
// Here the richest ones look at which parts and tools bring in a lot, and now and then one of them makes its own.
// The game then does the rest: normal costs, quality, technology and development time.
public class Copycats
{
    public bool On = true;
    // Only this many of the richest companies have the means
    public int Richest = 10;
    // and only with this many times what a normal product earns in the bank
    public double Capital = 3.0;
    // How long they expect a copy to sell, in years
    public double Years = 2.0;
    // How likely a company with perfect business sense goes for a copy that would earn twice as much as a normal product
    public double Nerve = 0.3;
    // Whether a copied company brings out a new version
    public bool Answers = true;
    // How likely a company rushes a copy that would otherwise come a year too late
    public double Rush = 0.4;
    // Whether a sudden success is noticed before the yearly look
    public bool Quick = true;
    // Months in which a copy is after customers more than after money
    public int NewFor = 24;

    // How likely a leader with perfect business sense starts a new version in a month, once its product is this old. 0: never.
    public double Defence = 0.25;
    // In months. Making the new version takes years as well, so a leader that waits until the old one is outdated is too late.
    public double DefendAfter = 18.0;
    // Whether a leader keeps its next free project for the new version. Otherwise it only starts one when it happens to have room.
    public bool DefendFirst = true;
    // The same for a company that lost the lead
    public double Comeback = 0.08;
    private const double Leads = 0.4;      // share of a business market
    private const double Led = 0.5;        // who had this much remembers it
    private const double Lost = 0.3;       // and has lost it below this
    private const int TryAgain = 48;       // months between two attempts
    private const int MostReturns = 3;
    private Dictionary<string, FormerLead> _led = new Dictionary<string, FormerLead>();
    private int _defended, _returned;
    // For the log, in months: leaders with an ageing product, and what kept them from replacing it
    private int _ageing, _poor, _busy, _making, _full;

    private const int LookEvery = 12;      // months between two looks at the same type
    private const int LookAgain = 3;       // or this many, when somebody suddenly earns much more
    private const double Sudden = 1.5;     // this many times what it was at the last look
    private const double RushedTime = 0.7; // of the usual time
    private const double RushedQuality = 0.88;
    private const double SellsFor = 5.0;   // years that companies choose a product
    private const int MostWaiting = 24;    // months until a company without room for a project forgets about it
    private const int MostWaitingOwn = 48; // makers of systems work on one for years
    private const int MostTries = 10;      // days

    // Nobody plans a copy unless it has room for a project within this many months. Some companies work on one product for five years.
    private const int RoomWithin = 12;

    // What a maker earns with a type of product, from users and from other companies, in about a year. Old months fade, so nobody notices a success at once.
    private Dictionary<string, double> _yearly = new Dictionary<string, double>();
    // The same for the last months: what counts for a third less each month
    private Dictionary<string, double> _lately = new Dictionary<string, double>();
    // What a maker seemed to earn when they last looked
    private Dictionary<string, double> _known = new Dictionary<string, double>();
    // What each product had earned a month ago
    private Dictionary<uint, double> _before = new Dictionary<uint, double>();
    private Dictionary<string, int> _looked = new Dictionary<string, int>();
    private List<CopyPlan> _plans = new List<CopyPlan>();
    private int _planned, _started, _dropped, _answers, _rushed, _own;
    // When a company started its last copy of a type
    private Dictionary<string, int> _copied = new Dictionary<string, int>();
    private double _normal;
    // The usual lists are back for a moment, because the game is saving
    private bool _paused = false;

    public void Clear()
    {
        _yearly.Clear();
        _lately.Clear();
        _known.Clear();
        _before.Clear();
        _looked.Clear();
        _plans.Clear();
        _copied.Clear();
        _paused = false;
        _led.Clear();
        _defended = _returned = _ageing = _poor = _busy = _making = _full = 0;
        _normal = 0.0;
        _planned = _started = _dropped = _answers = _rushed = _own = 0;
    }

    public string Summary()
    {
        return "copies planned " + _planned + ", started " + _started + ", dropped " + _dropped + ", waiting " + _plans.Count + ", answers " + _answers + ", rushed " + _rushed + ", apps for an own system " + _own + ", leads defended " + _defended + ", comebacks started " + _returned
            + ", months of ageing leaders " + _ageing + " (making one " + _making + ", other plan " + _busy + ", poor " + _poor + ", no room " + _full + ")";
    }

    private static int MonthOf(SDateTime time)
    {
        return time.Year * 12 + time.Month;
    }

    private static string Key(uint maker, string type)
    {
        return maker + "|" + type;
    }

    // The player and their subsidiaries count as one maker
    private static Company Maker(SoftwareProduct part)
    {
        // Before a new game starts there is no player yet
        Company player = GameSettings.Instance.MyCompany;
        return player != null && CompanyPrices.InGroup(part.DevCompany) ? player : part.DevCompany;
    }

    // Called when the links hold the month that just ended
    public void OnMonth(MarketSimulation sim, SDateTime now, List<SupplyLink> links)
    {
        if (!On) { return; }
        List<string> keys = new List<string>(_yearly.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            _yearly[keys[i]] *= 11.0 / 12.0;
            if (_yearly[keys[i]] < 1000.0) { _yearly.Remove(keys[i]); }
        }
        keys = new List<string>(_lately.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            _lately[keys[i]] *= 2.0 / 3.0;
            if (_lately[keys[i]] < 1000.0) { _lately.Remove(keys[i]); }
        }
        // Only what other companies can build on
        HashSet<string> types = new HashSet<string>();
        for (int i = 0; i < links.Count; i++) { types.Add(links[i].PartType); }
        Dictionary<uint, double> current = new Dictionary<uint, double>();
        foreach (SoftwareProduct product in sim.GetAllProducts(false))
        {
            if (product.IsMock || product.InHouse || product.DevCompany == null || product.Type == null || !types.Contains(product.Type.Name)) { continue; }
            double earned = Earned(product);
            current[product.ID] = earned;
            double last = 0.0;
            // Older products only count from the first month we see them
            if (!_before.TryGetValue(product.ID, out last) && SDateTime.GetMonths(product.Release, now) > 1.5f) { continue; }
            if (earned <= last) { continue; }
            string key = Key(Maker(product).ID, product.Type.Name);
            double sum;
            _yearly.TryGetValue(key, out sum);
            _yearly[key] = sum + earned - last;
            _lately.TryGetValue(key, out sum);
            _lately[key] = sum + earned - last;
        }
        _before = current;
        // Everybody who earns something with a type, by type
        Dictionary<string, List<string>> earners = new Dictionary<string, List<string>>();
        foreach (string key in _yearly.Keys)
        {
            string type = key.Substring(key.IndexOf('|') + 1);
            List<string> all;
            if (!earners.TryGetValue(type, out all)) { earners[type] = all = new List<string>(); }
            all.Add(key);
        }
        double normal = NormalProduct(sim, now);
        _normal = normal;
        if (normal <= 0.0) { return; }
        int month = MonthOf(now);
        WatchBusinesses(sim, now, month);
        foreach (KeyValuePair<string, List<string>> type in earners)
        {
            int last;
            if (_looked.TryGetValue(type.Key, out last) && month - last < LookEvery && !(Quick && month - last >= LookAgain && Surprise(type.Value, normal))) { continue; }
            List<SoftwareProduct> examples = new List<SoftwareProduct>();
            List<double> money = new List<double>();
            for (int i = 0; i < type.Value.Count; i++)
            {
                SoftwareProduct newest = Newest(sim, type.Value[i]);
                if (newest == null) { continue; }
                examples.Add(newest);
                // They share the customers with everybody who is already working on one
                money.Add(Pace(type.Value[i]) * Years * 2.0 / (2.0 + Coming(sim, type.Key)));
            }
            bool asked;
            SoftwareProduct example;
            SimulatedCompany copier = Who(sim, now, examples, money, normal, out asked, out example);
            // When all of them are busy, they look again next month
            if (asked)
            {
                _looked[type.Key] = month;
                for (int i = 0; i < type.Value.Count; i++) { _known[type.Value[i]] = Pace(type.Value[i]); }
            }
            if (copier == null) { continue; }
            CopyPlan plan = new CopyPlan();
            plan.CompanyID = copier.ID;
            plan.Type = type.Key;
            plan.Category = example.Category.Name;
            plan.LeaderID = Maker(example).ID;
            plan.Decided = month;
            _plans.Add(plan);
            _planned++;
        }
    }

    // What a maker earns with a type in a year. A new success counts before a year is over, but only half: a product sells best when it is new.
    private double Pace(string key)
    {
        double year = _yearly[key];
        double now;
        if (!Quick || !_lately.TryGetValue(key, out now)) { return year; }
        return Math.Max(year, 0.5 * (year + 4.0 * now));
    }

    // Somebody earns much more than when they last looked, and it is worth looking at
    private bool Surprise(List<string> makers, double normal)
    {
        for (int i = 0; i < makers.Count; i++)
        {
            double before;
            _known.TryGetValue(makers[i], out before);
            double now = Pace(makers[i]);
            if (now * Years > normal && now > Sudden * before) { return true; }
        }
        return false;
    }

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

    // How much of a maker's customers a newcomer expects to win. Half when both are equally known. Few leave a famous maker, many leave one they hardly know.
    private static double Winnable(Company newcomer, Company maker, SoftwareType type)
    {
        CompanyNames names = SupplyLedger.Instance.Choice.Names;
        double ours = 0.25 + names.Of(newcomer, type);
        return ours / (ours + 0.25 + names.Of(maker, type));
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
                uint maker = uint.Parse(f[0], CultureInfo.InvariantCulture);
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

    private static void Tell(SimulatedCompany ai, CopyPlan plan, int year)
    {
        string market = Press.Market(plan.Type, plan.Category);
        if (plan.Back)
        {
            SupplyLedger.Instance.News.Hear("back", Newspaper.Section.Industry, 0.4 + 0.5 * Press.Size(ai.Money), ai, null, ai.Name + " wants its old customers back",
                ai.Name + " once led the market for " + market + ". It is working on a new product to win it back, due in " + year + ".");
            return;
        }
        SupplyLedger.Instance.News.Hear("lead", Newspaper.Section.Industry, 0.4 + 0.5 * Press.Size(ai.Money), ai, null, ai.Name + " defends its lead in " + market,
            ai.Name + " sells more " + market + " to businesses than anybody else and wants to keep it that way. Its next product should be out in " + year + ".");
    }

    // A maker of systems wants an app of its own for them. It needs the same money as for a copy, and makes it as soon as it has finished something else.
    public bool Commission(MarketSimulation sim, SDateTime now, SimulatedCompany ai, string type, string category)
    {
        if (ai.Bankrupt || !ai.Autonomous || ai.IsPlayerOwned(true) || ai.IsSubsidiary() || Busy(ai) || Working(ai, type) != null) { return false; }
        double normal = _normal > 0.0 ? _normal : NormalProduct(sim, now);
        if (normal <= 0.0 || ai.Money < Capital * normal) { return false; }
        CopyPlan plan = new CopyPlan();
        plan.CompanyID = plan.LeaderID = ai.ID;
        plan.Type = type;
        plan.Category = category;
        plan.Decided = MonthOf(now);
        plan.Own = true;
        _plans.Add(plan);
        return true;
    }

    // The newest product behind a maker's income, to see what kind it is
    private static SoftwareProduct Newest(MarketSimulation sim, string key)
    {
        SoftwareProduct newest = null;
        foreach (SoftwareProduct product in sim.GetAllProducts(false))
        {
            if (product.IsMock || product.InHouse || product.Type == null || product.Category == null || product.DevCompany == null) { continue; }
            if (Key(Maker(product).ID, product.Type.Name) != key) { continue; }
            if (newest == null || product.Release > newest.Release) { newest = product; }
        }
        return newest;
    }

    // Sales to users and what other companies paid for using it, without what it cost to make
    private static double Earned(SoftwareProduct product)
    {
        return product.Sum - (double)product.UnitSum * product.HardwarePrice;
    }

    // What a product usually earns in its life. Younger ones are still selling.
    private static double NormalProduct(MarketSimulation sim, SDateTime now)
    {
        List<double> sums = new List<double>();
        foreach (SoftwareProduct product in sim.GetAllProducts(false))
        {
            if (product.IsMock || product.InHouse) { continue; }
            int age = (now - product.Release).Year;
            if (age >= 1 && age <= 10) { sums.Add(Earned(product)); }
        }
        if (sums.Count < 10) { return 0.0; }
        sums.Sort();
        return sums[sums.Count / 2];
    }

    // Products of this type that companies are making or have decided to make
    private int Coming(MarketSimulation sim, string type)
    {
        int found = 0;
        foreach (Company company in sim.GetAllCompanies())
        {
            SimulatedCompany ai = company as SimulatedCompany;
            if (ai != null && !ai.Bankrupt && Working(ai, type) != null) { found++; }
        }
        for (int i = 0; i < _plans.Count; i++) { if (_plans[i].Type == type) { found++; } }
        return found;
    }

    private static SimulatedCompany.ProductPrototype Working(SimulatedCompany ai, string type)
    {
        for (int i = 0; i < ai.Releases.Count; i++)
        {
            if (ai.Releases[i].Final == null && ai.Releases[i].Type.Name == type) { return ai.Releases[i]; }
        }
        return null;
    }

    // From rich to less rich, each decides for itself. The first one that goes for it is the only one this time.
    private SimulatedCompany Who(MarketSimulation sim, SDateTime now, List<SoftwareProduct> examples, List<double> money, double normal, out bool asked, out SoftwareProduct example)
    {
        asked = false;
        example = null;
        List<SimulatedCompany> rich = new List<SimulatedCompany>();
        foreach (Company company in sim.GetAllCompanies())
        {
            SimulatedCompany ai = company as SimulatedCompany;
            if (ai == null || ai.Bankrupt || !ai.Autonomous || ai.IsPlayerOwned(true) || ai.IsSubsidiary()) { continue; }
            rich.Add(ai);
        }
        rich.Sort(ByMoney);
        for (int i = 0; i < rich.Count && i < Richest; i++)
        {
            SimulatedCompany ai = rich[i];
            if (ai.Money < Capital * normal) { break; }
            // Whose customers would bring it the most
            double most = 0.0;
            for (int j = 0; j < examples.Count; j++)
            {
                Company maker = Maker(examples[j]);
                if (maker == ai) { continue; }
                double copy = money[j] * Winnable(ai, maker, examples[j].Type);
                if (copy > most) { most = copy; example = examples[j]; }
            }
            double appeal = most / normal;
            if (appeal <= 1.0 || Busy(ai) || Makes(ai, example.Type.Name, now) || !HasRoom(ai, now)) { continue; }
            asked = true;
            double chance = Nerve * GameVersions.BusinessSense(ai) * Math.Min(1.0, appeal - 1.0);
            if (sim.Random.NextDouble() < chance) { return ai; }
        }
        return null;
    }

    private static int ByMoney(SimulatedCompany a, SimulatedCompany b)
    {
        return b.Money.CompareTo(a.Money);
    }

    // It can start something now, or finishes enough of its current work soon
    private static bool HasRoom(SimulatedCompany ai, SDateTime now)
    {
        double room = ai.FocusLeft;
        for (int i = 0; i < ai.Releases.Count && room <= 0.0; i++)
        {
            SimulatedCompany.ProductPrototype project = ai.Releases[i];
            if (SDateTime.GetMonths(now, project.ReleaseDate) <= RoomWithin) { room += ai.Type.GetEffort(project.Type.Name, project.Category.Name); }
        }
        return room > 0.0;
    }

    private bool Busy(SimulatedCompany ai)
    {
        for (int i = 0; i < _plans.Count; i++) { if (_plans[i].CompanyID == ai.ID) { return true; } }
        return false;
    }

    // Already sells a recent one, or is working on it
    private static bool Makes(SimulatedCompany ai, string type, SDateTime now)
    {
        if (Working(ai, type) != null) { return true; }
        for (int i = 0; i < ai.Products.Count; i++)
        {
            if (ai.Products[i].Type.Name == type && (now - ai.Products[i].Release).Year < 3) { return true; }
        }
        return false;
    }

    // The game lets companies start projects before this is called
    public void OnDay(MarketSimulation sim, SDateTime now)
    {
        for (int i = _plans.Count - 1; i >= 0; i--)
        {
            CopyPlan plan = _plans[i];
            SimulatedCompany ai = Get(sim, plan.CompanyID);
            SimulatedCompany.ProductPrototype project = ai == null ? null : Working(ai, plan.Type);
            // Their next project is promised to this
            bool first = plan.Own || plan.Keep && DefendFirst;
            bool over = !On && !plan.Own || ai == null || ai.Bankrupt || !ai.Autonomous || ai.IsPlayerOwned(true);
            if (!over && project == null && plan.Tries < MostTries && MonthOf(now) - plan.Decided < (first ? MostWaitingOwn : MostWaiting))
            {
                // Once there is room for a project, the next one it starts is the copy
                if (ai.FocusLeft > 0f || first)
                {
                    if (plan.Usual == null || !IsNarrow(ai, plan)) { Narrow(ai, plan); }
                    if (ai.FocusLeft > 0f) { plan.Tries++; }
                }
                else { Restore(ai, plan); }
                continue;
            }
            if (ai != null) { Restore(ai, plan); }
            _plans.RemoveAt(i);
            if (over || project == null)
            {
                if (plan.Answer || plan.Own) { continue; }
                _dropped++;
                string why = ai == null || ai.Bankrupt ? "company gone" : (over ? "bought by the player" : (plan.Tries >= MostTries ? "could not start" : "no room"));
                Debug.Log("Supply Chain Contracts: copy dropped, " + plan.Type + ", " + why + " after " + (MonthOf(now) - plan.Decided) + " months");
                continue;
            }
            if (plan.Own)
            {
                _own++;
                Debug.Log("Supply Chain Contracts: own app " + plan.Type + " by " + ai.ID + " out in " + project.ReleaseDate.RealYear);
                continue;
            }
            if (plan.Keep || plan.Back)
            {
                if (plan.Back) { _returned++; }
                else { _defended++; }
                Debug.Log("Supply Chain Contracts: " + (plan.Back ? "comeback " : "defence ") + plan.Category + " by " + ai.ID + " out in " + project.ReleaseDate.RealYear);
                Tell(ai, plan, project.ReleaseDate.RealYear);
                continue;
            }
            if (plan.Answer)
            {
                _answers++;
                Debug.Log("Supply Chain Contracts: answer " + plan.Type + " by " + ai.ID + " out in " + project.ReleaseDate.RealYear);
                continue;
            }
            _started++;
            Hurry(sim, now, ai, plan, project);
            _copied[Key(ai.ID, plan.Type)] = MonthOf(now);
            Defend(sim, now, plan);
            Debug.Log("Supply Chain Contracts: copy " + plan.Type + " by " + ai.ID + " of " + plan.LeaderID + " out in " + project.ReleaseDate.RealYear);
            Tell(sim, ai, plan, project.ReleaseDate.RealYear);
        }
    }

    // Who is copied has to know. Everybody else reads it in the newspaper.
    private static void Tell(MarketSimulation sim, SimulatedCompany copier, CopyPlan plan, int year)
    {
        Company player = GameSettings.Instance.MyCompany;
        string type = Press.Type(plan.Type);
        if (player != null && plan.LeaderID == player.ID)
        {
            NotificationManager.AddNotification(copier.Name + " saw how much you earn with your " + type + " and is making its own. It should be out in " + year + ".", Icons.Name, NotificationManager.NotificationType.Warning);
            return;
        }
        Company leader = sim.GetCompany(plan.LeaderID);
        if (leader == null) { return; }
        SupplyLedger.Instance.News.Hear("copy", Newspaper.Section.Industry, 0.5 + 0.5 * Press.Size(leader.Money), copier, leader, copier.Name + " goes after " + leader.Name,
            leader.Name + " earns well with its " + type + ", and " + copier.Name + " has noticed. It is making one of its own, due in " + year + ".");
    }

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
        foreach (KeyValuePair<string, FormerLead> l in _led) { text.Append("\nF|").Append(l.Key).Append('|').Append(l.Value.Most.ToString("R", c)).Append('|').Append(l.Value.Tried).Append('|').Append(l.Value.Times); }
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
            if (f[0] == "Y" && f.Length == 4) { _yearly[f[1] + "|" + f[2]] = double.Parse(f[3], c); }
            if (f[0] == "R" && f.Length == 4) { _lately[f[1] + "|" + f[2]] = double.Parse(f[3], c); }
            if (f[0] == "K" && f.Length == 4) { _known[f[1] + "|" + f[2]] = double.Parse(f[3], c); }
            if (f[0] == "B" && f.Length == 3) { _before[uint.Parse(f[1], c)] = double.Parse(f[2], c); }
            if (f[0] == "L" && f.Length == 3) { _looked[f[1]] = int.Parse(f[2], c); }
            if (f[0] == "M" && f.Length == 4) { _copied[f[1] + "|" + f[2]] = int.Parse(f[3], c); }
            if (f[0] == "F" && f.Length == 7)
            {
                FormerLead lead = new FormerLead();
                lead.Most = double.Parse(f[4], c);
                lead.Tried = int.Parse(f[5], c);
                lead.Times = int.Parse(f[6], c);
                _led[f[1] + "|" + f[2] + "|" + f[3]] = lead;
            }
            if (f[0] != "P" || f.Length < 8) { continue; }
            CopyPlan p = new CopyPlan();
            p.CompanyID = uint.Parse(f[1], c);
            p.Type = f[2];
            p.Category = f[3];
            p.LeaderID = uint.Parse(f[4], c);
            p.Decided = int.Parse(f[5], c);
            p.Tries = int.Parse(f[6], c);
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
