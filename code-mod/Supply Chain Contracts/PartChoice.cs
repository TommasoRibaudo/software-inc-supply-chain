using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The game picks parts by technology only and ignores their quality. At the end of the day a company starts a project,
// this compares the parts it could have licensed, swaps in the one worth most to it, and lets the parts change the quality of the result.
public partial class PartChoice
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
    public bool MatchRivals = true;
    // Cheap for your own computer parts never goes below this many times their components
    public double CheapMargin = 1.1;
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
    private Dictionary<SimulatedCompany.ProductPrototype, Dictionary<string, TechLevel>> _needed = new Dictionary<SimulatedCompany.ProductPrototype,
        Dictionary<string, TechLevel>>();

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
            if (SDateTime.GetMonths(t.Value, now) < 12f) { text += "|" + t.Key.ToString(c) + ":" + t.Value.Day.ToString(c) + ":" + t.Value.Month.ToString(c) + ":"
                + t.Value.Year.ToString(c); }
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
            if (f.Length == 4) { _thought[Num.U(f[0])] = new SDateTime(0, 0, Num.I(f[1]), Num.I(f[2]), Num.I(f[3])); }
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
                bool component = SupplyLedger.PartPrice(project.Category, types[i]) > 0f;
                SoftwareProduct other = WithoutUs(ai, project, types[i], offers, sales, component);
                if (other == null && component)
                {
                    // There is a standard part for everything in a computer
                    _noOther++;
                    Remove(ai, project, types[i], part);
                    continue;
                }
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
                    _unitWorth += sales / project.Price * (Terms(part, _market, ai, standard, types.Count,
                        Prices.Mode(part)).Price * standard - PartOrders.MakingCost(part)) / 1000000.0;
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
            if (part == null || part.IsMock || SupplyLedger.NoMaker(part) || SupplyLedger.IsFree(part) || part.DevCompany == ai
                || !SupplyLedger.Requires(project.Features, need.Key)) { continue; }
            bool ours = InGroup(part.DevCompany);
            if (best == null || (ours && !InGroup(best.DevCompany)) || (ours == InGroup(best.DevCompany) && part.RealQuality > best.RealQuality)) { best = part; }
        }
        if (best == null || (sales < BigNews && !InGroup(best.DevCompany))) { return; }
        SupplyLedger.Instance.News.Hear("builds", Newspaper.Section.Industry, 0.1 + 0.6 * Press.Size(sales), ai, best.DevCompany, Press.Either(project.SWID.HasValue
            ? project.SWID.Value : ai.ID, ai.Name + " builds on " + best.Name, best.Name + " will be inside " + project.Name),
            ai.Name + " has begun work on " + project.Name + " (" + Press.Type(project.Type.Name) + "). It is built on " + best.Name + " by " + best.DevCompany.Name
                + ". Products like this sell for about " + BusinessCustomers.Money(sales) + " in their life.");
    }

    // The part they wanted is not for sale. A modern one from somebody else, or else an older one that holds the product back.
    private SoftwareProduct WithoutUs(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, string type, List<SoftwareProduct> modern, double sales,
        bool component)
    {
        List<SoftwareProduct> others = modern;
        // Rather a standard part than one from long ago
        if (others.Count == 0 && component) { return null; }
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

    private static void Remove(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, string type, SoftwareProduct part)
    {
        ai.RemoveLicense(part, project, false);
        if (project.Tools != null) { project.Tools.Remove(part); }
        project.Needs.Remove(type);
    }

    // A computer that is not out yet was told it gets no parts from the player. Returns what it takes instead, or null for a standard part.
    public SoftwareProduct Drop(SimulatedCompany.ProductPrototype project, SoftwareProduct part)
    {
        string type = null;
        foreach (KeyValuePair<string, SoftwareProduct> need in project.Needs) { if (need.Value == part) { type = need.Key; } }
        SimulatedCompany ai = project.DevCompany;
        if (type == null || ai == null) { return null; }
        SDateTime now = SDateTime.Now();
        List<SoftwareProduct> before = _all;
        if (_all == null) { _all = new List<SoftwareProduct>(_sim.GetAllProducts(false)); }
        _market.Clear();
        _market.Add(part);
        double sum = part.RealQuality;
        List<SoftwareProduct> offers = new List<SoftwareProduct>();
        for (int i = 0; i < _all.Count; i++)
        {
            SoftwareProduct offer = _all[i];
            if (offer == part || !OnOffer(offer, type, ai, now)) { continue; }
            _market.Add(offer);
            sum += offer.RealQuality;
            if (!InGroup(offer.DevCompany) && Usable(offer, type, project)) { offers.Add(offer); }
        }
        int parts = project.Needs.Count;
        SoftwareProduct other = WithoutUs(ai, project, type, offers, ExpectedSales(ai, project.Type, now), true);
        _all = before;
        // Standard parts are as good as the average one
        double change = (other == null ? sum / _market.Count : other.RealQuality) - part.RealQuality;
        if (other == null) { Remove(ai, project, type, part); }
        else
        {
            if (!Fits(other, type, project))
            {
                if (!_needed.ContainsKey(project)) { _needed[project] = project.Techs; }
                project.Techs = OlderTechs(other, type, project, 100);
            }
            Swap(ai, project, type, part, other);
        }
        change *= Effect / parts;
        project.SetQuality(project.CodeProgress, project.ArtProgress, Clamp(project.CodeQuality + change), Clamp(project.ArtQuality + change), false);
        return other;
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

    private static void Swap(SimulatedCompany ai, SimulatedCompany.ProductPrototype project, string type, SoftwareProduct old, SoftwareProduct chosen)
    {
        ai.RemoveLicense(old, project, false);
        // Otherwise the product would list a tool it does not use
        if (project.Tools != null) { project.Tools.Remove(old); }
        project.Needs[type] = chosen;
        ai.AddLicense(chosen, project);
    }
}
