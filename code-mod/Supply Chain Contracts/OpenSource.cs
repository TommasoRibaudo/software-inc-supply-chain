using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Open source. When companies have had little choice of a tool for a while, or pay a lot for it, volunteers may start a free one.
// It belongs to the public domain, so everyone can build on it without paying. It is usually a bit behind the best paid tools.
// The player can pay for one: it gets better sooner, and companies that need this type of tool get to know the player's name. Everybody else gets the better free tool too.
public class OpenSource
{
    public bool On = true;
    // How long the gap lasts before anyone thinks of it, and the chance per month after that
    public double GapMonths = 18.0;
    public double Chance = 0.05;
    // Tools cost a lot when their makers ask for at least this share of sales on average, for a product with a single tool
    public double HighShare = 0.03;
    public int Most = 4;                       // projects at a time
    public int GiveUp = 24;                    // months without users
    // Compared with the best paid tool: the first version, and the best they get without and with money
    public double StartLevel = 0.6;
    public double MostLevel = 0.85;
    public double PaidLevel = 1.0;

    // What the player can pay in a month, and how much that helps
    public static readonly double[] Amounts = new double[] { 0.0, 5000.0, 20000.0, 60000.0 };
    private static readonly double[] Helps = new double[] { 0.0, 0.35, 0.7, 1.0 };

    private const int FewMakers = 2;
    private const int SmallestDemand = 3;      // projects in development that need such a tool
    private const double VersionMonths = 24.0; // with the most money: half of it
    private const double HeadStart = 0.4;      // the first version is a small one
    private const int MostFailures = 6;        // each costs them about four months
    private const double MostGoodwill = 0.4;

    public List<OpenProject> Projects = new List<OpenProject>();
    private Dictionary<string, double> _gaps = new Dictionary<string, double>();
    private int _started, _released, _ended;

    public void Clear()
    {
        Projects.Clear();
        _gaps.Clear();
        _started = _released = _ended = 0;
    }

    public string Summary()
    {
        double level = 0.0;
        for (int i = 0; i < Projects.Count; i++) { level += Projects[i].Level; }
        return "open source started " + _started + ", versions " + _released + ", ended " + _ended + ", running " + Projects.Count + ", level "
            + (level / Math.Max(1, Projects.Count)).ToString("0.00", CultureInfo.InvariantCulture);
    }

    public static double Help(double monthly)
    {
        double help = 0.0;
        for (int i = 0; i < Amounts.Length; i++) { if (monthly >= Amounts[i]) { help = Helps[i]; } }
        return help;
    }

    // Companies cannot give away what has to be manufactured, and an operating system is more than a tool.
    // InHouse on a type only means that a company may keep one for itself. Nearly all tools have it.
    private static bool IsTool(SoftwareType type)
    {
        if (type == null || type.Name == "Operating System" || !type.Licensable()) { return false; }
        foreach (SoftwareCategory category in type.Categories.Values) { if (category.Hardware) { return false; } }
        return true;
    }

    public OpenProject Of(string type)
    {
        for (int i = 0; i < Projects.Count; i++) { if (Projects[i].Type == type) { return Projects[i]; } }
        return null;
    }

    // Projects in development by type of tool they really use
    private static Dictionary<string, int> Demand(PartChoice choice)
    {
        Dictionary<string, int> demand = new Dictionary<string, int>();
        List<SimulatedCompany.ProductPrototype> running = choice.Running();
        for (int i = 0; i < running.Count; i++)
        {
            foreach (string type in running[i].Needs.Keys)
            {
                if (!SupplyLedger.Requires(running[i].Features, type)) { continue; }
                int n;
                demand.TryGetValue(type, out n);
                demand[type] = n + 1;
            }
        }
        return demand;
    }

    public int Users(OpenProject project, PartChoice choice)
    {
        int users = 0;
        List<SimulatedCompany.ProductPrototype> running = choice.Running();
        for (int i = 0; i < running.Count; i++)
        {
            SoftwareProduct used;
            if (running[i].Needs.TryGetValue(project.Type, out used) && SupplyLedger.Requires(running[i].Features, project.Type) && SupplyLedger.IsFree(used)
                && (used.ID == project.ProductID || used.Name.StartsWith(project.Name))) { users++; }
        }
        return users;
    }

    public void OnMonth(MarketSimulation sim, SDateTime now, PartChoice choice)
    {
        Company player = GameSettings.Instance.MyCompany;
        if (On)
        {
            Dictionary<string, int> demand = Demand(choice);
            foreach (KeyValuePair<string, int> need in demand)
            {
                SoftwareType type;
                if (!sim.SoftwareTypes.TryGetValue(need.Key, out type) || !IsTool(type) || Of(need.Key) != null) { continue; }
                string why = need.Value < SmallestDemand ? null : Gap(sim, choice, type, now);
                double months;
                _gaps.TryGetValue(need.Key, out months);
                // Forgotten faster than it was noticed
                months = why == null ? Math.Max(0.0, months - 2.0) : months + 1.0;
                _gaps[need.Key] = months;
                if (why == null || months < GapMonths || Projects.Count >= Most || sim.Random.NextDouble() >= Chance) { continue; }
                Start(sim, type, now, why);
            }
            // Types that nobody needs at the moment
            List<string> known = new List<string>(_gaps.Keys);
            for (int i = 0; i < known.Count; i++)
            {
                if (demand.ContainsKey(known[i])) { continue; }
                if (_gaps[known[i]] <= 2.0) { _gaps.Remove(known[i]); }
                else { _gaps[known[i]] -= 2.0; }
            }
        }
        for (int i = Projects.Count - 1; i >= 0; i--)
        {
            OpenProject project = Projects[i];
            Support(project, player, choice.Names);
            project.Progress += (1.0 + Help(project.Monthly)) / VersionMonths;
            if (project.Progress >= 1.0) { Release(sim, project, now, choice); }
            project.Unused = project.ProductID == 0u || Users(project, choice) > 0 ? 0 : project.Unused + 1;
            bool stuck = project.Failed >= MostFailures;
            if (!stuck && (project.Unused < GiveUp || project.Monthly > 0.0)) { continue; }
            Projects.RemoveAt(i);
            _gaps.Remove(project.Type);
            _ended++;
            if (project.Paid > 0.0) { Tell(project, (stuck ? "They cannot get " + project.Name + " to work with what is on the market." : "Nobody uses "
                + project.Name + " any more.") + " The volunteers have stopped working on it.", NotificationManager.NotificationType.Neutral); }
            else
            {
                SupplyLedger.Instance.News.Hear("ended", Newspaper.Section.Industry, 0.4, null, null, "Volunteers give up on " + project.Name,
                    (stuck ? "They could not get their free " + Localization.LocTry(project.Type) + " to work with what is on the market."
                        : "Nobody uses their free " + Localization.LocTry(project.Type) + " any more.") + " Companies that need one have to buy it again.");
            }
        }
        // Without support the thanks fade
        List<string> thanked = new List<string>(choice.Names.Goodwill.Keys);
        for (int i = 0; i < thanked.Count; i++)
        {
            OpenProject project = Of(thanked[i]);
            if (project != null && project.Monthly > 0.0) { continue; }
            double left = choice.Names.Goodwill[thanked[i]] - 0.005;
            if (left <= 0.0) { choice.Names.Goodwill.Remove(thanked[i]); }
            else { choice.Names.Goodwill[thanked[i]] = left; }
        }
    }

    // Why somebody would want a free one, or null
    private string Gap(MarketSimulation sim, PartChoice choice, SoftwareType type, SDateTime now)
    {
        HashSet<uint> makers = new HashSet<uint>();
        double sum = 0.0;
        int count = 0;
        double top = 0.0;
        List<SoftwareProduct> all = new List<SoftwareProduct>(sim.GetAllProducts(false));
        for (int i = 0; i < all.Count; i++)
        {
            if (!ForSale(all[i], type, now)) { continue; }
            makers.Add(all[i].DevCompany.ID);
            double share = choice.LateTerms(all[i], null, now, 0.0, 1).Share;
            sum += share;
            top = Math.Max(top, share);
            count++;
        }
        if (choice.Survey && now.Month % 12 == 0) { Debug.Log("Supply Chain Contracts: tools " + now.RealYear + " " + type.Name + ", makers " + makers.Count
            + ", for sale " + count + ", ask " + (sum / Math.Max(1, count)).ToString("0.0000", CultureInfo.InvariantCulture) + ", most " + top.ToString("0.0000",
            CultureInfo.InvariantCulture)); }
        if (makers.Count <= FewMakers) { return makers.Count == 0 ? "nobody sells one" : (makers.Count == 1 ? "only one company sells one" : "only " + makers.Count
            + " companies sell one"); }
        return sum / count >= HighShare ? "they cost companies a lot" : null;
    }

    private static bool ForSale(SoftwareProduct product, SoftwareType type, SDateTime now)
    {
        return product.Type == type && !product.IsMock && !product.InHouse && product.DevCompany != null && !SupplyLedger.IsFree(product)
            && (now - product.Release).Year < 5 && product.FairPrice(now);
    }

    private void Start(MarketSimulation sim, SoftwareType type, SDateTime now, string why)
    {
        // The kind that most of the others are
        Dictionary<SoftwareCategory, int> kinds = new Dictionary<SoftwareCategory, int>();
        foreach (SoftwareProduct product in sim.GetAllProducts(false))
        {
            if (product.Type != type || product.IsMock || product.Category == null) { continue; }
            int n;
            kinds.TryGetValue(product.Category, out n);
            kinds[product.Category] = n + 1;
        }
        SoftwareCategory category = null;
        foreach (SoftwareCategory kind in type.Categories.Values)
        {
            if (kind.Hidden || !kind.IsUnlocked(now.Year)) { continue; }
            if (category == null || Count(kinds, kind) > Count(kinds, category)) { category = kind; }
        }
        if (category == null) { return; }
        OpenProject project = new OpenProject();
        project.Type = type.Name;
        project.Category = category.Name;
        project.Name = sim.GenerateProductName(category, null, false);
        project.Progress = HeadStart;
        project.Level = StartLevel;
        Projects.Add(project);
        _started++;
        Debug.Log("Supply Chain Contracts: open source " + type.Name + " starts in " + now.RealYear + ", " + why);
        Company player = GameSettings.Instance.MyCompany;
        if (Sells(player, type.Name)) { Tell(project, "Volunteers are starting " + project.Name + ", a free " + Localization.LocTry(type.Name) + ", because " + why
            + ". It competes with yours", NotificationManager.NotificationType.Warning); }
        else
        {
            SupplyLedger.Instance.News.Hear("volunteers", Newspaper.Section.Industry, 0.7, null, null, "Volunteers start a free " + Localization.LocTry(type.Name),
                "A group of volunteers is building " + project.Name + ", because " + why
                    + ". Everybody will be able to use it for nothing. Once it is out, companies can support them with money.");
        }
    }

    private static int Count(Dictionary<SoftwareCategory, int> kinds, SoftwareCategory kind)
    {
        int n;
        return kinds.TryGetValue(kind, out n) ? n : 0;
    }

    private void Support(OpenProject project, Company player, CompanyNames names)
    {
        if (project.Monthly > 0.0 && player.Money < project.Monthly)
        {
            Tell(project, "You can no longer pay for " + project.Name + ", so your support has stopped", NotificationManager.NotificationType.Warning);
            project.Monthly = 0.0;
        }
        double help = Help(project.Monthly);
        double most = MostLevel + (PaidLevel - MostLevel) * help;
        if (project.Level > most) { project.Level = Math.Max(most, project.Level - 0.005); }
        else if (help > 0.0) { project.Level = Math.Min(most, project.Level + 0.01 * help); }
        if (help <= 0.0) { return; }
        player.MakeTransaction(-project.Monthly, Company.TransactionCategory.Licenses, true, project.Name, true);
        project.Paid += project.Monthly;
        double thanks;
        names.Goodwill.TryGetValue(project.Type, out thanks);
        // Each step only brings the name so far
        if (thanks < MostGoodwill * help) { names.Goodwill[project.Type] = Math.Min(MostGoodwill * help, thanks + 0.01 * help); }
        else { names.Goodwill[project.Type] = Math.Max(MostGoodwill * help, thanks - 0.005); }
    }

    private void Release(MarketSimulation sim, OpenProject project, SDateTime now, PartChoice choice)
    {
        SoftwareProduct product = Make(sim, project, now);
        if (product == null)
        {
            // The technology or a tool they need is not there yet
            project.Progress = 0.85;
            project.Failed++;
            return;
        }
        project.Progress = 0.0;
        project.Failed = 0;
        project.ProductID = product.ID;
        if (project.Level < MostLevel) { project.Level = Math.Min(MostLevel, project.Level + 0.05); }
        _released++;
        Debug.Log("Supply Chain Contracts: open source " + project.Type + " version " + project.Version + ", quality " + product.RealQuality.ToString("0.00",
            CultureInfo.InvariantCulture) + ", level " + project.Level.ToString("0.00", CultureInfo.InvariantCulture));
        Company player = GameSettings.Instance.MyCompany;
        bool rival = Sells(player, project.Type);
        if (!rival)
        {
            SupplyLedger.Instance.News.Hear("free", Newspaper.Section.Industry, project.Version > 1 ? 0.35 : 0.65, project.Monthly > 0.0 ? player : null, null,
                product.Name + " is out, and it is free",
                "Volunteers have released " + product.Name + " (" + Localization.LocTry(project.Type)
                    + "). Every company can build on it for nothing. Its quality: " + SoftwareType.GetQualityLabel(product.RealQuality) + ".");
            return;
        }
        string text = product.Name + " is out: a free " + Localization.LocTry(project.Type) + ", quality " + SoftwareType.GetQualityLabel(product.RealQuality)
            + ". Companies can use it instead of yours.";
        NotificationManager.AddNotification(new ProductDetailNotification(product, text, Icons.Name, NotificationManager.NotificationType.Warning, null));
    }

    // Built the way the game builds the products of its own companies, but for the public domain
    private SoftwareProduct Make(MarketSimulation sim, OpenProject project, SDateTime now)
    {
        SoftwareType type;
        SoftwareCategory category;
        if (!sim.SoftwareTypes.TryGetValue(project.Type, out type) || !type.Categories.TryGetValue(project.Category, out category) || sim.PublicDomain == null) { return null; }
        List<SoftwareProduct> all = new List<SoftwareProduct>(sim.GetAllProducts(false));
        SoftwareProduct[] systems = type.OSSpecific ? Systems(all, type, now) : null;
        if (systems != null && systems.Length == 0) { return null; }
        Dictionary<string, SoftwareProduct> needs = new Dictionary<string, SoftwareProduct>();
        foreach (string need in type.GetNeedsWithSpecs(category.Name).Keys)
        {
            for (int i = 0; i < all.Count; i++)
            {
                SoftwareProduct offer = all[i];
                if (offer.Type == null || offer.Type.Name != need || offer.IsMock || offer.InHouse || (now - offer.Release).Year >= 5) { continue; }
                SoftwareProduct best;
                if (!needs.TryGetValue(need, out best) || offer.Release > best.Release) { needs[need] = offer; }
            }
        }
        // Volunteers follow the technology at some distance, unless somebody pays
        int behind = Help(project.Monthly) >= 0.7 ? 0 : sim.Random.Next(0, 3);
        Dictionary<string, TechLevel> techs = null;
        for (int years = behind; years >= 0 && techs == null; years--)
        {
            techs = SimulatedCompany.PickTechs(category, new SDateTime(now.Minute, now.Hour, now.Day, now.Month, now.Year - years), needs, null, sim.PublicDomain);
        }
        if (techs == null) { return null; }
        double[] focus = SimulatedCompany.PickMarketFocus(category, 0.8f, now);
        FeatureBase[] features = type.GenerateFeatures(1f, category, needs, techs, type.GetValidSpecs(systems), now, focus, sim.Random, false);
        if (features == null) { return null; }
        TechLevel.CleanTechLevels(techs, features);
        string[] used = type.GetNeeds(features, category.Name);
        for (int i = 0; i < used.Length; i++) { if (!needs.ContainsKey(used[i])) { return null; } }
        double rival = 0.0;
        for (int i = 0; i < all.Count; i++) { if (ForSale(all[i], type, now)) { rival = Math.Max(rival, all[i].RealQuality); } }
        if (rival <= 0.0) { rival = 0.7; }
        double target = Math.Max(0.1, Math.Min(0.95, rival * project.Level + (sim.Random.NextDouble() - 0.5) * 0.1));
        // The game's quality formula for finished work, solved for the quality of the work
        double work = (Math.Sqrt(1.0 + 8.0 * target) - 1.0) / 2.0;
        SoftwareProduct before = project.ProductID == 0u ? null : SupplyLedger.Find(project.ProductID);
        if (!SupplyLedger.IsFree(before) || before.Archived) { before = null; }
        project.Version++;
        string name = project.Version == 1 ? project.Name : project.Name + " " + project.Version;
        SDateTime began = new SDateTime(now.Minute, now.Hour, now.Day, now.Month, now.Year - 1);
        SoftwareProduct product = GameVersions.FreeProduct(sim, name, type, category, systems, work, target, focus, began, now, before, features, techs);
        sim.PublicDomain.Products.Add(product);
        sim.AddProduct(product, false);
        return product;
    }

    // The three most used ones it can run on
    private static SoftwareProduct[] Systems(List<SoftwareProduct> all, SoftwareType type, SDateTime now)
    {
        List<SoftwareProduct> found = new List<SoftwareProduct>();
        for (int i = 0; i < all.Count; i++)
        {
            SoftwareProduct system = all[i];
            if (system.Type == null || system.Type.Name != "Operating System" || system.IsMock || system.InHouse || (now - system.Release).Year >= 8
                || !type.SupportsOS(system.Category.Name)) { continue; }
            found.Add(system);
        }
        found.Sort(delegate(SoftwareProduct a, SoftwareProduct b) { return b.Userbase.CompareTo(a.Userbase); });
        if (found.Count > 3) { found.RemoveRange(3, found.Count - 3); }
        return found.ToArray();
    }

    // Does the player have one that companies could still pick?
    private static bool Sells(Company player, string type)
    {
        SDateTime now = SDateTime.Now();
        for (int i = 0; i < player.Products.Count; i++)
        {
            SoftwareProduct own = player.Products[i];
            if (own.Type.Name == type && !own.InHouse && !own.IsMock && (now - own.Release).Year < 5) { return true; }
        }
        return false;
    }

    private static void Tell(OpenProject project, string text, NotificationManager.NotificationType kind)
    {
        SoftwareProduct product = project.ProductID == 0u ? null : SupplyLedger.Find(project.ProductID);
        if (product == null) { NotificationManager.AddNotification(text, Icons.Name, kind); }
        else { NotificationManager.AddNotification(new ProductDetailNotification(product, text, Icons.Name, kind, null)); }
    }

    public string Save(CompanyNames names)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCOPEN1");
        foreach (KeyValuePair<string, double> g in _gaps) { text.Append("\nG|").Append(g.Key).Append('|').Append(g.Value.ToString("R", c)); }
        foreach (KeyValuePair<string, double> n in names.Goodwill) { text.Append("\nN|").Append(n.Key).Append('|').Append(n.Value.ToString("R", c)); }
        for (int i = 0; i < Projects.Count; i++)
        {
            OpenProject p = Projects[i];
            text.Append("\nP|").Append(p.Type).Append('|').Append(p.Category).Append('|').Append(p.Name.Replace('|', ' ')).Append('|').Append(p.Version).Append('|')
                .Append(p.ProductID);
            text.Append('|').Append(p.Progress.ToString("R", c)).Append('|').Append(p.Level.ToString("R", c)).Append('|').Append(p.Unused).Append('|')
                .Append(p.Monthly.ToString("R", c)).Append('|').Append(p.Paid.ToString("R", c)).Append('|').Append(p.Failed);
        }
        return text.ToString();
    }

    public void Load(string text, CompanyNames names)
    {
        Clear();
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        if (lines[0] != "SCOPEN1") { return; }
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f[0] == "G" && f.Length == 3) { _gaps[f[1]] = Num.D(f[2]); }
            if (f[0] == "N" && f.Length == 3) { names.Goodwill[f[1]] = Num.D(f[2]); }
            if (f[0] != "P" || f.Length != 12) { continue; }
            OpenProject p = new OpenProject();
            p.Type = f[1];
            p.Category = f[2];
            p.Name = f[3];
            p.Version = Num.I(f[4]);
            p.ProductID = Num.U(f[5]);
            p.Progress = Num.D(f[6]);
            p.Level = Num.D(f[7]);
            p.Unused = Num.I(f[8]);
            p.Monthly = Num.D(f[9]);
            p.Paid = Num.D(f[10]);
            p.Failed = Num.I(f[11]);
            Projects.Add(p);
        }
    }

    // Months until the next version, at today's support
    public static int MonthsLeft(OpenProject project)
    {
        return Math.Max(1, (int)Math.Ceiling((1.0 - project.Progress) * VersionMonths / (1.0 + Help(project.Monthly))));
    }
}
