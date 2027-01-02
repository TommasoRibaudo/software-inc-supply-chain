using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public partial class SupplyLedger : ModBehaviour
{
    public static SupplyLedger Instance;

    public List<SupplyLink> Links = new List<SupplyLink>();
    public bool Running = false;
    // A plain field: the game's compiler rejects a property here
    public PartChoice Choice = new PartChoice();

    public ProductCosts Costs = new ProductCosts();
    // Batches of the player's computer parts
    public PartOrders Orders = new PartOrders();
    // Rich companies that go after what earns a lot
    public Copycats Copies = new Copycats();
    public MonopolyCourt Court = new MonopolyCourt();
    // Who buys business software, and their contracts
    public BusinessCustomers Businesses = new BusinessCustomers();
    // What distribution platforms are built on
    public Platforms Stores = new Platforms();
    // What the player agreed with publishers
    public Publishers Publishing = new Publishers();
    // Apps that only run on their maker's own systems
    public ConsumerHold Apps = new ConsumerHold();
    // What customers and buyers of the player's products ask of its servers
    public NetworkLoad Network = new NetworkLoad();

    // What gets into the newspaper
    public Press News = new Press();

    // Which products of the expansions need each other
    public ProductLinks Needs = new ProductLinks();

    private HashSet<string> _known = new HashSet<string>();
    private MarketSimulation _sim;
    // The match that all this belongs to, also while the mod is switched off
    private MarketSimulation _owner;
    // The last day that was counted, or -1 when that is not known
    private int _until = -1;
    private bool _hooked = false;
    // What projects in development agreed to pay
    public PartAgreements Agreements = new PartAgreements();
    // Free tools that communities make
    public OpenSource Community = new OpenSource();

    // Only while the game simulates the market before a new game
    private const double MostSeconds = 60.0;
    private bool _waiting = false;
    private bool _inMonth = false;
    private bool _failed = false;
    private float _patience = 0f;
    private int _month = -1;
    private int _startMonth = -1;
    private int _months = 0;
    // True on the game's own thread only. The simulation has another one.
    [ThreadStatic]
    private static bool _gameThread;
    private double _spent = 0.0;

    public override void OnActivate()
    {
        Instance = this;
        if (_hooked) { return; }
        _hooked = true;
        Tuning.Read(this);
        Needs.Start();
        Publishers.AddCondition();
        MonopolyCourt.AddTexts();
        GameSettings.GameReady += OnGameReady;
        GameSettings.OnQuit += OnGameQuit;
        TimeOfDay.OnDayPassed += OnDay;
        TimeOfDay.OnMonthPassed += OnMonth;
        GameSettings game = GameSettings.Instance;
        MarketSimulation sim = game == null ? null : game.simulation;
        // Another match than when the mod was switched off. The game did not hand over what is in its save.
        if (sim != _owner)
        {
            Deserialize(sim == null || game.ModData == null ? null : game.ModData.Get<WriteDictionary>(ParentMod.Meta.Name, null), GameReader.LoadMode.Full);
            // Nobody knows since when the mod was off
            if (sim != null && _until < 0) { _until = 0; }
        }
        if (sim != null) { OnGameReady(null, null); }
    }

    // A number from the settings file, or the usual one when it is not there
    public double Number(string name, double usual)
    {
        double value;
        string text = LoadSetting(name, "");
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : usual;
    }

    public override void OnDeactivate()
    {
        if (!_hooked) { return; }
        _hooked = false;
        GameSettings.GameReady -= OnGameReady;
        GameSettings.OnQuit -= OnGameQuit;
        TimeOfDay.OnDayPassed -= OnDay;
        TimeOfDay.OnMonthPassed -= OnMonth;
        Needs.Stop();
        Copies.Stop(_sim);
        StopRunning();
        Publishers.RemoveCondition();
    }

    // Months since the match began or was loaded
    private int _played = 0;

    private void StopRunning()
    {
        StopWaiting();
        Network.Restore();
        Stores.Stop();
        DigitalShift.Stop();
        if (_sim != null) { _sim.OnProductReleased -= OnReleased; }
        _sim = null;
        Running = false;
    }

    private void Clear()
    {
        _owner = null;
        _until = -1;
        Links.Clear();
        _known.Clear();
        Costs.Clear();
        Choice.Names.Forget();
        Choice.Prices.Clear();
        Choice.ForgetThoughts();
        Choice.Habits.Clear();
        Court.Clear();
        Orders.Clear();
        Businesses.Clear();
        Network.Clear();
        Stores.Clear();
        Publishing.Clear();
        Apps.Clear();
        Copies.Clear();
        Agreements.Clear();
        Community.Clear();
        News.Clear();
        Choice.Names.Goodwill.Clear();
        Choice.Names.Doubts.Clear();
        Choice.UsualGap = PartChoice.StartGap;
        if (OwnProjects.Instance != null) { OwnProjects.Instance.Clear(); }
        if (SubsidiarySupply.Instance != null) { SubsidiarySupply.Instance.Clear(); }
        if (Leaders.Instance != null) { Leaders.Instance.Clear(); }
    }

    private void OnGameQuit(object sender, EventArgs e)
    {
        StopRunning();
        Clear();
    }

    // For a new game this comes twice: before the game simulates the years before the start, and after that
    private void OnGameReady(object sender, EventArgs e)
    {
        StopRunning();
        if (IsStarting(GameSettings.Instance)) { Wait(); }
        else { Begin(); }
    }

    private void Update()
    {
        GameSettings game = GameSettings.Instance;
        if (!_hooked || game == null || game.simulation == null) { return; }
        Needs.OnFrame();
        if (Running)
        {
            Stores.OnFrame();
            Publishing.OnFrame();
            Network.OnFrame(this, _sim);
            Copies.OnFrame(_sim);
        }
        if (!_waiting)
        {
            if (_sim == null && !Running && game.PreSimActive) { Wait(); }
            return;
        }
        if (game.PreSimActive || game.PreSimFinished) { return; }
        // Nothing is being simulated after all
        _patience -= Time.unscaledDeltaTime;
        if (_patience > 0f) { return; }
        StopRunning();
        Begin();
    }

    private void Begin()
    {
        int simulated = _months;
        if (simulated > 0) { Debug.Log("Supply Chain Contracts: before the start " + simulated + " months, " + Links.Count + " links, " + _spent.ToString("0.0",
            CultureInfo.InvariantCulture) + " s" + (_failed ? ", stopped early" : "") + ", " + Choice.Summary()); }
        _months = 0;
        _sim = GameSettings.Instance.simulation;
        _owner = _sim;
        // The match went on without the mod: switched off, stopped for other players, or saved in between
        bool gap = _until >= 0 && _until != Today();
        Orders.Begin();
        // Products released before the mod was watching. Counting starts now: no back pay.
        List<SoftwareProduct> all = new List<SoftwareProduct>(_sim.GetAllProducts(true));
        for (int i = 0; i < all.Count; i++) { AddFromTools(all[i], true); }
        int freed = FreeUpdateTools();
        if (gap || simulated > 0 && _failed) { StartCounting(); }
        if (simulated > 0) { Choice.ForgetThoughts(); }
        _sim.OnProductReleased += OnReleased;
        if (SubsidiarySupply.Instance != null) { SubsidiarySupply.Instance.Usual = (int)Number("Supply", 0.0); }
        Choice.Start(_sim);
        Businesses.Begin(_sim, SDateTime.Now(), simulated > 0);
        DigitalShift.Begin();
        Stores.Begin(_sim, SDateTime.Now(), Choice);
        Publishing.Begin();
        if (gap)
        {
            Businesses.StartCounting(_sim);
            Publishing.StartCounting();
            Copies.StartCounting();
        }
        _until = Today();
        Apps.Begin(_sim);
        if (OwnProjects.Instance != null) { OwnProjects.Instance.Begin(GameSettings.Instance.MyCompany); }
        MonopolyCourt.AddTexts();
        Costs.Begin(Links);
        Running = true;
        _played = 0;
        _dayWork = _dayWorst = 0.0;
        _daysWorked = 0;
        Choice.Prices.Usual = Choice.Prices.LaterMonths > 0 ? (int)Number("Price", 0.0) : Choice.Prices.Usual;
        int late = AgreeLate();
        Agreements.OnDay(Choice, SDateTime.Now(), false);
        if (!OtherPlayers()) { Network.OnDay(this, _sim); }
        Debug.Log("Supply Chain Contracts: watching " + Links.Count + " links, " + late + " agreed late, " + freed + " from updates made free" + (gap
            ? ", counting again after a time without the mod" : ""));
    }

    // An update only costs the licence of its tools: the parts agreed at the release stay the only ones that are paid.
    // Older versions took a tool from an update for one of a product from before the mod, and let it ask its price as well.
    // The part from the release always comes first in the list. What was paid stays paid.
    private int FreeUpdateTools()
    {
        HashSet<string> first = new HashSet<string>();
        int done = 0;
        for (int i = 0; i < Links.Count; i++)
        {
            SupplyLink link = Links[i];
            if (first.Add(link.BuyerID + ":" + link.PartType)) { continue; }
            if (link.Agreed && link.UnitPrice <= 0f && link.Share <= 0.0) { continue; }
            // The game's own companies do not choose tools for an update
            SoftwareProduct buyer = Find(link.BuyerID);
            Company maker = buyer == null ? null : buyer.DevCompany;
            if (maker == null || !(maker.IsLocalPlayer || maker.IsPlayerOwned(true))) { continue; }
            link.Agreed = true;
            link.BasePrice = 0f;
            link.UnitPrice = 0f;
            link.Share = 0.0;
            done++;
        }
        return done;
    }

    private bool HasLink(uint buyer, string partType)
    {
        for (int i = 0; i < Links.Count; i++) { if (Links[i].BuyerID == buyer && Links[i].PartType == partType) { return true; } }
        return false;
    }

    private static int Today()
    {
        SDateTime now = SDateTime.Now();
        return (now.Year * 12 + now.Month) * 100 + now.Day;
    }

    // What was sold while the mod was not looking stays unpaid
    private void StartCounting()
    {
        for (int i = 0; i < Links.Count; i++)
        {
            SoftwareProduct buyer = Find(Links[i].BuyerID);
            if (buyer == null) { continue; }
            Links[i].LastUnits = buyer.UnitSum;
            Links[i].LastSales = Sales(buyer);
        }
    }

    // Products that are already out but never made a deal, from before the mod or because an older version lost it. They pay from now on.
    private int AgreeLate()
    {
        Choice.Names.Forget();
        Dictionary<uint, int> parts = new Dictionary<uint, int>();
        for (int i = 0; i < Links.Count; i++)
        {
            int n;
            parts.TryGetValue(Links[i].BuyerID, out n);
            parts[Links[i].BuyerID] = n + 1;
        }
        int done = 0;
        for (int i = 0; i < Links.Count; i++)
        {
            SupplyLink link = Links[i];
            if (link.Agreed) { continue; }
            link.Agreed = true;
            SoftwareProduct buyer = Find(link.BuyerID);
            SoftwareProduct part = Find(link.PartID);
            if (buyer == null || part == null || part.Type == null || buyer.DevCompany == null) { continue; }
            float standard = PartPrice(buyer.Category, link.PartType);
            PartTerms terms = Choice.LateTerms(part, buyer.DevCompany, buyer.DevStart, standard, parts[link.BuyerID]);
            link.BasePrice = standard;
            link.UnitPrice = Orders.AgreedPrice(buyer.ID, part.ID, (float)(standard * terms.Price));
            link.Share = terms.Share;
            link.LastUnits = buyer.UnitSum;
            link.LastSales = Sales(buyer);
            done++;
        }
        return done;
    }

    private void OnReleased(object sender, SoftwareProduct product)
    {
        if (product == null || product.IsMock) { return; }
        Dictionary<string, SoftwareProduct> needs = FindNeeds(product);
        if (needs == null)
        {
            AddFromTools(product, false);
            return;
        }
        // Includes the maker's own parts, which the game itself does not record
        foreach (KeyValuePair<string, SoftwareProduct> need in needs) { AddLink(product, need.Value, 0u, needs.Count, true); }
    }

    private Dictionary<string, SoftwareProduct> FindNeeds(SoftwareProduct product)
    {
        SimulatedCompany ai = product.DevCompany as SimulatedCompany;
        if (ai != null)
        {
            SimulatedCompany.ProductPrototype project = Choice.ProjectOf(product);
            if (project != null) { return project.Needs; }
        }
        if (product.DevCompany != null && product.DevCompany.WorkItems != null)
        {
            foreach (WorkItem work in product.DevCompany.WorkItems)
            {
                SoftwareWorkItem software = work as SoftwareWorkItem;
                if (software != null && software.SWID.HasValue && software.SWID.Value == product.ID) { return software.Needs; }
            }
        }
        return null;
    }

    private void AddFromTools(SoftwareProduct product, bool old)
    {
        if (product == null || product.IsMock) { return; }
        List<SoftwareProduct> tools = new List<SoftwareProduct>();
        foreach (ValueTuple<SoftwareProduct, float> tool in product.GetTools()) { tools.Add(tool.Item1); }
        for (int i = 0; i < tools.Count; i++) { AddLink(product, tools[i], product.UnitSum, tools.Count, !old); }
    }

    private void AddLink(SoftwareProduct buyer, SoftwareProduct part, uint unitsSoFar, int parts, bool agree)
    {
        if (part != null && part.IsMock && part.MockSucceeded != null) { part = part.MockSucceeded; }
        if (part == null || part.Type == null || !Requires(buyer.Features, part.Type.Name)) { return; }
        if (_known.Contains(buyer.ID + ":" + part.ID)) { return; }
        // The game keeps the tools of updates in the same list. A product from before the mod keeps the first of each kind, the one from its release.
        if (!agree && HasLink(buyer.ID, part.Type.Name)) { return; }
        _known.Add(buyer.ID + ":" + part.ID);
        SupplyLink link = new SupplyLink();
        link.BuyerID = buyer.ID;
        link.PartID = part.ID;
        link.PartType = part.Type.Name;
        float standard = PartPrice(buyer.Category, part.Type.Name);
        link.UnitPrice = standard;
        link.LastUnits = unitsSoFar;
        // Before a new game the release is noticed a month late, so the first sales still have to be counted
        link.LastSales = unitsSoFar == 0u ? 0.0 : Sales(buyer);
        PartAgreement deal = Agreements.Find(buyer.ID, part.ID);
        if (deal == null && agree) { deal = Agreements.Agree(Choice, buyer.ID, part, buyer.DevCompany, buyer.DevStart, buyer.Category, parts); }
        if (deal != null)
        {
            link.Agreed = true;
            link.BasePrice = deal.BasePrice;
            link.UnitPrice = Orders.AgreedPrice(buyer.ID, part.ID, deal.UnitPrice);
            link.Share = deal.Share;
        }
        // Units from before the mod was watching cost the standard price
        link.Spent = (double)unitsSoFar * standard;
        Links.Add(link);
    }

    // Multiplayer is not supported: every player's game would pay. The game's network classes are closed to mods.
    private bool OtherPlayers()
    {
        foreach (Company company in _sim.GetAllCompanies())
        {
            if (company.Player && !company.LocalPlayer) { return true; }
        }
        return false;
    }

    // Old products nobody owns any more, and what communities make. Free for everyone.
    public static bool IsFree(SoftwareProduct product)
    {
        return product != null && product.DevCompany != null && product.DevCompany == GameSettings.Instance.simulation.PublicDomain;
    }

    public static SoftwareProduct Find(uint id)
    {
        return GameSettings.Instance.simulation.GetProduct(id, false, true, false);
    }

    private void OnDay(object sender, EventArgs e)
    {
        if (!Running) { return; }
        if (OtherPlayers())
        {
            Copies.Stop(_sim);
            StopRunning();
            return;
        }
        _until = Today();
        SDateTime now = SDateTime.Now();
        float began = Time.realtimeSinceStartup;
        EndOfDay(now);
        // Kept for the log, so a report of a slow game says whether the mod is the cause
        double took = (Time.realtimeSinceStartup - began) * 1000.0;
        _dayWork += took;
        _dayWorst = Math.Max(_dayWorst, took);
        _daysWorked++;
    }

    // Milliseconds the mod worked at the end of a day, since the match was loaded
    private double _dayWork = 0.0;
    private double _dayWorst = 0.0;
    private int _daysWorked = 0;

    private string WorkText()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        return "work per day " + (_dayWork / Math.Max(1, _daysWorked)).ToString("0.0", c) + " ms, at most " + _dayWorst.ToString("0.0", c) + " ms";
    }

    private void EndOfDay(SDateTime now)
    {
        Choice.OnDay(now);
        Copies.OnDay(_sim, now);
        // Before the agreements, which forget a project once it is finished
        Stores.OnDay(_sim, now, Choice);
        Agreements.OnDay(Choice, now, false);
        // First what customers paid, because the makers of tools get a share of it
        Businesses.Settle(_sim, now, 1.0 / Math.Max(1, GameSettings.DaysPerMonth));
        Pay(now);
        Orders.OnDay(now, Links);
        Publishing.OnDay(now);
        Costs.OnDay(Links);
        Apps.OnDay(_sim, now);
        Network.OnDay(this, _sim);
    }

    private void OnMonth(object sender, EventArgs e)
    {
        if (_waiting) { return; }
        TurnMonth();
        if (Running)
        {
            _played++;
            Choice.Prices.ChangeLater(_played, Choice.AllProducts(), Choice.Names);
            Stores.OnMonth();
            Publishing.OnMonth(SDateTime.Now());
            Costs.OnMonth(Links);
            Choice.OnMonth();
            Orders.OnMonth(SDateTime.Now(), Links);
            Copies.OnMonth(_sim, SDateTime.Now(), Links);
            Court.OnMonth(_sim, SDateTime.Now(), Links, Choice);
            Community.OnMonth(_sim, SDateTime.Now(), Choice);
            if (Leaders.Instance != null) { Leaders.Instance.OnMonth(SDateTime.Now()); }
            News.OnMonth(SDateTime.Now());
        }
    }
}
