using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// The game's project management, where a leader develops products for the player.
// The player sets the policy: the price for companies, whose parts and tools to use, on which operating systems to release, and the project management software the leader works with.
public class Leaders : ModBehaviour
{
    public static Leaders Instance;

    public const string ToolType = "Project Management";
    // How fast a leader keeps up: on paper, and with the best software there can be
    public double OnPaper = 0.75;
    public double Best = 1.25;
    // One licence serves this many people
    private const int PeopleALicence = 10;
    private const int GoodYears = 3;

    private static readonly int[] Prices = new int[] { LeaderRule.SamePrice, CompanyPrices.Cheap, CompanyPrices.Normal, CompanyPrices.Expensive, CompanyPrices.Extortion, CompanyPrices.NotForSale };
    private static readonly string[] Supplies = new string[] { "Free choice", "Prefer ours", "Only ours" };

    private Dictionary<uint, LeaderRule> _rules = new Dictionary<uint, LeaderRule>();
    // Chosen while the task itself does not exist yet
    private LeaderRule _new = new LeaderRule();
    private Dictionary<uint, float> _last = new Dictionary<uint, float>();
    private bool _missing = false;

    private Button _button;
    private GUIWindow _window;
    private GUICombobox _price;
    private GUICombobox _supply;
    private GUICombobox _systems;
    private Text _where;
    private GUICombobox _tool;
    private Text _about;
    private Text _effect;
    private AutoDevWorkItem _task;
    private List<uint> _tools = new List<uint>();
    private string _listed = "";
    private bool _showing = false;
    private float _wait = 0f;

    public override void OnActivate()
    {
        Instance = this;
    }

    public override void OnDeactivate()
    {
        if (_window != null) { UnityEngine.Object.Destroy(_window.gameObject); }
        if (_button != null) { UnityEngine.Object.Destroy(_button.gameObject); }
        _window = null;
        _button = null;
        if (HUD.Instance != null && HUD.Instance.AutoDevWindow != null && HUD.Instance.AutoDevWindow.LicenseToggle != null) { HUD.Instance.AutoDevWindow.LicenseToggle.gameObject.SetActive(true); }
    }

    public void Clear()
    {
        _rules.Clear();
        _last.Clear();
        _new = new LeaderRule();
        _task = null;
    }

    // A task from before this rule keeps what the player had ticked in the game
    public LeaderRule Rule(AutoDevWorkItem task)
    {
        LeaderRule rule;
        if (_rules.TryGetValue(task.ID, out rule)) { return rule; }
        rule = new LeaderRule();
        if (task.UseOwnLicenses)
        {
            rule.Supply = SubsidiarySupply.Only;
            // The game's switch did both
            rule.Systems = LeaderSystems.OursFirst;
        }
        _rules[task.ID] = rule;
        return rule;
    }

    private static List<AutoDevWorkItem> Tasks()
    {
        List<AutoDevWorkItem> tasks = new List<AutoDevWorkItem>();
        foreach (WorkItem work in GameSettings.Instance.MyCompany.WorkItems)
        {
            AutoDevWorkItem task = work as AutoDevWorkItem;
            if (task != null) { tasks.Add(task); }
        }
        return tasks;
    }

    public static AutoDevWorkItem TaskOf(DesignDocument design)
    {
        List<AutoDevWorkItem> tasks = Tasks();
        for (int i = 0; i < tasks.Count; i++)
        {
            foreach (AutoDevWorkItem.AutoDevItem item in tasks[i].Items) { if (item.Document == design) { return tasks[i]; } }
        }
        return null;
    }

    // From none to three stars, as a number from 0 to 1
    private static double Skill(AutoDevWorkItem task)
    {
        Actor leader = task.Leader;
        return leader == null || leader.employee == null ? 0.0 : PartChoice.Clamp(leader.employee.GetSpecialization(Employee.EmployeeRole.Lead, "Automation", null) / 3.0);
    }

    // A leader came up with this product. Returns the price for companies it gets.
    public int NewProject(PartChoice choice, AutoDevWorkItem task, DesignDocument design, int usual)
    {
        LeaderRule rule = Rule(task);
        int price = rule.Price;
        if (price == LeaderRule.SamePrice)
        {
            price = usual;
            // Not a sequel, but the last thing this team made of the same type still says what the player wants
            SoftwareProduct last = null;
            for (int i = 0; i < task.PastReleases.Count; i++)
            {
                SoftwareProduct old = task.PastReleases[i];
                if (old != null && old.Type == design.Type && CompanyPrices.CanSet(old) && (last == null || old.Release > last.Release)) { last = old; }
            }
            if (last != null) { price = choice.Prices.Mode(last); }
        }
        choice.PickForPlayer(design, rule.Supply, Skill(task));
        return price;
    }

    // What the player would otherwise only find out afterwards
    public static void Tell(PartChoice choice, AutoDevWorkItem task, DesignDocument design, int price, bool sold, string problem)
    {
        string systems = LeaderSystems.List(design);
        StringBuilder parts = new StringBuilder();
        double share = 0.0;
        foreach (KeyValuePair<string, SoftwareProduct> need in design.Needs)
        {
            if (need.Value == null) { continue; }
            parts.Append(parts.Length == 0 ? "" : ", ").Append(need.Value.Name);
            float standard = SupplyLedger.PartPrice(design.SWCategory, need.Key);
            if (standard <= 0f && need.Value.HasToPay(GameSettings.Instance.MyCompany)) { share += choice.Terms(need.Value, need.Key, GameSettings.Instance.MyCompany, SDateTime.Now(), standard, design.Needs.Count).Share; }
        }
        if (parts.Length == 0 && !sold && systems == "") { return; }
        NotificationManager.AddNotification(task.Name + " starts " + design.SoftwareName + (parts.Length == 0 ? "" : ", built on " + parts + ". Tools take " + (share * 100.0).ToString("0.0") + "% of sales")
            + (systems == "" ? "" : ". Comes out on " + systems + problem)
            + (sold ? ". Price for companies: " + CompanyPrices.Name(price) : ""), Icons.Name, NotificationManager.NotificationType.Neutral);
    }

    private static bool Exists()
    {
        return GameSettings.Instance.simulation.SoftwareTypes.ContainsKey(ToolType);
    }

    // How fast a leader keeps up, compared with the game itself. Without the Software Expansion there is nothing to buy, so nothing changes.
    public double Speed(LeaderRule rule)
    {
        if (!Exists()) { return 1.0; }
        SoftwareProduct tool = rule.Tool == 0u ? null : SupplyLedger.Find(rule.Tool);
        return tool == null ? OnPaper : SpeedOf(tool);
    }

    private double SpeedOf(SoftwareProduct tool)
    {
        int old = Math.Max(0, (SDateTime.Now() - tool.Release).Year - GoodYears);
        return OnPaper + (Best - OnPaper) * PartChoice.Clamp(tool.RealQuality) * Math.Max(0.0, 1.0 - 0.15 * old);
    }

    private static int People(AutoDevWorkItem task)
    {
        HashSet<string> teams = new HashSet<string>();
        if (task != null)
        {
            teams.UnionWith(task.DesignTeams);
            teams.UnionWith(task.SDevTeams);
            teams.UnionWith(task.SecondaryDevTeams);
        }
        int people = 1;
        foreach (string name in teams)
        {
            Team team;
            if (GameSettings.Instance.sActorManager.Teams.TryGetValue(name, out team)) { people += team.GetEmployeesDirect().Count; }
        }
        return people;
    }

    private static double Monthly(SoftwareProduct tool, AutoDevWorkItem task)
    {
        if (!tool.HasToPay(GameSettings.Instance.MyCompany)) { return 0.0; }
        return tool.GetLicenseCost(true) * Math.Ceiling(People(task) / (double)PeopleALicence);
    }

    public void OnMonth(SDateTime now)
    {
        if (!Exists()) { return; }
        Company player = GameSettings.Instance.MyCompany;
        List<AutoDevWorkItem> tasks = Tasks();
        HashSet<uint> alive = new HashSet<uint>();
        for (int i = 0; i < tasks.Count; i++)
        {
            alive.Add(tasks[i].ID);
            LeaderRule rule = Rule(tasks[i]);
            SoftwareProduct tool = rule.Tool == 0u ? null : SupplyLedger.Find(rule.Tool);
            if (tool == null)
            {
                rule.Tool = 0u;
                continue;
            }
            double cost = Monthly(tool, tasks[i]);
            if (cost <= 0.0) { continue; }
            if (player.Money < cost)
            {
                rule.Tool = 0u;
                NotificationManager.AddNotification("You can no longer pay for " + tool.Name + ". " + tasks[i].Name + " works on paper now, which is slower", Icons.Name, NotificationManager.NotificationType.Warning);
                continue;
            }
            player.MakeTransaction(-cost, Company.TransactionCategory.Licenses, true, tool.Name, false);
            if (!SupplyLedger.NoMaker(tool))
            {
                tool.DevCompany.MakeTransaction(cost, Company.TransactionCategory.Licenses, true, tool.Name, true);
                tool.AddToCashflow(0, 0, 0, 0f, (float)cost, now);
            }
            rule.Paid += cost;
        }
        List<uint> known = new List<uint>(_rules.Keys);
        for (int i = 0; i < known.Count; i++) { if (!alive.Contains(known[i])) { _rules.Remove(known[i]); } }
    }

    private void Update()
    {
        SupplyLedger ledger = SupplyLedger.Instance;
        if (ledger == null || !ledger.Running || HUD.Instance == null || GameSettings.Instance == null || GameSettings.Instance.MyCompany == null) { return; }
        List<AutoDevWorkItem> tasks = Tasks();
        for (int i = 0; i < tasks.Count; i++)
        {
            if (!_rules.ContainsKey(tasks[i].ID) && _missing)
            {
                // Just made with the OK button
                _rules[tasks[i].ID] = _new;
                _new = new LeaderRule();
            }
            Help(tasks[i]);
            if (tasks[i].PortingItems.Count > 0 && Rule(tasks[i]).Systems == LeaderSystems.OnlyOurs) { LeaderSystems.KeepPorts(tasks[i]); }
        }
        _wait -= Time.unscaledDeltaTime;
        if (_wait > 0f) { return; }
        _wait = 0.2f;
        AutoDevWindow window = HUD.Instance.AutoDevWindow;
        bool open = window != null && window.Window != null && window.Window.Shown;
        _missing = open && window.Work == null;
        if (open) { AddButton(window); }
        if (_window != null && _window.Shown)
        {
            if (!open || window.Work != _task) { _window.Close(); }
            else { ShowRule(); }
        }
    }

    // The game raises this while the leader works and lowers it all the time. Only what was gained is changed.
    private void Help(AutoDevWorkItem task)
    {
        float before;
        bool known = _last.TryGetValue(task.ID, out before);
        float now = task.LastEffectiveness;
        // Only right after work: the clock says when that was
        if (known && now > 0f && SDateTime.GetMonths(task.LastEffGainTime, SDateTime.Now()) * GameSettings.DaysPerMonth < 0.1f)
        {
            double gained = now - before + Utilities.PerDay(task.LastEffLoss, Time.deltaTime, true);
            if (gained > 0.0 && gained < 1.0)
            {
                task.LastEffectiveness = Mathf.Clamp((float)(now + gained * (Speed(Rule(task)) - 1.0)), 0f, 3f);
            }
        }
        _last[task.ID] = task.LastEffectiveness;
    }

    // In the place of the game's "own licences", which this replaces
    private void AddButton(AutoDevWindow window)
    {
        if (_button == null && window.LicenseToggle != null)
        {
            Transform old = window.LicenseToggle.transform;
            _button = WindowManager.SpawnButton();
            _button.name = "SupplyChainLeader";
            _button.transform.SetParent(old.parent, false);
            _button.transform.SetSiblingIndex(old.GetSiblingIndex());
            RectTransform rect = _button.GetComponent<RectTransform>();
            RectTransform from = old.GetComponent<RectTransform>();
            rect.anchorMin = from.anchorMin;
            rect.anchorMax = from.anchorMax;
            rect.pivot = from.pivot;
            rect.sizeDelta = from.sizeDelta;
            rect.anchoredPosition = from.anchoredPosition;
            _button.GetComponentInChildren<Text>().text = "Software and prices";
            _button.onClick.AddListener(Open);
            old.gameObject.SetActive(false);
            // The words in front of it were about own licences only
            int place = _button.transform.GetSiblingIndex();
            Text label = place > 0 ? old.parent.GetChild(place - 1).GetComponent<Text>() : null;
            if (label != null)
            {
                TextLoc translate = label.GetComponent<TextLoc>();
                if (translate != null) { translate.enabled = false; }
                label.text = "Rules for the leader";
            }
        }
    }

    private LeaderRule Shown()
    {
        return _task == null ? _new : Rule(_task);
    }

    private void Open()
    {
        _task = HUD.Instance.AutoDevWindow.Work;
        if (_window == null)
        {
            // Filling a box counts as choosing its first line, which would throw away what the player chose before
            _showing = true;
            Build();
            _showing = false;
        }
        _listed = "";
        _window.Show();
        ShowRule();
    }

    private void Build()
    {
        _window = WindowManager.SpawnWindow();
        _window.OnlyHide = true;
        _window.StartHidden = false;
        _window.InitialTitle = "Software and prices";
        _window.NonLocTitle = "Software and prices";
        _window.MinSize = new Vector2(620f, 400f);
        _window.WindowSizeID = "SupplyChainLeader";
        _about = WindowManager.SpawnLabel();
        _about.horizontalOverflow = HorizontalWrapMode.Wrap;
        _about.text = "For products the leader designs. What you design yourself and hand over keeps your own choices. A leader with more stars in Automation judges software better.";
        WindowManager.AddElementToWindow(_about.gameObject, _window, new Rect(8f, 8f, -16f, 48f), new Rect(0f, 0f, 1f, 0f));
        string[] prices = new string[Prices.Length];
        for (int i = 0; i < prices.Length; i++) { prices[i] = Prices[i] == LeaderRule.SamePrice ? "Same as the last one" : CompanyPrices.Name(Prices[i]); }
        _price = Choice("Price for companies", 64f, OnPrice);
        _price.UpdateContent<string>(prices);
        _supply = Choice("Parts and tools", 100f, OnSupply);
        _supply.UpdateContent<string>(Supplies);
        _systems = Choice("Release on", 136f, OnSystems);
        _systems.UpdateContent<string>(LeaderSystems.Names);
        _where = WindowManager.SpawnLabel();
        _where.horizontalOverflow = HorizontalWrapMode.Wrap;
        WindowManager.AddElementToWindow(_where.gameObject, _window, new Rect(212f, 166f, -220f, 40f), new Rect(0f, 0f, 1f, 0f));
        _tool = Choice("Project management software", 214f, OnTool);
        _effect = WindowManager.SpawnLabel();
        _effect.horizontalOverflow = HorizontalWrapMode.Wrap;
        WindowManager.AddElementToWindow(_effect.gameObject, _window, new Rect(8f, 250f, -16f, 80f), new Rect(0f, 0f, 1f, 0f));
    }

    private GUICombobox Choice(string name, float top, UnityEngine.Events.UnityAction changed)
    {
        Text label = WindowManager.SpawnLabel();
        label.text = name;
        WindowManager.AddElementToWindow(label.gameObject, _window, new Rect(8f, top, 200f, 26f), new Rect(0f, 0f, 0f, 0f));
        GUICombobox box = WindowManager.SpawnComboBox();
        // The texts are not in the game's language files
        box.LocalizeContent = false;
        box.OnSelectedChanged.AddListener(changed);
        WindowManager.AddElementToWindow(box.gameObject, _window, new Rect(212f, top, -220f, 26f), new Rect(0f, 0f, 1f, 0f));
        return box;
    }

    private void OnPrice()
    {
        if (!_showing) { Shown().Price = Prices[_price.Selected]; }
    }

    private void OnSupply()
    {
        if (_showing) { return; }
        Shown().Supply = _supply.Selected;
        // The game uses this one for operating systems too. LeaderSystems puts that right.
        bool only = _supply.Selected == SubsidiarySupply.Only;
        if (_task != null) { _task.UseOwnLicenses = only; }
        HUD.Instance.AutoDevWindow.LicenseToggle.isOn = only;
    }

    private void OnSystems()
    {
        if (_showing) { return; }
        Shown().Systems = _systems.Selected;
        ShowRule();
    }

    private void OnTool()
    {
        if (_showing || _tool.Selected < 0 || _tool.Selected >= _tools.Count) { return; }
        Shown().Tool = _tools[_tool.Selected];
        ShowRule();
    }

    private void ShowRule()
    {
        LeaderRule rule = Shown();
        _showing = true;
        int price = Math.Max(0, Array.IndexOf(Prices, rule.Price));
        if (_price.Selected != price) { _price.Selected = price; }
        if (_supply.Selected != rule.Supply) { _supply.Selected = rule.Supply; }
        if (_systems.Selected != rule.Systems) { _systems.Selected = rule.Systems; }
        _where.text = LeaderSystems.Explain(rule.Systems);
        ListTools(rule);
        int tool = Math.Max(0, _tools.IndexOf(rule.Tool));
        if (_tool.Selected != tool) { _tool.Selected = tool; }
        _showing = false;
        if (!Exists())
        {
            _effect.text = "There is no project management software in this game, so the leader works at the usual speed.";
            return;
        }
        SoftwareProduct used = rule.Tool == 0u ? null : SupplyLedger.Find(rule.Tool);
        _effect.text = "The leader keeps up at " + Math.Round(Speed(rule) * 100.0) + "% of the usual speed. Too slow means more mistakes."
            + (used == null ? " On paper it always works, but slowly." : " You pay " + Utilities.Currency(Monthly(used, _task), true, false) + " a month, one licence for every " + PeopleALicence + " people in its teams. " + Utilities.Currency(rule.Paid, true, false) + " so far. Software older than " + GoodYears + " years helps less every year.");
    }

    // The best ones on sale, and the player's own
    private void ListTools(LeaderRule rule)
    {
        List<SoftwareProduct> found = new List<SoftwareProduct>();
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
        {
            if (p.Type == null || p.Type.Name != ToolType || p.IsMock) { continue; }
            if (p.ID == rule.Tool || p.DevCompany == player || (!p.InHouse && (now - p.Release).Year < 8)) { found.Add(p); }
        }
        found.Sort(delegate(SoftwareProduct a, SoftwareProduct b) { return SpeedOf(b).CompareTo(SpeedOf(a)); });
        List<string> names = new List<string>();
        _tools.Clear();
        _tools.Add(0u);
        names.Add("None, on paper");
        for (int i = 0; i < found.Count; i++)
        {
            if (i >= 15 && found[i].ID != rule.Tool && found[i].DevCompany != player) { continue; }
            double cost = Monthly(found[i], _task);
            _tools.Add(found[i].ID);
            names.Add(found[i].Name + ": " + Math.Round(SpeedOf(found[i]) * 100.0) + "% speed, " + (cost <= 0.0 ? "free" : Utilities.Currency(cost, true, false) + " a month"));
        }
        string all = string.Join("\n", names.ToArray());
        if (all == _listed) { return; }
        _listed = all;
        _tool.UpdateContent<string>(names);
        _tool.Selected = Math.Max(0, _tools.IndexOf(rule.Tool));
    }

    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCLEAD1");
        foreach (KeyValuePair<uint, LeaderRule> r in _rules) { text.Append('|').Append(r.Key).Append(':').Append(r.Value.Price).Append(':').Append(r.Value.Supply).Append(':').Append(r.Value.Tool).Append(':').Append(r.Value.Paid.ToString("R", c)).Append(':').Append(r.Value.Systems); }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] all = text.Split('|');
        if (all[0] != "SCLEAD1") { return; }
        for (int i = 1; i < all.Length; i++)
        {
            string[] f = all[i].Split(':');
            if (f.Length != 5 && f.Length != 6) { continue; }
            LeaderRule rule = new LeaderRule();
            rule.Price = int.Parse(f[1], c);
            rule.Supply = int.Parse(f[2], c);
            rule.Tool = uint.Parse(f[3], c);
            rule.Paid = double.Parse(f[4], c);
            // Saved before this was a choice of its own: "only ours" then also put our systems first
            rule.Systems = f.Length == 6 ? Math.Max(LeaderSystems.Everywhere, Math.Min(LeaderSystems.OnlyOurs, int.Parse(f[5], c))) : rule.Supply == SubsidiarySupply.Only ? LeaderSystems.OursFirst : LeaderSystems.Everywhere;
            _rules[uint.Parse(f[0], c)] = rule;
        }
        if (_rules.Count > 0) { Debug.Log("Supply Chain Contracts: own leaders " + text); }
    }
}
