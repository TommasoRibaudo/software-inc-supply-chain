using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The game picks parts by technology only and ignores their quality. At the end of the day a company starts a project,
// this compares the parts it could have licensed, swaps in the one worth most to it, and lets the parts change the quality of the result.
public class PartChoice
{
    // What a company expects a better part to add to its sales: a perfect part instead of a useless one is worth this share of them
    public double Worth = 0.2;
    // How much the parts really change a product's quality
    public double Effect = 0.15;
    // How strongly companies with little business sense follow the popular choice
    public double Fame = 0.1;
    // How far above the average part companies usually pick. Only parts better than that help, so the whole market does not drift upwards.
    public double UsualGap = StartGap;

    public const double StartGap = 0.06;       // measured in test matches

    // All tools of a product together ask at most this share of its sales
    public double TopShare = 0.08;
    // How much more than the cheapest a great computer part costs, in standard components
    public double PriceRise = 0.6;

    // The player's normal price for a computer part is at least this many times what it costs to make
    public double MinMargin = 1.2;

    // Companies want different things. How far budget makers care less and premium makers care more about quality, 0 to 1.
    public double Focus = 0.9;
    // How much a maker they already work with is worth to a loyal company, on the same scale as Worth
    public double Loyal = 0.08;
    // How much better or worse one maker's products suit a company's way of working
    public double Fit = 0.08;

    // A subsidiary that prefers our parts only looks at a rival's when it is this much better
    public double Better = 0.15;
    // and accepts ours when it is at most this many years behind the newest technology
    public int Behind = 2;

    // What the player asks for their own products
    public CompanyPrices Prices = new CompanyPrices();
    // How well makers are known, and how much buyers mind a price that is too high for the maker's name, on the same scale as Worth
    public CompanyNames Names = new CompanyNames();
    public double NameFeel = 0.6;
    // With this many other makers to choose from, buyers mind a high price from a small name fully. With none they have to take what there is.
    public double Crowded = 3.0;
    private double _crowd = 1.0;
    // How used companies are to a maker's products
    public Hold Habits = new Hold();
    // Only for testing: whether other companies may choose Extortion
    public bool Raises = true;
    // Other companies choose their own prices
    public bool Thinkers = true;
    private Dictionary<uint, SDateTime> _thought = new Dictionary<uint, SDateTime>();
    private int[] _aiModes = new int[CompanyPrices.Count];
    // Only for the log: the same by number of other makers (0, 1, 2, 3 to 4, 5 or more), and what each price would have earned there compared with Normal
    private const int Crowds = 5;
    private int[,] _crowdModes = new int[Crowds, CompanyPrices.Count];
    private double[,] _crowdIncome = new double[Crowds, CompanyPrices.Count];
    private int[] _crowdCount = new int[Crowds];
    private const int ThoughtsADay = 8;

    // The game plans a project around the newest part, so companies also look at parts this many years behind it. Otherwise the newest maker has no rivals.
    public int LookBack = 2;
    // What a year of older technology costs them, on the same scale
    public double YearBehind = 0.1;
    // How much companies mind a computer part priced above the usual, or like one below it. Per standard part price, on the same scale as Worth.
    public double PriceFeel = 0.2;
    // The forecast asks projects that started at most this many months ago
    public double AskMonths = 12.0;
    // Only for testing: ask all prices every month and add up the answers
    public bool Survey = false;
    private double[] _surveyPicks = new double[CompanyPrices.Count];
    private double[] _surveyIncome = new double[CompanyPrices.Count];
    private int[] _surveyBest = new int[CompanyPrices.Count];
    private double[] _unitIncome = new double[CompanyPrices.Count];
    private int[] _unitBest = new int[CompanyPrices.Count];
    private double[] _unitPicks = new double[CompanyPrices.Count];
    private double _nameSum;
    private int _nameCount;
    private int _undercut;
    private int _unitChosen, _unitOlder;
    private double _unitWorth;
    // What a project needed before an older part held it back
    private Dictionary<SimulatedCompany.ProductPrototype, Dictionary<string, TechLevel>> _needed = new Dictionary<SimulatedCompany.ProductPrototype, Dictionary<string, TechLevel>>();

    private const double Reach = 0.25;         // this much better than average is as good as it gets for the price

    private const int MaxAge = 5;              // years, the game's own limit
    private const double MaxFeeShare = 0.25;   // of expected sales
    private const double Misjudge = 0.15;      // error in judging quality without any business sense

    private HashSet<SimulatedCompany.ProductPrototype> _seen = new HashSet<SimulatedCompany.ProductPrototype>();
    private HashSet<SimulatedCompany.ProductPrototype> _before = new HashSet<SimulatedCompany.ProductPrototype>();   // the same, a day earlier
    private MarketSimulation _sim;
    private List<SoftwareProduct> _all;
    private Dictionary<SoftwareType, double> _typicalSales = new Dictionary<SoftwareType, double>();

    private List<SoftwareProduct> _market = new List<SoftwareProduct>();   // all parts of one type on sale

    private int _projects, _parts, _withChoice, _swapped, _best, _ours, _refused, _noOther, _chosen;
    private double _shift;

    public string Summary()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        return "projects " + _projects + ", parts " + _parts + ", with a choice " + _withChoice + ", swapped " + _swapped + ", best taken " + _best + ", own parts by policy " + _ours + ", chose the player " + _chosen + ", refused by the player " + _refused + ", without another option " + _noOther
            + (Survey ? ", survey picks " + _surveyPicks[1].ToString("0.0", c) + " " + _surveyPicks[0].ToString("0.0", c) + " " + _surveyPicks[2].ToString("0.0", c)
            + " income " + _surveyIncome[1].ToString("0.0", c) + " " + _surveyIncome[0].ToString("0.0", c) + " " + _surveyIncome[2].ToString("0.0", c) + " best " + _surveyBest[1] + " " + _surveyBest[0] + " " + _surveyBest[2]
            + " unit " + _unitIncome[1].ToString("0.0", c) + " " + _unitIncome[0].ToString("0.0", c) + " " + _unitIncome[2].ToString("0.0", c) + " unitbest " + _unitBest[1] + " " + _unitBest[0] + " " + _unitBest[2]
            + " unitpicks " + _unitPicks[1].ToString("0.0", c) + " " + _unitPicks[0].ToString("0.0", c) + " " + _unitPicks[2].ToString("0.0", c) + " real " + _unitChosen + " older " + _unitOlder + " worth " + _unitWorth.ToString("0.0", c) + " name " + (_nameSum / Math.Max(1, _nameCount)).ToString("0.00", c) : "")
            + ", rivals' prices " + _aiModes[1] + " " + _aiModes[0] + " " + _aiModes[2] + " " + _aiModes[4] + ", undercut " + _undercut + ", prices by crowd" + CrowdText()
            + ", average quality change " + (_projects == 0 ? 0.0 : _shift / _projects).ToString("0.0000", c);
    }

    public void OnMonth()
    {
        if (!Survey) { return; }
        List<SoftwareProduct> all = new List<SoftwareProduct>(_sim.GetAllProducts(false));
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].DevCompany != GameSettings.Instance.MyCompany || !CompanyPrices.CanSet(all[i])) { continue; }
            Forecast f = Ask(all[i]);
            _nameSum += f.Name;
            _nameCount++;
            int top = 0;
            for (int m = 1; m < CompanyPrices.Count; m++) { if (f.Income[m] > f.Income[top]) { top = m; } }
            if (f.Income[top] > 0.0) { _surveyBest[top]++; }
            if (f.Income[top] > 0.0 && f.PerUnit) { _unitBest[top]++; }
            for (int m = 0; m < CompanyPrices.Count; m++)
            {
                _surveyPicks[m] += f.Picks[m];
                _surveyIncome[m] += f.Income[m] / 1000000.0;
                if (f.PerUnit) { _unitIncome[m] += f.Income[m] / 1000000.0; }
                if (f.PerUnit) { _unitPicks[m] += f.Picks[m]; }
            }
        }
    }

    public void ForgetThoughts()
    {
        _thought.Clear();
    }

    // When each product's price was last thought about. After a year that does not matter any more.
    public string SaveThoughts()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        SDateTime now = SDateTime.Now();
        string text = "SCTHINK1";
        foreach (KeyValuePair<uint, SDateTime> t in _thought)
        {
            if (SDateTime.GetMonths(t.Value, now) < 12f) { text += "|" + t.Key.ToString(c) + ":" + t.Value.Day.ToString(c) + ":" + t.Value.Month.ToString(c) + ":" + t.Value.Year.ToString(c); }
        }
        return text;
    }

    public void LoadThoughts(string text)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] all = text.Split('|');
        if (all[0] != "SCTHINK1") { return; }
        for (int i = 1; i < all.Length; i++)
        {
            string[] f = all[i].Split(':');
            if (f.Length == 4) { _thought[uint.Parse(f[0], c)] = new SDateTime(0, 0, int.Parse(f[1], c), int.Parse(f[2], c), int.Parse(f[3], c)); }
        }
    }

    // Projects that already run keep their parts and quality
    public void Start(MarketSimulation sim)
    {
        _sim = sim;
        _projects = _parts = _withChoice = _swapped = _best = _ours = _refused = _noOther = _chosen = 0;
        _shift = 0.0;
        _seen.Clear();
        _before.Clear();
        _needed.Clear();
        _aiModes = new int[CompanyPrices.Count];
        _crowdModes = new int[Crowds, CompanyPrices.Count];
        _crowdIncome = new double[Crowds, CompanyPrices.Count];
        _crowdCount = new int[Crowds];
        _undercut = 0;
        foreach (Company company in _sim.GetAllCompanies())
        {
            SimulatedCompany ai = company as SimulatedCompany;
            if (ai == null) { continue; }
            for (int i = 0; i < ai.Releases.Count; i++) { _seen.Add(ai.Releases[i]); }
        }
    }

    public void OnDay(SDateTime now)
    {
        HashSet<SimulatedCompany.ProductPrototype> current = new HashSet<SimulatedCompany.ProductPrototype>();
        _all = null;
        _typicalSales.Clear();
        Names.Forget();
        Habits.Forget();
        if (Thinkers) { ThinkAboutPrices(now); }
        RememberNames(now);
        foreach (Company company in _sim.GetAllCompanies())
        {
            SimulatedCompany ai = company as SimulatedCompany;
            if (ai == null) { continue; }
            for (int i = 0; i < ai.Releases.Count; i++)
            {
                SimulatedCompany.ProductPrototype project = ai.Releases[i];
                current.Add(project);
                if (!_seen.Contains(project)) { Decide(ai, project, now); }
            }
        }
        _before = _seen;
        _seen = current;
        _all = null;
        List<SimulatedCompany.ProductPrototype> held = new List<SimulatedCompany.ProductPrototype>(_needed.Keys);
        for (int i = 0; i < held.Count; i++) { if (held[i].Final != null) { _needed.Remove(held[i]); } }
    }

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
            if (maker == null || maker.Bankrupt || part.IsMock || part.InHouse || part.Type == null || (!wanted.Contains(part.Type.Name) && !BusinessCustomers.Buys(part)) || InGroup(maker)) { continue; }
            if ((now - part.Release).Year >= MaxAge) { continue; }
            SDateTime last;
            if (_thought.TryGetValue(part.ID, out last) && SDateTime.GetMonths(last, now) < 12f) { continue; }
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

    private void Record(Forecast f, int chosen)
    {
        double normal = f.Income[CompanyPrices.Normal];
        if (normal <= 0.0) { return; }
        int makers = f.Makers.Count;
        int crowd = makers <= 2 ? makers : (makers <= 4 ? 3 : 4);
        _crowdCount[crowd]++;
        _crowdModes[crowd, chosen]++;
        for (int m = 0; m < CompanyPrices.Count; m++) { _crowdIncome[crowd, m] += Math.Min(5.0, f.Income[m] / normal); }
    }

    private string CrowdText()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        string text = "";
        int[] order = new int[] { CompanyPrices.Cheap, CompanyPrices.Normal, CompanyPrices.Expensive, CompanyPrices.Extortion };
        for (int i = 0; i < Crowds; i++)
        {
            text += (i == 0 ? "" : " /");
            for (int k = 0; k < order.Length; k++) { text += " " + _crowdModes[i, order[k]]; }
            for (int k = 0; k < order.Length; k++) { text += " " + _crowdIncome[i, order[k]].ToString("0.00", c); }
            text += " " + _crowdCount[i];
        }
        return text;
    }

    // Another version of the same thing by the same maker
    private static bool SameLine(SoftwareProduct a, SoftwareProduct b)
    {
        return a != b && !a.IsMock && !a.InHouse && a.DevCompany == b.DevCompany && a.Type == b.Type && a.Category == b.Category;
    }

    private void RememberNames(SDateTime now)
    {
        List<SoftwareProduct> all = new List<SoftwareProduct>(_sim.GetAllProducts(false));
        for (int i = 0; i < all.Count; i++)
        {
            SoftwareProduct part = all[i];
            if (part.IsMock || part.InHouse || part.Type == null || part.DevCompany == null || SupplyLedger.IsFree(part) || !part.Type.Licensable() || (now - part.Release).Year >= MaxAge) { continue; }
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

    // What the projects of a month ago have become
    public List<SoftwareProduct> Released()
    {
        List<SoftwareProduct> found = new List<SoftwareProduct>();
        foreach (SimulatedCompany.ProductPrototype project in _seen) { if (project.Final != null) { found.Add(project.Final); } }
        return found;
    }

    // The project a company just turned into this product. By then the game has taken it off the company's list.
    public SimulatedCompany.ProductPrototype ProjectOf(SoftwareProduct product)
    {
        SimulatedCompany.ProductPrototype project = ProjectOf(product, _seen);
        return project != null ? project : ProjectOf(product, _before);
    }

    private static SimulatedCompany.ProductPrototype ProjectOf(SoftwareProduct product, HashSet<SimulatedCompany.ProductPrototype> projects)
    {
        foreach (SimulatedCompany.ProductPrototype project in projects)
        {
            if (project.Final == product) { return project; }
            if (project.Final != null || project.DevCompany != product.DevCompany || project.Type != product.Type || project.Category != product.Category) { continue; }
            if (project.SWID.HasValue ? project.SWID.Value == product.ID : project.Name == product.Name) { return project; }
        }
        return null;
    }

    private void Decide(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, SDateTime now)
    {
        if (project.Needs == null || project.Needs.Count == 0) { return; }
        if (_all == null) { _all = new List<SoftwareProduct>(_sim.GetAllProducts(false)); }
        bool mayChoose = true;
        int supply = SubsidiarySupply.Free;
        if (ai.IsPlayerOwned(true))
        {
            // The player picked the parts for what they ordered
            SubsidiarySupply rules = SubsidiarySupply.Instance;
            mayChoose = rules != null && !rules.Ordered(ai, project);
            if (rules != null)
            {
                supply = rules.Mode(ai);
                rules.Forget(project);
            }
        }
        double sales = ExpectedSales(ai, project.Type, now);
        Dictionary<string, TechLevel> needed = project.Techs;
        double gap = 0.0;
        List<string> types = new List<string>(project.Needs.Keys);
        for (int i = 0; i < types.Count; i++)
        {
            SoftwareProduct part = project.Needs[types[i]];
            if (part == null) { continue; }
            double sum = 0.0;
            int count = 0;
            _market.Clear();
            SoftwareProduct ours = null;
            List<SoftwareProduct> offers = new List<SoftwareProduct>();
            for (int j = 0; j < _all.Count; j++)
            {
                SoftwareProduct offer = _all[j];
                if (mayChoose && supply != SubsidiarySupply.Free && (ours == null || offer.RealQuality > ours.RealQuality) && IsOurs(offer, types[i], ai, now)
                    && (Fits(offer, types[i], project) || OlderTechs(offer, types[i], project, supply == SubsidiarySupply.Only ? 100 : Behind) != null)) { ours = offer; }
                if (offer != part && !OnOffer(offer, types[i], ai, now)) { continue; }
                sum += offer.RealQuality;
                count++;
                _market.Add(offer);
                if (!Prices.Blocked(offer, ai) && (offer == part || Usable(offer, types[i], project))) { offers.Add(offer); }
            }
            _parts++;
            if (Prices.Blocked(part, ai))
            {
                _refused++;
                SoftwareProduct other = WithoutUs(ai, project, types[i], offers, sales);
                if (other == null) { _noOther++; }
                else
                {
                    if (!Fits(other, types[i], project)) { project.Techs = OlderTechs(other, types[i], project, 100); }
                    Swap(ai, project, types[i], part, other);
                    part = other;
                    offers.Clear();
                }
            }
            if (ours != null)
            {
                SoftwareProduct chosen = ours;
                if (supply == SubsidiarySupply.Prefer)
                {
                    List<SoftwareProduct> clearlyBetter = new List<SoftwareProduct>();
                    clearlyBetter.Add(ours);
                    for (int j = 0; j < offers.Count; j++)
                    {
                        if (offers[j] != ours && offers[j].RealQuality >= ours.RealQuality + Better) { clearlyBetter.Add(offers[j]); }
                    }
                    chosen = Choose(ai, project, types[i], ours, clearlyBetter, sales);
                }
                if (chosen == ours)
                {
                    _ours++;
                    if (!Fits(ours, types[i], project)) { project.Techs = OlderTechs(ours, types[i], project, 100); }
                }
                if (chosen != part)
                {
                    Swap(ai, project, types[i], part, chosen);
                    part = chosen;
                    _swapped++;
                }
            }
            else if (mayChoose && offers.Count > 1)
            {
                SoftwareProduct chosen = Choose(ai, project, types[i], part, offers, sales);
                if (!Fits(chosen, types[i], project))
                {
                    Dictionary<string, TechLevel> older = OlderTechs(chosen, types[i], project, 100);
                    if (older != null) { project.Techs = older; }
                }
                _withChoice++;
                if (chosen != part)
                {
                    Swap(ai, project, types[i], part, chosen);
                    part = chosen;
                    _swapped++;
                }
                if (IsBest(part, offers)) { _best++; }
            }
            if (count > 0) { gap += part.RealQuality - sum / count; }
            if (part.DevCompany == GameSettings.Instance.MyCompany && !InGroup(ai))
            {
                _chosen++;
                double standard = SupplyLedger.PartPrice(project.Category, types[i]);
                if (Survey && standard > 0.0 && project.Price > 0f)
                {
                    _unitChosen++;
                    if (project.Techs != needed) { _unitOlder++; }
                    _unitWorth += sales / project.Price * (Terms(part, _market, ai, standard, types.Count, Prices.Mode(part)).Price * standard - PartOrders.MakingCost(part)) / 1000000.0;
                }
            }
        }
        if (project.Techs != needed) { _needed[project] = needed; }
        gap /= types.Count;
        if (sales >= OwnNews) { TellPress(ai, project, sales); }
        double change = Effect * (gap - UsualGap);
        UsualGap += (gap - UsualGap) * 0.02;
        _projects++;
        _shift += change;
        if (change != 0.0)
        {
            project.SetQuality(project.CodeProgress, project.ArtProgress, Clamp(project.CodeQuality + change), Clamp(project.ArtQuality + change), false);
        }
    }

    // Only about products that are expected to sell this much. Those with a part of the player are news earlier.
    private const double BigNews = 100000000.0;
    private const double OwnNews = 30000000.0;

    // A big product, and the best product of another company in it. One of the player's always counts as the best.
    private static void TellPress(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, double sales)
    {
        SoftwareProduct best = null;
        foreach (KeyValuePair<string, SoftwareProduct> need in project.Needs)
        {
            SoftwareProduct part = need.Value;
            if (part == null || part.IsMock || SupplyLedger.NoMaker(part) || SupplyLedger.IsFree(part) || part.DevCompany == ai || !SupplyLedger.Requires(project.Features, need.Key)) { continue; }
            bool ours = InGroup(part.DevCompany);
            if (best == null || (ours && !InGroup(best.DevCompany)) || (ours == InGroup(best.DevCompany) && part.RealQuality > best.RealQuality)) { best = part; }
        }
        if (best == null || (sales < BigNews && !InGroup(best.DevCompany))) { return; }
        SupplyLedger.Instance.News.Hear("builds", Newspaper.Section.Industry, 0.1 + 0.6 * Press.Size(sales), ai, best.DevCompany, Press.Either(project.SWID.HasValue ? project.SWID.Value : ai.ID, ai.Name + " builds on " + best.Name, best.Name + " will be inside " + project.Name),
            ai.Name + " has begun work on " + project.Name + " (" + Press.Type(project.Type.Name) + "). It is built on " + best.Name + " by " + best.DevCompany.Name + ". Products like this sell for about " + BusinessCustomers.Money(sales) + " in their life.");
    }

    // The part they wanted is not for sale. A modern one from somebody else, or else an older one that holds the product back.
    private SoftwareProduct WithoutUs(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, string type, List<SoftwareProduct> modern, double sales)
    {
        List<SoftwareProduct> others = modern;
        if (others.Count == 0)
        {
            others = new List<SoftwareProduct>();
            for (int i = 0; i < _market.Count; i++)
            {
                if (!Prices.Blocked(_market[i], ai) && OlderTechs(_market[i], type, project, 100) != null) { others.Add(_market[i]); }
            }
        }
        if (others.Count == 0) { return null; }
        SoftwareProduct first = others[0];
        for (int i = 1; i < others.Count; i++) { if (others[i].RealQuality > first.RealQuality) { first = others[i]; } }
        return Choose(ai, project, type, first, others, sales);
    }

    // A third of the companies build for a small budget
    private static bool OnBudget(Company company)
    {
        return Trait(company.ID, 0u) < 1.0 / 3.0;
    }

    // Modern enough, or a little older. An older part holds the technology of the project back.
    private bool Usable(SoftwareProduct offer, string type, SimulatedCompany.ProductPrototype project)
    {
        return Fits(offer, type, project) || OlderTechs(offer, type, project, LookBack) != null;
    }

    // Asks every project that started recently whether it would have picked this product, for each price
    public Forecast Ask(SoftwareProduct part)
    {
        const int Tries = 20;
        SDateTime now = SDateTime.Now();
        string type = part.Type.Name;
        Forecast f = new Forecast();
        f.Picks = new double[CompanyPrices.Count];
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
                for (int i = 0; i < _all.Count; i++)
                {
                    if (_all[i] != part && !OnOffer(_all[i], type, ai, now)) { continue; }
                    market.Add(_all[i]);
                    // Other companies set one price for all their versions. The player sets them one by one.
                    if (_all[i] != part && !(SameLine(_all[i], part) && !InGroup(part.DevCompany)) && !Prices.Blocked(_all[i], ai) && Usable(_all[i], type, project)) { offers.Add(_all[i]); }
                }
                f.Projects++;
                int parts = project.Needs.Count;
                double standard = SupplyLedger.PartPrice(project.Category, type);
                bool component = standard > 0.0;
                if (component) { f.PerUnit = true; }
                for (int i = 0; i < offers.Count; i++)
                {
                    if (InGroup(offers[i].DevCompany) || offers[i].DevCompany == part.DevCompany) { continue; }
                    PartTerms theirs = Terms(offers[i], market, ai, standard, parts, Prices.Mode(offers[i]));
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
                double[] best = new double[Tries];
                for (int t = 0; t < Tries; t++)
                {
                    best[t] = double.MinValue;
                    for (int i = 0; i < offers.Count; i++)
                    {
                        double error = Trait(ai.ID + 7919u * (uint)t, offers[i].ID) - Trait(ai.ID + 7919u * (uint)t, offers[i].ID + 1000003u);
                        double worth = Value(ai, project, offers[i], Terms(offers[i], market, ai, standard, parts, Prices.Mode(offers[i])), standard, sales, error, known, mostUsers);
                        best[t] = Math.Max(best[t], worth);
                    }
                }
                for (int mode = 0; mode < CompanyPrices.Count; mode++)
                {
                    if (mode == CompanyPrices.NotForSale) { continue; }
                    PartTerms ours = Terms(part, market, ai, standard, parts, mode);
                    double pay = component ? ours.Price * standard : ours.Share;
                    f.Low[mode] = Math.Min(f.Low[mode], pay);
                    f.High[mode] = Math.Max(f.High[mode], pay);
                    PartTerms full = Terms(part, market, ai, standard, parts, mode, 1.0);
                    double asked = component ? full.Price * standard : full.Share;
                    f.AskLow[mode] = Math.Min(f.AskLow[mode], asked);
                    f.AskHigh[mode] = Math.Max(f.AskHigh[mode], asked);
                    if (!usable) { continue; }
                    int wins = 0;
                    for (int t = 0; t < Tries; t++)
                    {
                        double error = Trait(ai.ID + 7919u * (uint)t, part.ID) - Trait(ai.ID + 7919u * (uint)t, part.ID + 1000003u);
                        if (Value(ai, project, part, ours, standard, sales, error, known, mostUsers) > best[t]) { wins++; }
                    }
                    double chance = (double)wins / Tries;
                    f.Picks[mode] += chance;
                    // Without another option they deal with anyone
                    if (offers.Count > 0) { chance *= f.Trust[mode]; }
                    // Computer parts have to be made
                    double left = component && part.DevCompany == GameSettings.Instance.MyCompany ? pay - PartOrders.MakingCost(part) : (component ? pay - PartTerms.MakingCost * standard : pay);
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

    public List<SoftwareProduct> AllProducts()
    {
        return new List<SoftwareProduct>(_sim.GetAllProducts(false));
    }

    // Projects of all companies that are not released yet
    public List<SimulatedCompany.ProductPrototype> Running()
    {
        List<SimulatedCompany.ProductPrototype> found = new List<SimulatedCompany.ProductPrototype>();
        foreach (Company company in _sim.GetAllCompanies())
        {
            SimulatedCompany ai = company as SimulatedCompany;
            if (ai == null || ai.Bankrupt) { continue; }
            for (int i = 0; i < ai.Releases.Count; i++) { if (ai.Releases[i].Final == null && ai.Releases[i].Needs != null) { found.Add(ai.Releases[i]); } }
        }
        return found;
    }

    // What a set of parts does to the quality of a product, compared with what was on sale at that time
    public double Change(Dictionary<string, SoftwareProduct> parts, Company buyer, SDateTime when)
    {
        if (_sim == null || parts.Count == 0) { return 0.0; }
        double gap = 0.0;
        foreach (KeyValuePair<string, SoftwareProduct> need in parts)
        {
            double sum = 0.0;
            int count = 0;
            foreach (SoftwareProduct offer in _sim.GetAllProducts(false))
            {
                if (offer != need.Value && (offer.Release > when || !OnOffer(offer, need.Key, buyer, when))) { continue; }
                sum += offer.RealQuality;
                count++;
            }
            if (count > 0) { gap += need.Value.RealQuality - sum / count; }
        }
        return Effect * (gap / parts.Count - UsualGap);
    }

    // Everything of this type a buyer could have licensed at that time
    private List<SoftwareProduct> OnSale(SoftwareProduct part, string type, Company buyer, SDateTime when)
    {
        List<SoftwareProduct> market = new List<SoftwareProduct>();
        foreach (SoftwareProduct offer in _sim.GetAllProducts(false))
        {
            if (offer == part || (offer.Release <= when && OnOffer(offer, type, buyer, when))) { market.Add(offer); }
        }
        return market;
    }

    // By how many years an offer would hold this project back
    private static int YearsBehind(SoftwareProduct offer, SimulatedCompany.ProductPrototype project)
    {
        int years = 0;
        for (int i = 0; i < project.Features.Length; i++)
        {
            SpecFeature group = project.Features[i] as SpecFeature;
            if (group == null || group.Dependencies == null || Array.IndexOf(group.Dependencies, offer.Type.Name) < 0) { continue; }
            TechLevel needed;
            TechLevel has;
            if (!project.Techs.TryGetValue(group.Spec, out needed) || needed == null || !offer.TechLevels.TryGetValue(group.Spec, out has) || has == null) { continue; }
            years = Math.Max(years, needed.Year - has.Year);
        }
        return years;
    }

    // What the maker asks of a buyer that has to pay. Many parts share the work, so each tool asks its part of the total.
    public PartTerms Terms(SoftwareProduct part, string type, Company buyer, SDateTime when, double standard, int parts)
    {
        return Terms(part, OnSale(part, type, buyer, when), buyer, standard, parts, Prices.ModeOn(part, when), Prices.NameOn(part, when));
    }

    // For a product that is already out: the market and the price of the day it was started, but no more than the maker's name allows today
    public PartTerms LateTerms(SoftwareProduct part, Company buyer, SDateTime when, double standard, int parts)
    {
        return Terms(part, OnSale(part, part.Type.Name, buyer, when), buyer, standard, parts, Prices.ModeOn(part, when));
    }

    // At today's name
    private PartTerms Terms(SoftwareProduct part, List<SoftwareProduct> market, Company buyer, double standard, int parts, int mode)
    {
        return Terms(part, market, buyer, standard, parts, mode, Names.ForPrice(part, mode));
    }

    // Nobody else sells this type of product. Older versions of the same maker are no competition.
    private static bool OnlySeller(SoftwareProduct part, List<SoftwareProduct> market)
    {
        for (int i = 0; i < market.Count; i++) { if (market[i].DevCompany != part.DevCompany) { return false; } }
        return true;
    }

    private PartTerms Terms(SoftwareProduct part, List<SoftwareProduct> market, Company buyer, double standard, int parts, int mode, double name)
    {
        bool component = standard > 0.0;
        double sum = 0.0;
        for (int i = 0; i < market.Count; i++) { sum += QualityOf(market[i]); }
        double place = market.Count == 0 ? 0.5 : Clamp(0.5 + (QualityOf(part) - sum / market.Count) / (2.0 * Reach));
        // There is nothing to compare a tool without a rival with, so only its own quality counts
        if (!component && OnlySeller(part, market)) { place = Clamp(0.5 + QualityOf(part) / 2.0); }
        PartTerms terms = new PartTerms();
        if (component)
        {
            terms.Price = PartTerms.LowPrice + PriceRise * place * place;
            // The player really has to make these, so the normal price covers the components and a little more
            if (part.DevCompany == GameSettings.Instance.MyCompany) { terms.Price = Math.Max(terms.Price, PartOrders.MakingCost(part) * MinMargin / standard); }
        }
        else { terms.Share = TopShare * place * place / Math.Max(1, parts); }
        double usual = terms.Price;
        double usualShare = terms.Share;
        Prices.Apply(terms, mode, component, parts, name, Names);
        terms.Mode = mode;
        terms.Extra = component ? terms.Price - usual : 0.0;
        double paid = component ? terms.Price : terms.Share;
        terms.Over = paid <= 0.0 ? 0.0 : Clamp(1.0 - (component ? usual : usualShare) / paid);
        return terms;
    }

    private static bool IsBest(SoftwareProduct part, List<SoftwareProduct> offers)
    {
        for (int i = 0; i < offers.Count; i++)
        {
            if (offers[i].RealQuality > part.RealQuality) { return false; }
        }
        return true;
    }

    // A product in the design screen: the game does not let a mod fill in its quality and date
    public static SoftwareProduct Draft = null;
    public const double DraftQuality = 0.8;

    public static double QualityOf(SoftwareProduct product)
    {
        return product == Draft ? DraftQuality : product.RealQuality;
    }

    public static SDateTime OutSince(SoftwareProduct product)
    {
        return product == Draft ? SDateTime.Now() : product.Release;
    }

    public static double Clamp(double x)
    {
        return x < 0.0 ? 0.0 : (x > 1.0 ? 1.0 : x);
    }

    // The game's own rules for what a company may pick
    private static bool OnOffer(SoftwareProduct offer, string type, Company buyer, SDateTime now)
    {
        if (offer.Type == null || offer.Type.Name != type || offer.IsMock) { return false; }
        if (offer.InHouse && offer.DevCompany != buyer) { return false; }
        return (now - OutSince(offer)).Year < MaxAge && offer.FairPrice(now);
    }

    // At least the technology the project was planned with, or its features would not work
    private static bool Fits(SoftwareProduct offer, string type, SimulatedCompany.ProductPrototype project)
    {
        for (int i = 0; i < project.Features.Length; i++)
        {
            SpecFeature group = project.Features[i] as SpecFeature;
            if (group == null || group.Dependencies == null || Array.IndexOf(group.Dependencies, type) < 0) { continue; }
            TechLevel needed;
            TechLevel has;
            if (!project.Techs.TryGetValue(group.Spec, out needed) || needed == null) { continue; }
            if (!offer.TechLevels.TryGetValue(group.Spec, out has) || has == null || has.Year < needed.Year) { return false; }
        }
        return true;
    }

    // Made by the player, or by this or another company of theirs. A high price for others does not matter inside the group.
    private static bool IsOurs(SoftwareProduct offer, string type, Company buyer, SDateTime now)
    {
        if (offer.Type == null || offer.Type.Name != type || offer.IsMock || offer.DevCompany == null) { return false; }
        if (offer.InHouse && offer.DevCompany != buyer) { return false; }
        return (now - offer.Release).Year < MaxAge && InGroup(offer.DevCompany);
    }

    private static bool InGroup(Company company)
    {
        return CompanyPrices.InGroup(company);
    }

    // The project's technology when it is held back by this part, or null if that is too old or its features need something newer
    private static Dictionary<string, TechLevel> OlderTechs(SoftwareProduct part, string type, SimulatedCompany.ProductPrototype project, int behind)
    {
        Dictionary<string, TechLevel> techs = new Dictionary<string, TechLevel>(project.Techs);
        for (int i = 0; i < project.Features.Length; i++)
        {
            SpecFeature group = project.Features[i] as SpecFeature;
            if (group == null || group.Dependencies == null || Array.IndexOf(group.Dependencies, type) < 0) { continue; }
            TechLevel needed;
            TechLevel has;
            if (!techs.TryGetValue(group.Spec, out needed) || needed == null) { continue; }
            if (!part.TechLevels.TryGetValue(group.Spec, out has) || has == null) { return null; }
            if (has.Year < needed.Year - behind) { return null; }
            if (has.Year < needed.Year) { techs[group.Spec] = has; }
        }
        for (int i = 0; i < project.Features.Length; i++)
        {
            if (!project.Features[i].IsUnlocked(techs, project.Category)) { return null; }
        }
        return techs;
    }

    private SoftwareProduct Choose(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, string type, SoftwareProduct current, List<SoftwareProduct> offers, double sales)
    {
        int parts = project.Needs.Count;
        double component = SupplyLedger.PartPrice(project.Category, type);
        double mostUsers = 1.0;
        for (int i = 0; i < offers.Count; i++) { mostUsers = Math.Max(mostUsers, offers[i].Userbase); }
        double affordable = Math.Max(0.0, Math.Min(ai.Money, sales * MaxFeeShare));
        HashSet<uint> known = OldSuppliers(ai, type);
        SoftwareProduct best = current;
        _crowd = Crowd(offers, null);
        double bestValue = double.MinValue;
        for (int i = 0; i < offers.Count; i++)
        {
            SoftwareProduct offer = offers[i];
            Company owner = offer.DevCompany;
            double fee = Fee(ai, project, offer);
            // The game's pick stays when nothing else is left, so nobody is without parts
            if (offer != current && fee > affordable) { continue; }
            if (offers.Count > 1)
            {
                if (owner != null && owner.Player && !ai.IsPlayerOwned(true) && _sim.Random.NextDouble() >= Prices.Trust(owner, Prices.Mode(offer))) { continue; }
            }
            PartTerms terms = Terms(offer, _market, ai, component, parts, Prices.Mode(offer));
            double value = Value(ai, project, offer, terms, component, sales, _sim.Random.NextDouble() - _sim.Random.NextDouble(), known, mostUsers);
            if (value > bestValue)
            {
                bestValue = value;
                best = offer;
            }
        }
        return best;
    }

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

    private static double Fee(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, SoftwareProduct offer)
    {
        if (offer.DevCompany == null || !Publishers.Pays(offer, ai)) { return 0.0; }
        return (double)offer.GetLicenseCost(ai.Player) * project.GetLicenseAmount() * Math.Max(1f, project.DevTimeLeft);
    }

    // What a company thinks it gains by building on this offer. error: how it misjudges the quality, from -1 to 1.
    private double Value(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, SoftwareProduct offer, PartTerms terms, double component, double sales, double error, HashSet<uint> known, double mostUsers)
    {
        Company owner = offer.DevCompany;
        double sense = GameVersions.BusinessSense(ai);
        // The standard component's share of the retail price
        double weight = component > 0.0 && project.Price > 0f ? component / project.Price : 0.0;
        double cost = PartTerms.MakingCost * weight;
        if (owner != null && Publishers.Pays(offer, ai)) { cost = component > 0.0 ? terms.Price * weight : terms.Share; }
        double quality = QualityOf(offer) + error * Misjudge * (1.0 - sense);
        // One part of many only does its share of the good
        double liking = 0.0;
        if (owner != null) { liking = Fit * (2.0 * Trait(ai.ID, owner.ID + 2u) - 1.0) + (known.Contains(owner.ID) ? Loyal : 0.0) + Habits.Feel * Habits.Of(ai, owner, offer.Type.Name); }
        // Budget companies hardly mind older technology when it is cheap
        liking -= YearBehind * YearsBehind(offer, project) * (terms.Mode == CompanyPrices.Cheap && OnBudget(ai) ? 1.0 - Focus : 1.0);
        if (component > 0.0 && Publishers.Pays(offer, ai)) { liking -= PriceFeel * terms.Extra; }
        // Nobody pays a high price to a company they have never heard of
        if (owner != null && Publishers.Pays(offer, ai)) { liking -= NameFeel * _crowd * Names.Short(offer, terms.Mode); }
        return sales * ((Worth * Taste(ai) * quality + liking + Fame * (1.0 - sense) * offer.Userbase / mostUsers) / project.Needs.Count - cost) - Fee(ai, project, offer);
    }

    // The same company always gets the same answer, so nothing has to be saved. From 0 to 1.
    public static double Trait(uint company, uint other)
    {
        unchecked
        {
            uint x = company * 2654435761u + other * 2246822519u + 374761393u;
            x = (x ^ (x >> 15)) * 2246822519u;
            x = (x ^ (x >> 13)) * 3266489917u;
            x = x ^ (x >> 16);
            return (x >> 8) / 16777216.0;
        }
    }

    // A third are budget makers, a third premium makers
    private double Taste(Company company)
    {
        double kind = Trait(company.ID, 0u);
        return kind < 1.0 / 3.0 ? 1.0 - Focus : (kind < 2.0 / 3.0 ? 1.0 : 1.0 + Focus);
    }

    // Makers whose products of this type a company has used before. One company in three cares.
    private HashSet<uint> OldSuppliers(Company company, string type)
    {
        HashSet<uint> makers = new HashSet<uint>();
        if (Loyal <= 0.0 || Trait(company.ID, 1u) >= 1.0 / 3.0) { return makers; }
        for (int i = 0; i < company.Products.Count; i++)
        {
            foreach (ValueTuple<SoftwareProduct, float> tool in company.Products[i].GetTools())
            {
                if (tool.Item1 != null && tool.Item1.Type != null && tool.Item1.Type.Name == type && tool.Item1.DevCompany != null) { makers.Add(tool.Item1.DevCompany.ID); }
            }
        }
        return makers;
    }

    private static void Swap(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, string type, SoftwareProduct old, SoftwareProduct chosen)
    {
        ai.RemoveLicense(old, project, false);
        // Otherwise the product would list a tool it does not use
        if (project.Tools != null) { project.Tools.Remove(old); }
        project.Needs[type] = chosen;
        ai.AddLicense(chosen, project);
    }

    public double SalesForecast(SimulatedCompany ai, SoftwareType type, SDateTime now)
    {
        if (_all != null) { return ExpectedSales(ai, type, now); }
        _all = new List<SoftwareProduct>(_sim.GetAllProducts(false));
        _typicalSales.Clear();
        double sales = ExpectedSales(ai, type, now);
        _all = null;
        return sales;
    }

    // From the company's own earlier products of this type, or else what is usual in the market
    private double ExpectedSales(SimulatedCompany ai, SoftwareType type, SDateTime now)
    {
        double own = Median(ai.Products, type, now);
        if (own > 0.0) { return own; }
        double typical;
        if (!_typicalSales.TryGetValue(type, out typical))
        {
            typical = Median(_all, type, now);
            _typicalSales[type] = typical;
        }
        return typical;
    }

    // Products of one to eleven years old: younger ones are still selling
    private static double Median(List<SoftwareProduct> products, SoftwareType type, SDateTime now)
    {
        List<double> sums = new List<double>();
        for (int i = 0; i < products.Count; i++)
        {
            SoftwareProduct product = products[i];
            if (product.Type != type || product.InHouse || (product.Sum <= 0.0 && SupplyLedger.IsFree(product)) || product.OpenSource) { continue; }
            int age = (now - product.Release).Year;
            if (age >= 1 && age <= 10) { sums.Add(product.Sum); }
        }
        if (sums.Count == 0) { return 0.0; }
        sums.Sort();
        return sums[sums.Count / 2];
    }
}
