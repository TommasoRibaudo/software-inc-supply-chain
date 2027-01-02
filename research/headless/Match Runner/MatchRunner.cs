using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

// Test tool, only for the private copy of the game that run.py makes. Never install it in the real game.
// Plays the matches listed in its settings file, saves each one, then writes "RUNNER all done" to the log. run.py stops the game then.
// [Jobs]  start save|days to skip|random seed (0 = keep the one in the save)|name for the result|product for the player ; next job ; ...
// Product for the player is optional: type:best or worst:business reputation, for example Processor:best:1
// Or a new product of about that quality, in the category named: Database Software/Database Server:q0.75:0.56. Nobody else loses one for it.
// With a fourth number they get a new one every so many days, as if they released a new generation: Processor:best:1:36
// Then, also optional: make:best or worst:type. The player and a new subsidiary of theirs each build that type from the best or worst parts on sale
// (a part the player owns comes first). Saved once in beta as name_B. "look" only reports the player's projects in beta.
// Or: subs:best or worst:number. The player gets that many companies that make many products, all running by themselves, and a recent part of every type.
// With :computers at the end the companies are computer makers and the parts are computer parts.
// Or: move. After the days the company moves to an empty plot, as in the game's menu, and plays the same number of days again.
// A start save called NEW:2000 is a new game from that year, with the data packs in the setting Packs switched on.
// With :order at the end the player also orders a game from one of them, built on the worst parts of other companies.
// Or: auto:type, for example auto:Game. Three leaders each design a product of that type for the player, with the parts rule Free choice, Prefer ours and Only ours,
// the first one on paper and the others with the best project management software. The mod's windows are opened and clicked too. auto:Game:show also stops at each window for a picture, which needs a window (run.py --window).
// Or: store. The player opens the design window of a distribution platform, and builds one from the best tools on sale (their own first). store:show also stops for a picture.
// Or: toggle. The contracts mod is switched off and on, see ToggleLook.
// Or: broken. The contracts mod gets its save data back damaged, see ToggleLook.
// Or: news. After the days the newspaper and "Supply chain" of some companies and products are opened, see NewsLook.
public class MatchRunner : ModBehaviour
{
    private string[] _jobs = new string[0];
    private int _next = 0;
    private int _state = 0;      // 0 menu or finished match, 1 loading, 2 ready to play, 3 saved, 4 own project in beta, 5 beta saved, 6 released
    private float _wait = 0f;
    private bool _new = false;
    private bool _moved = false;
    private float _began = 0f;
    private bool _hooked = false;
    private SoftwareAlpha _own = null;
    private uint _ownID = 0;
    private SoftwareProduct _product = null;
    private SimulatedCompany.ProductPrototype _ordered = null;

    public override void OnActivate()
    {
        string jobs = LoadSetting("Jobs", "");
        _jobs = jobs.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        if (!_hooked)
        {
            _hooked = true;
            GameSettings.GameReady += OnGameReady;
        }
        _wait = Time.realtimeSinceStartup + 3f;
        Debug.Log("RUNNER start, jobs: " + _jobs.Length);
    }

    public override void OnDeactivate()
    {
        if (_hooked) { GameSettings.GameReady -= OnGameReady; }
        _hooked = false;
        _jobs = new string[0];
    }

    private void OnGameReady(object sender, EventArgs e)
    {
        if (_state != 1) { return; }
        if (_new)
        {
            // For a new game this comes twice: before and after the years before the start
            bool any = false;
            foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(true)) { any = true; break; }
            if (GameSettings.Instance.PreSimActive || !any) { return; }
            Debug.Log("RUNNER new game ready after " + (Time.realtimeSinceStartup - _began) + " s, " + SDateTime.Now().ToString());
            _new = false;
        }
        _state = 2;
        _wait = Time.realtimeSinceStartup + 1f;
    }

    private void Update()
    {
        if (_jobs.Length == 0 || Time.realtimeSinceStartup < _wait) { return; }
        if (_state == 3) { _state = 0; }
        if (_state == 0) { StartNext(); }
        else
        {
            try
            {
                if (_state == 2) { Prepare(); }
                else if (_state == 10) { NewGame(); }
                else if (_state == 4) { SaveBeta(); }
                else if (_state == 5) { Release(); }
                else if (_state == 6) { Follow(); }
                else if (_state == 20) { AutoStep(); }
                else if (_state == 21) { AutoWork(); }
                else if (_state == 29) { StoreOpen(); }
                else if (_state == 30) { StoreWindow(); }
                else if (_state == 31) { StoreBuild(); }
                else if (_state == 32) { StorePlay(); }
                else if (_state >= 33 && _state <= 38) { DealWindow(); }
                else if (_state >= 40 && _state <= 42) { PriceStep(); }
                else if (_state >= 50 && _state <= 52) { DesignStep(); }
                else if (_state == 60) { LookAtNews(); }
            }
            catch (Exception e)
            {
                Debug.Log("RUNNER failed: " + e.ToString() + (e.InnerException == null ? "" : " INNER " + e.InnerException.ToString()));
                _jobs = new string[0];
            }
        }
    }

    private void StartNext()
    {
        if (_next >= _jobs.Length)
        {
            Debug.Log("RUNNER all done");
            _jobs = new string[0];
            return;
        }
        // The menu sets this at the end of its own start-up. Loading before that fails.
        if (SaveGameManager.Instance == null)
        {
            _wait = Time.realtimeSinceStartup + 3f;
            return;
        }
        string start = _jobs[_next].Split('|')[0];
        _moved = false;
        if (start.StartsWith("NEW:"))
        {
            string[] packs = LoadSetting("Packs", "").Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);   // none: the base game
            int on = 0;
            for (int i = 0; i < GameData.ModPackages.Count; i++)
            {
                ModPackage pack = GameData.ModPackages[i];
                pack.Enabled = Array.IndexOf(packs, pack.ToString()) >= 0;
                if (pack.Enabled) { on++; }
            }
            Debug.Log("RUNNER packs switched on: " + on + " of " + packs.Length);
            if (on != packs.Length)
            {
                // The Workshop packs load a little later
                _wait = Time.realtimeSinceStartup + 2f;
                return;
            }
            _state = 10;
            _wait = Time.realtimeSinceStartup + 3f;
            if (GameSettings.Instance != null) { GameSettings.UnloadNow(); }
            SceneManager.LoadScene("Customization");
            return;
        }
        SaveGame save = SaveGameManager.FindSave(start);
        if (save == null)
        {
            _wait = Time.realtimeSinceStartup + 2f;
            Debug.Log("RUNNER waiting for save " + start);
            return;
        }
        _state = 1;
        Debug.Log("RUNNER loading " + start + " at " + Time.realtimeSinceStartup);
        try
        {
            SaveGameManager.LoadGame(save, null, new SDateTime(), false, true, true, false);
        }
        catch (Exception e)
        {
            Debug.Log("RUNNER failed: " + e.ToString());
            _jobs = new string[0];
        }
    }

    // What the character screen does when the player starts on an empty plot
    private void NewGame()
    {
        ActorCustomization screen = ActorCustomization.Instance;
        if (screen == null)
        {
            _wait = Time.realtimeSinceStartup + 1f;
            return;
        }
        int seed = int.Parse(_jobs[_next].Split('|')[2]);
        if (seed != 0) { UnityEngine.Random.InitState(seed); }
        // The screen starts at Beginner as long as there is no saved game, and at Medium after that, so the first match would differ from the rest
        GameData.SelectedDifficulty = DifficultyValues.GetDifficulty("Medium");
        GameData.CompanyName = "SC Test";
        GameData.StartingMoney = 1000000.0;
        GameData.LoanAmount = 0;
        GameData.EditMode = false;
        GameData.CampaignMode = false;
        GameData.CompanyLogo = SDFCreator.SerializeTree(screen.Logo);
        GameData.ActiveYear = int.Parse(_jobs[_next].Split('|')[0].Substring(4)) - 1900;
        GameSettings.DaysPerMonth = 1;
        GameData.Founders = screen.GenerateActors();
        GameData.CompanyData = null;
        // With a company or building to load, the game skips the years before the start
        GameData.LoadCompanyOnLoad = false;
        GameData.LoadBuildingOnLoad = false;
        GameData.LoadFile = null;
        GameData.RestartCompany = false;
        _new = true;
        _state = 1;
        _began = Time.realtimeSinceStartup;
        SceneManager.LoadScene("MainScene");
    }

    private void Move(int days)
    {
        Example.SkipDay(days);
        Debug.Log("RUNNER moving to another plot");
        byte[] data = GameReader.CreateDictionaryData(GameReader.NewLoadMode.Company, (Writeable.LoadType)0, 0);
        GameData.DaysPerMonth = GameSettings.DaysPerMonth;
        _moved = true;
        _state = 1;
        SaveGameManager.LoadGame(null, data, SDateTime.Now(), false, true, false, false);
    }

    // The player gets a part or tool of at most a year old, so the test shows who buys it from then on.
    // Its maker releases a new one at once. Otherwise the market would lose a rival exactly when the player enters it.
    private void GiveToPlayer(string[] want, string word)
    {
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        if (want[1].StartsWith("q"))
        {
            GiveMade(want, word, player, now);
            return;
        }
        SoftwareProduct pick = null;
        foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
        {
            if (p.Type.Name != want[0] || p.InHouse || p.IsMock || (now - p.Release).Year >= 1 || !p.FairPrice(now)) { continue; }
            // "online": the best one that needs servers, if there is one
            if (want[1] == "online" && pick != null && (p.ServerReq > 0f) != (pick.ServerReq > 0f))
            {
                if (p.ServerReq > 0f) { pick = p; }
                continue;
            }
            if (pick == null || (want[1] != "worst" ? p.RealQuality > pick.RealQuality : p.RealQuality < pick.RealQuality)) { pick = p; }
        }
        SimulatedCompany maker = pick == null ? null : pick.DevCompany as SimulatedCompany;
        SoftwareCategory kind = pick == null ? null : pick.Category;
        if (pick == null)
        {
            // Nobody released one lately: a company that made the last one makes it for the player
            SoftwareProduct last = null;
            foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
            {
                SimulatedCompany ai = p.DevCompany as SimulatedCompany;
                if (p.Type.Name == want[0] && !p.InHouse && !p.IsMock && ai != null && !ai.Bankrupt && !ai.IsPlayerOwned(true) && (last == null || p.Release > last.Release)) { last = p; }
            }
            if (last != null) { pick = Release((SimulatedCompany)last.DevCompany, last.Category, now); }
        }
        if (pick == null)
        {
            Debug.Log("RUNNER " + word + " nothing: no recent " + want[0]);
            return;
        }
        // "sole": the player bought everything of this type that is still modern
        bool sole = want.Length > 4 && want[4] == "sole";
        if (sole && word == "gave")
        {
            List<SoftwareProduct> rivals = new List<SoftwareProduct>();
            foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
            {
                if (p != pick && p.Type.Name == want[0] && !p.InHouse && !p.IsMock && p.DevCompany is SimulatedCompany && (now - p.Release).Year < 5) { rivals.Add(p); }
            }
            for (int i = 0; i < rivals.Count; i++) { rivals[i].Trade(player, now); }
            Debug.Log("RUNNER part sole seller, bought " + rivals.Count);
        }
        if (!sole && maker != null && !maker.Bankrupt)
        {
            SoftwareProduct rival = Release(maker, kind, now);
            Debug.Log("RUNNER part rival " + (rival == null ? "none" : rival.ID + " quality " + N(rival.RealQuality)) + " against " + N(pick.RealQuality));
        }
        pick.Trade(player, now);
        if (want[1] == "online")
        {
            // Online features are optional and come late, so without one it gets the need of a typical one
            bool own = pick.ServerReq > 0f;
            if (!own) { pick.ServerReq = 0.0005f; }
            Debug.Log("RUNNER online " + pick.ID + " need " + pick.ServerReq.ToString("R", CultureInfo.InvariantCulture) + (own ? "" : " made up"));
            // More than enough servers, so that what they carry can be read
            TestServer host = new TestServer();
            host.ServerName = "Test servers";
            host.Power = 1e9f;
            GameSettings.Instance.AddServer(host);
            GameSettings.Instance.GetServerGroup(host.ServerName).RefreshPower();
            GameSettings.Instance.RegisterWithServer(host.ServerName, pick, true);
            _online = pick;
        }
        Example.SetBusinessRep(float.Parse(want[2], CultureInfo.InvariantCulture));
        Debug.Log("RUNNER " + word + " product " + pick.ID + " to the player, owned: " + (pick.DevCompany == player) + ", reputation " + player.BusinessReputation);
    }

    // Made by the company that released most of this category, or else the one with the most products
    private static void GiveMade(string[] want, string word, Company player, SDateTime now)
    {
        string[] kind = want[0].Split('/');
        SoftwareType type = GameSettings.Instance.simulation.SoftwareTypes[kind[0]];
        SoftwareCategory category = type.Categories[kind[1]];
        SimulatedCompany maker = null;
        int most = -1;
        foreach (Company company in GameSettings.Instance.simulation.GetAllCompanies())
        {
            SimulatedCompany ai = company as SimulatedCompany;
            if (ai == null || ai.Bankrupt || ai.IsPlayerOwned(true)) { continue; }
            int has = ai.Products.Count;
            for (int i = 0; i < ai.Products.Count; i++) { if (ai.Products[i].Category == category) { has += 1000; } }
            if (has <= most) { continue; }
            most = has;
            maker = ai;
        }
        SoftwareProduct made = maker == null ? null : Made(maker, type, category, float.Parse(want[1].Substring(1).Split('n')[0], CultureInfo.InvariantCulture), now);
        if (made == null)
        {
            Debug.Log("RUNNER " + word + " nothing: " + want[0] + " cannot be made yet");
            return;
        }
        made.Trade(player, now);
        // "q0.75n0.8": the player is also known for this category, from 0 to 1
        if (want[1].IndexOf('n') > 0 && word == "gave")
        {
            float name = float.Parse(want[1].Split('n')[1], CultureInfo.InvariantCulture);
            int step = Math.Max(1, (int)(category.Popularity * MarketSimulation.FanPopulation / 200f));
            for (int i = 0; i < 200 && player.GetReputation(category) < name; i++) { player.AddFans(step, category); }
            Debug.Log("RUNNER name " + N(player.GetReputation(category)) + " with " + player.Fans + " fans");
        }
        Example.SetBusinessRep(float.Parse(want[2], CultureInfo.InvariantCulture));
        Debug.Log("RUNNER " + word + " product " + made.ID + " to the player, owned: " + (made.DevCompany == player) + ", quality " + N(made.RealQuality) + ", price " + made.Price.ToString("0.00", CultureInfo.InvariantCulture) + ", cash " + player.Money.ToString("0", CultureInfo.InvariantCulture) + ", " + now.ToString());
    }

    private SoftwareProduct _online = null;

    // What the game asks for and what the servers really carried in the last hour
    private void ShowServers(string when)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(true))
        {
            if (p.DevCompany != GameSettings.Instance.MyCompany || p.ServerReq <= 0f) { continue; }
            Debug.Log("RUNNER " + when + " server need " + p.ID + " " + p.Type.Name + ": per user " + p.ServerReq.ToString("R", c) + ", users " + p.Userbase + ", load " + Utilities.BandwidthFactor(p.GetLoadRequirement(), SDateTime.Now()).ToString("0.0", c));
        }
        ServerGroup group = _online == null ? null : GameSettings.Instance.GetServerGroup("Test servers");
        if (group != null) { Debug.Log("RUNNER " + when + " servers carried " + group.LastUsed.ToString("0.0", c) + " for " + group.Items.Count + " items"); }
    }

    private static SoftwareProduct Release(SimulatedCompany maker, SoftwareCategory kind, SDateTime now)
    {
        SoftwareProduct made = maker.ReleaseNow(kind.Parent, kind, now);
        if (made != null) { GameSettings.Instance.simulation.AddProduct(made, false); }
        return made;
    }

    private static string N(double x)
    {
        return x.ToString("0.0000", CultureInfo.InvariantCulture);
    }

    private void Look()
    {
        foreach (WorkItem work in GameSettings.Instance.MyCompany.WorkItems)
        {
            SoftwareAlpha a = work as SoftwareAlpha;
            if (a != null && a.InBeta) { Debug.Log("RUNNER beta " + a.SWID + " quality " + N(a.GetQuality())); }
        }
    }

    private Dictionary<string, SoftwareProduct> Parts(SoftwareProduct model, bool best)
    {
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        Dictionary<string, SoftwareProduct> parts = new Dictionary<string, SoftwareProduct>();
        foreach (string need in model.Type.GetNeeds(model.Features, model.Category.Name))
        {
            SoftwareProduct pick = null;
            foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
            {
                if (p.Type.Name != need || p.InHouse || p.IsMock || (now - p.Release).Year >= 5 || !p.FairPrice(now)) { continue; }
                if (pick != null && pick.DevCompany == player) { break; }
                if (pick == null || p.DevCompany == player || (best ? p.RealQuality > pick.RealQuality : p.RealQuality < pick.RealQuality)) { pick = p; }
            }
            if (pick == null) { continue; }
            parts[need] = pick;
            Debug.Log("RUNNER part " + need + " " + pick.ID + " quality " + N(pick.RealQuality) + (pick.DevCompany == player ? " own" : ""));
        }
        return parts;
    }

    // The game switches a mod off after an error that the mod does not catch itself, and hides what went wrong
    private static void Problem(string step, Exception e)
    {
        Debug.Log("RUNNER own store problem while " + step + ": " + e.Message + " " + e.StackTrace.Replace("at ", "in "));
    }

    private static List<UnityEngine.UI.Button> StoreButtons(string when)
    {
        List<UnityEngine.UI.Button> found = new List<UnityEngine.UI.Button>();
        foreach (UnityEngine.UI.Button b in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Button>())
        {
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++) { if (b.onClick.GetPersistentMethodName(i) == "OpenDistribution") { found.Add(b); } }
        }
        string text = "";
        for (int i = 0; i < found.Count; i++) { text += " " + found[i].name + " works " + found[i].interactable; }
        Debug.Log("RUNNER own store buttons " + when + ": " + found.Count + text);
        return found;
    }

    private static string Place(Transform x)
    {
        string text = "";
        while (x != null)
        {
            RectTransform q = x as RectTransform;
            string parts = "";
            foreach (Component c in x.GetComponents<Component>()) { if (c is UnityEngine.UI.LayoutGroup || c is UnityEngine.UI.LayoutElement || c is UnityEngine.UI.ContentSizeFitter || c is UnityEngine.UI.ScrollRect || c is UnityEngine.UI.Mask) { parts += " " + c.ToString(); } }
            text += "\n   " + x.name + " #" + x.GetSiblingIndex() + "/" + (x.parent == null ? 0 : x.parent.childCount) + " on " + x.gameObject.activeSelf + (q == null ? "" : " rect " + q.rect + " anchors " + q.anchorMin + q.anchorMax + " pivot " + q.pivot + " offsets " + q.offsetMin + q.offsetMax) + parts;
            x = x.parent;
            if (x != null && x.GetComponent<GUIWindow>() != null) { break; }
        }
        return text;
    }

    private static void Tree(Transform x, string before, int deep)
    {
        RectTransform q = x as RectTransform;
        UnityEngine.UI.Text words = x.GetComponent<UnityEngine.UI.Text>();
        Debug.Log("RUNNER own store tree " + before + x.name + " on " + x.gameObject.activeSelf + (q == null ? "" : " " + q.rect) + (words == null ? "" : " \"" + words.text + "\""));
        if (deep <= 0) { return; }
        for (int i = 0; i < x.childCount; i++) { Tree(x.GetChild(i), before + "  ", deep - 1); }
    }

    private void StoreOpen()
    {
        try
        {
            // One day first, so the mod has seen the market
            Example.SkipDay(1);
            Debug.Log("RUNNER own store: a day passed, window there " + (HUD.Instance.digitalDistributionWindow != null) + ", design window there " + (HUD.Instance.docWindow != null));
            StoreButtons("before");
            HUD.Instance.digitalDistributionWindow.OpenDistribution();
        }
        catch (Exception e) { Problem("opening", e); }
        _state = 30;
        _wait = Time.realtimeSinceStartup + 2f;
    }

    private bool _again = false;

    private void StoreWindow()
    {
        // Opened a second time without closing it, as with an impatient click
        if (!_again)
        {
            _again = true;
            try
            {
                StoreLook();
                foreach (UnityEngine.UI.Button b in StoreButtons("while open")) { if (b.interactable) { b.onClick.Invoke(); } }
            }
            catch (Exception e) { Problem("opening again", e); }
            _wait = Time.realtimeSinceStartup + 1f;
            return;
        }
        _again = false;
        _state = 31;
        _wait = Time.realtimeSinceStartup + (_jobs[_next].Split('|')[5].EndsWith(":show") ? 45f : 0.5f);
        try { StoreLook(); }
        catch (Exception e) { Problem("looking", e); }
    }

    private void StoreLook()
    {
        DesignDocumentWindow window = HUD.Instance.docWindow;
        Debug.Log("RUNNER own store window shown " + window.Window.Shown + ", modal " + window.Window.Modal + ", list visible " + window.NeedsRect.gameObject.activeInHierarchy + ", asks for " + window.NeedsList.Count);
        if (_again)
        {
            Debug.Log("RUNNER own store place of list" + Place(window.NeedsRect));
            Debug.Log("RUNNER own store place of heading" + Place(window.NeedsLabel.transform));
            Debug.Log("RUNNER own store place of name" + Place(window.ProductName.transform));
        }
        foreach (KeyValuePair<UnityEngine.UI.Button, KeyValuePair<string, SoftwareProduct>> need in window.NeedsList)
        {
            Debug.Log("RUNNER own store asks " + need.Value.Key + ", chosen " + (need.Value.Value == null ? "nothing" : need.Value.Value.Name) + ", active " + need.Key.gameObject.activeSelf + ", button " + need.Key.GetComponentInChildren<UnityEngine.UI.Text>().text);
        }
    }

    private void StoreBuild()
    {
        try
        {
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        MarketSimulation sim = GameSettings.Instance.simulation;
        SoftwareType type = sim.DigitalDistSoft;
        SoftwareCategory category = null;
        foreach (SoftwareCategory c in type.Categories.Values) { category = c; break; }
        // The same work as the newest platform of another company, but as the type is today
        SoftwareProduct model = null;
        for (int i = 0; i < sim.DistributionPlatforms.Count; i++) { if (model == null || sim.DistributionPlatforms[i].Software.Release > model.Release) { model = sim.DistributionPlatforms[i].Software; } }
        FeatureBase[] features = new FeatureBase[model.Features.Length];
        for (int i = 0; i < features.Length; i++) { features[i] = type.Features[model.Features[i].Name]; }
        Dictionary<string, SoftwareProduct> parts = new Dictionary<string, SoftwareProduct>();
        foreach (string need in type.GetNeeds(features, category.Name))
        {
            SoftwareProduct pick = null;
            foreach (SoftwareProduct p in sim.GetAllProducts(false))
            {
                if (p.Type.Name != need || p.InHouse || p.IsMock || (now - p.Release).Year >= 5 || !p.FairPrice(now)) { continue; }
                if (pick == null || (p.DevCompany == player && pick.DevCompany != player) || ((p.DevCompany == player || pick.DevCompany != player) && p.RealQuality > pick.RealQuality)) { pick = p; }
            }
            Debug.Log("RUNNER own store needs " + need + ": " + (pick == null ? "nobody sells one" : pick.ID + " quality " + N(pick.RealQuality) + (pick.DevCompany == player ? " own" : "")));
            if (pick != null) { parts[need] = pick; }
        }
        // The tools are only asked for while the window is open
        try { HUD.Instance.docWindow.Window.Close(); }
        catch (Exception e) { Problem("closing", e); }
        List<SoftwareProduct> tools = new List<SoftwareProduct>(parts.Values);
        DesignDocument design = new DesignDocument("SC Store", type, category, parts, new SoftwareProduct[0], 0f, false, new double[] { 1.0, 1.0, 1.0 }, now, player, null, false, 0.0,
            features, new Dictionary<string, TechLevel>(model.TechLevels), null, null, null, null, null, tools, false, 0u, null);
        design.LeadWork = new Dictionary<Employee, float>();
        for (int i = 0; i < design.Features.Length; i++) { design.Features[i].Progress = design.Features[i].DevTime; }
        design.LastProgress = 1f;
        player.AddWorkItem(design);
        HashSet<WorkItem> before = new HashSet<WorkItem>(player.WorkItems);
        SoftwareAlpha alpha = design.PromoteAction() as SoftwareAlpha;
        foreach (WorkItem w in player.WorkItems) { if (!before.Contains(w) && w is SoftwareAlpha) { alpha = (SoftwareAlpha)w; } }
        // A day in development, so the price of the tools is agreed
        Example.SkipDay(1);
        for (int i = 0; i < alpha.Features.Length; i++)
        {
            SoftwareWorkItem.FeatureProgress f = alpha.Features[i];
            f.Progress = f.CDevTime;
            f.ArtProgress = f.ADevTime;
            f.Qual = 0.8;
            f.Qual2 = 0.8;
        }
        alpha.PromoteAction();
        alpha.Bugs = 0f;
        _own = alpha;
        Debug.Log("RUNNER own store in beta " + alpha.InBeta + ", number " + alpha.SWID);
        _state = 32;
        _wait = Time.realtimeSinceStartup + 1f;
        }
        catch (Exception e)
        {
            Problem("building", e);
            Debug.Log("RUNNER failed: store");
            _jobs = new string[0];
        }
    }

    // exclusive:small or big:strong or weak:good or poor:only or all:price
    // The player takes over the biggest or smallest maker of computer systems and releases a new system and a new 2D editor of about the same quality in every match.
    // The editor runs on all systems, or only on the player's. Nothing else differs. Price: of the system, 1 is the fair price. The usual advertising goes on every month.
    // Instead of the 2D editor another type can be the last word, for example exclusive:small:strong:good:only:1:Office Software
    private void Exclusive(string[] want, int days, int seed)
    {
        MarketSimulation sim = GameSettings.Instance.simulation;
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        if (seed != 0)
        {
            sim.Random = new System.Random(seed);
            UnityEngine.Random.InitState(seed);
        }
        Dictionary<Company, double> users = new Dictionary<Company, double>();
        foreach (SoftwareProduct p in sim.GetAllProducts(false))
        {
            SimulatedCompany c = p.DevCompany as SimulatedCompany;
            if (c == null || c.Bankrupt || c == sim.PublicDomain || p.IsMock || p.InHouse || p.Type.Name != "Operating System" || p.Category.Name != "Computer" || p.Userbase <= 0) { continue; }
            double sum;
            users.TryGetValue(c, out sum);
            users[c] = sum + p.Userbase;
        }
        SimulatedCompany maker = null;
        foreach (KeyValuePair<Company, double> u in users)
        {
            if (u.Value < 200000.0) { continue; }
            if (maker == null || (want[1].StartsWith("big") ? u.Value > users[maker] : u.Value < users[maker])) { maker = (SimulatedCompany)u.Key; }
        }
        SoftwareType systems = sim.SoftwareTypes["Operating System"];
        SoftwareProduct system = Made(maker, systems, systems.Categories["Computer"], want[3] == "good" ? 0.9f : 0.45f, now);
        SoftwareType kind = sim.SoftwareTypes[want.Length > 6 ? want[6] : "2D Editor"];
        SoftwareCategory category = null;
        foreach (SoftwareCategory c in kind.Categories.Values) { category = c; break; }
        // A strong editor is the work of the most creative company there is: the game counts creativity as much as quality
        SimulatedCompany author = maker;
        if (want[2] == "strong") { foreach (SimulatedCompany c in sim.Companies.Values) { if (!c.Bankrupt && c.LeadDesigner != null && (author.LeadDesigner == null || c.LeadDesigner.Creativity > author.LeadDesigner.Creativity)) { author = c; } } }
        SoftwareProduct app = Made(author, kind, category, want[2] == "strong" ? 0.95f : 0.45f, now);
        if (system == null || app == null) { Debug.Log("RUNNER failed: no system or app"); }
        List<SoftwareProduct> line = new List<SoftwareProduct>();
        foreach (SoftwareProduct p in maker.Products) { if (!p.IsMock && p.Type == systems && p.Category.Name == "Computer") { line.Add(p); } }
        for (int i = 0; i < line.Count; i++) { line[i].Trade(player, now); }
        app.Trade(player, now);
        if (!player.Products.Contains(system)) { system.Trade(player, now); }
        // bigfamous or smallfamous: everybody knows the maker of the system too
        player.AddFans(want[1].EndsWith("famous") ? 2000000000 : 3000000, system.Category);
        // The industry standard: everybody knows who makes it
        player.AddFans(want[2] == "strong" ? 2000000000 : 3000000, category);
        double ask = want.Length > 5 ? double.Parse(want[5], CultureInfo.InvariantCulture) : 1.0;
        if (ask != 1.0)
        {
            system.Price = (float)(system.Price * ask);
            system.OriginalPrice = system.Price;
            system.LowestPrice = system.Price;
        }
        List<SoftwareProduct> on = new List<SoftwareProduct>(app.GetOSs());
        for (int i = 0; i < on.Count; i++) { app.RemoveOS(on[i]); }
        app.AddOS(system);
        // Everybody who can run it: the systems people use, of all makers
        if (want[4] == "all") { foreach (SoftwareProduct p in sim.GetAllProducts(false)) { if (p != system && !p.IsMock && !p.InHouse && p.Type == systems && p.Category.Name == "Computer" && p.Userbase > 0) { app.AddOS(p); } } }
        else { for (int i = 0; i < line.Count; i++) { if (line[i] != system && line[i].Userbase > 0) { app.AddOS(line[i]); } } }
        // Where it runs decides who can wait for it, exactly as for the hits of other companies
        app.Followers = want[2] == "strong" ? (uint)(sim.GetFollowerReach(kind, category, app.GetOSs()) * 0.1f * 0.95f) : 0u;
        double before = player.Money;
        double old = 0.0;
        foreach (SoftwareProduct p in player.Products) { old += p.Sum; }
        system.SetAwareness(1f, false);
        app.SetAwareness(1f, false);
        Debug.Log("RUNNER part exclusive start " + string.Join(":", want) + " system " + system.ID + " quality " + N(system.RealQuality) + " price " + N(system.Price) + " creativity " + N(system.CreativityScore) + ", app " + app.ID + " quality " + N(app.RealQuality) + " creativity " + N(app.CreativityScore) + " price " + N(app.Price) + ", followers " + app.Followers + ", reputation " + N(player.GetReputation(system.Category)) + " " + N(player.GetReputation(category)) + ", " + Market(player));
        float began = Time.realtimeSinceStartup;
        for (int i = 1; i <= days; i++)
        {
            Example.SkipDay(1);
            system.AddToMarketing(0.1f);
            app.AddToMarketing(0.1f);
            if (i % 12 == 0 || i == 3) { Debug.Log("RUNNER part exclusive month " + i + " system " + system.UnitSum + " " + N(system.Sum) + ", app " + app.UnitSum + " " + N(app.Sum) + ", best rival editor " + Rival(app) + ", boost " + N(system.OSSalesBoost) + ", factor " + N(system.PriceChangeFact) + " " + N(app.PriceChangeFact) + ", " + Market(player)); }
        }
        double all = 0.0;
        foreach (SoftwareProduct p in player.Products) { all += p.Sum; }
        Debug.Log("RUNNER part exclusive end " + string.Join(":", want) + " system " + N(system.Sum) + " app " + N(app.Sum) + " all " + N(all - old) + " cash " + N(player.Money - before));
        Debug.Log("RUNNER played " + _jobs[_next].Split('|')[3] + " to " + SDateTime.Now().ToString() + " in " + (Time.realtimeSinceStartup - began) + " s");
        SaveGameManager.Instance.SaveMyGame(_jobs[_next].Split('|')[3], null, false, true, null);
        _next++;
        _state = 3;
        _wait = Time.realtimeSinceStartup + 3f;
    }

    private static SoftwareProduct Made(SimulatedCompany maker, SoftwareType type, SoftwareCategory category, float quality, SDateTime now)
    {
#if SWINCBETA1
        float usual = maker.AverageQuality;
        maker.AverageQuality = quality;
#else
        // In 2.0 the quality is a skill of the CEO, so another one makes this product
        CEO usual = maker.CurrentCEO;
        SDateTime hired = usual.Hired;
        maker.SetCEO(new CEO(usual.ID, usual.Name, usual.Business, usual.Marketing, quality, usual.ExpectedSalary, usual.Birthday, usual.Hired, usual.Experience, usual.StyleGen, usual.CompanyType), now);
#endif
        SoftwareProduct made = null;
        for (int i = 0; i < 20 && made == null; i++) { made = maker.ReleaseNow(type, category, now); }
#if SWINCBETA1
        maker.AverageQuality = usual;
#else
        maker.SetCEO(usual, now);
        usual.Hired = hired;
#endif
        if (made != null) { GameSettings.Instance.simulation.AddProduct(made, false); }
        return made;
    }

    // Units of the best selling app of the same kind on the market for less than three years
    private static string Rival(SoftwareProduct app)
    {
        uint best = 0u;
        foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false)) { if (p != app && !p.IsMock && p.Category == app.Category && (SDateTime.Now() - p.Release).Year < 3 && p.UnitSum > best) { best = p.UnitSum; } }
        return best.ToString();
    }

    // People who use a computer system of the player, and of everybody else
    private static string Market(Company player)
    {
        double mine = 0.0;
        double all = 0.0;
        foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
        {
            if (p.IsMock || p.Type.Name != "Operating System" || p.Category.Name != "Computer") { continue; }
            all += p.Userbase;
            if (p.DevCompany == player) { mine += p.Userbase; }
        }
        return "users " + N(mine) + " of " + N(all);
    }

    private PublisherDeal _deal = null;
    private SoftwareProduct _published = null;

    // The player gets a product (the setting --own), and a deal with the company that built most on such products: plain, free (it may use the product for free) or none.
    private void Publish(string[] own, string kind)
    {
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        HashSet<uint> before = new HashSet<uint>();
        foreach (SoftwareProduct p in player.Products) { before.Add(p.ID); }
        GiveToPlayer(own, "gave");
        _deal = null;
        _published = null;
        foreach (SoftwareProduct p in player.Products) { if (!before.Contains(p.ID)) { _published = p; } }
        Dictionary<Company, int> users = new Dictionary<Company, int>();
        Company most = null;
        foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
        {
            SimulatedCompany maker = p.DevCompany as SimulatedCompany;
            if (maker == null || maker.Bankrupt || maker.IsSubsidiary() || (now - p.Release).Year >= 5) { continue; }
            foreach (ValueTuple<SoftwareProduct, float> tool in p.GetTools())
            {
                if (tool.Item1.Type == null || tool.Item1.Type.Name != own[0]) { continue; }
                int n;
                users.TryGetValue(maker, out n);
                users[maker] = n + 1;
                if (most == null || n + 1 > users[most]) { most = maker; }
            }
        }
        if (most == null)
        {
            Debug.Log("RUNNER publish: nobody builds on " + own[0]);
            return;
        }
        Debug.Log("RUNNER publish " + kind + " product " + _published.ID + " by " + most.ID + " " + most.Name + ", which built " + users[most] + " products on such software");
        if (kind == "none") { return; }
        SHashSet<string> conditions = new SHashSet<string>();
        conditions.Add("Marketing");
        if (kind == "free") { conditions.Add("FreeUseForPublisher"); }
        _deal = new PublisherDeal(most, 0.2f, 0f, 0f, 0f, 0f, conditions);
        _deal.Affect(_published);
    }

    private void Published()
    {
        if (_published == null) { return; }
        double license = _published.LicenseSum;
        Debug.Log("RUNNER published licences " + N(license) + ", sales " + N(_published.Sum - license) + (_deal == null ? "" : ", royalty " + N(_deal.Royalty) + ", publisher got " + N(_deal.Cut) + ", conditions " + string.Join(" ", new List<string>(_deal.Deals).ToArray())));
    }

    // The offers of publishers, as the player sees them, for the type in --own and then for a game. publish:window:show waits at each step for a picture.
    private void DealWindow()
    {
        string[] job = _jobs[_next].Split('|');
        DesignDocumentWindow design = HUD.Instance.docWindow;
        PublisherDealWindow window = design.PubDealWindow;
        int step = _state;
        _wait = Time.realtimeSinceStartup + (job[5].EndsWith(":show") ? 12f : 1.5f);
        _state++;
        if (step == 33 || step == 37)
        {
            string name = step == 33 ? job[4].Split(':')[0] : "Game";
            SoftwareType type = GameSettings.Instance.simulation.SoftwareTypes[name];
            string kind = "";
            foreach (string c in type.Categories.Keys) { kind = c; break; }
            if (step == 37) { window.Window.Close(); }
            design.ShowWith(name, kind);
            design.PickPublishingDeal();
            return;
        }
        if (step == 34 && !window.Window.Shown) { Debug.Log("RUNNER deal window did not open"); }
        Offers(window, step == 34 ? "opened" : (step == 35 ? "marketing" : (step == 36 ? "marketing and free use" : "for a game")));
        if (step == 34) { Tick(window, "Marketing", true); }
        if (step == 35) { Tick(window, "FreeUseForPublisher", true); }
        if (step == 36)
        {
            Tick(window, "Marketing", false);
            Offers(window, "free use alone, before a frame");
            Tick(window, "Marketing", true);
        }
        if (step != 38) { return; }
        _next++;
        _state = 3;
    }

    private NewsLook _news = null;

    // See NewsLook. The match is saved afterwards.
    private void LookAtNews()
    {
        float wait = _news.Step();
        _wait = Time.realtimeSinceStartup + wait;
        if (wait > 0f) { return; }
        string name = _jobs[_next].Split('|')[3];
        SaveGameManager.Instance.SaveMyGame(name, null, false, true, null);
        Debug.Log("RUNNER saved " + name);
        _next++;
        _state = 3;
        _wait = Time.realtimeSinceStartup + 3f;
    }

    // Opens "Price for companies" for the product in --own the way a player does, and measures whether each text fits. price:show waits 40 seconds for a picture.
    private void PriceStep()
    {
        int step = _state;
        _state++;
        _wait = Time.realtimeSinceStartup + 2f;
        if (step == 40)
        {
            SoftwareProduct own = null;
            foreach (SoftwareProduct p in GameSettings.Instance.MyCompany.Products) { if (own == null || p.Release > own.Release) { own = p; } }
            HUD.Instance.GetProductWindow(null).ShowProductDetails(own);
            return;
        }
        if (step == 41)
        {
            ProductDetailWindow[] all = UnityEngine.Object.FindObjectsOfType<ProductDetailWindow>();
            for (int i = 0; i < all.Length; i++)
            {
                List<object> items = all[i].ActionCombo.Items;
                for (int j = 0; j < items.Count; j++)
                {
                    if (items[j].ToString() == "Price for companies") { ((GUICombobox.ComboAction)items[j]).DoAction(); break; }
                }
                all[i].Window.Close();
            }
            return;
        }
        GUIWindow[] windows = UnityEngine.Object.FindObjectsOfType<GUIWindow>();
        for (int i = 0; i < windows.Length; i++)
        {
            if (!windows[i].Shown || windows[i].NonLocTitle == null || !windows[i].NonLocTitle.StartsWith("Price for companies")) { continue; }
            UnityEngine.UI.Text[] texts = windows[i].GetComponentsInChildren<UnityEngine.UI.Text>();
            for (int j = 0; j < texts.Length; j++)
            {
                if (texts[j].text.Length < 10) { continue; }
                float room = texts[j].rectTransform.rect.height;
                Debug.Log("RUNNER price " + (texts[j].preferredHeight > room + 1f ? "TOO LONG" : "fits") + ", needs " + N(texts[j].preferredHeight) + " of " + N(room) + ": " + texts[j].text.Replace("\n", " // "));
            }
        }
        if (_jobs[_next].Split('|')[5].EndsWith(":show")) { _wait = Time.realtimeSinceStartup + 40f; }
        _next++;
        _state = 3;
    }

    private static void Tick(PublisherDealWindow window, string name, bool on)
    {
        Transform t = window.TogglePanel.Find(name);
        if (t != null) { t.GetComponent<UnityEngine.UI.Toggle>().isOn = on; }
    }

    private static void Offers(PublisherDealWindow window, string when)
    {
        string text = "RUNNER deals " + when + ", conditions";
        for (int i = 0; i < window.TogglePanel.childCount; i++)
        {
            UnityEngine.UI.Toggle t = window.TogglePanel.GetChild(i).GetComponent<UnityEngine.UI.Toggle>();
            if (t != null && t.gameObject.activeSelf) { text += " [" + (t.isOn ? "x " : "  ") + t.GetComponentInChildren<UnityEngine.UI.Text>(true).text + "]"; }
        }
        int hidden = 0;
        for (int i = 0; i < window.DealPanel.childCount; i++)
        {
            PublisherDealUI offer = window.DealPanel.GetChild(i).GetComponent<PublisherDealUI>();
            if (offer == null) { continue; }
            if (!offer.gameObject.activeSelf) { hidden++; continue; }
            text += "\n   " + offer.CompanyName.text + " " + offer.RoyaltyLabel.text + " | " + offer.InfoLabel.text.Replace("\n", " | ");
        }
        Debug.Log(text + "\n   hidden " + hidden);
    }

    // The player gets the biggest platform of an AI company. A player without products has no other income or cost under "Distribution",
    // so what the game books there is the commission, to compare with what the contracts mod counts.
    // Part: how much of the demand its servers can deliver.
    private void Takeover(int months, double part)
    {
        Company player = GameSettings.Instance.MyCompany;
        DistributionPlatform best = null;
        foreach (DistributionPlatform p in GameSettings.Instance.simulation.DistributionPlatforms)
        {
            if (p.Owner != null && !p.Owner.Player && p.Software != null && (best == null || p.MarketShare > best.MarketShare)) { best = p; }
        }
        Debug.Log("RUNNER takeover of " + best.Software.ID + " from " + best.Owner.ID + ", cut " + N(best.GetCut()));
        uint users = best.ActualUsers;
        best.Owner.Distribution = null;
        best.Owner = player;
        player.Distribution = best;
        best.SetAutoAcceptClients(true, false);
        double before = player.GetTotalCashflow("Distribution");
        TestServer host = new TestServer();
        host.ServerName = "Test servers";
        GameSettings.Instance.AddServer(host);
        ServerGroup servers = GameSettings.Instance.GetServerGroup(host.ServerName);
        best.ServerName = host.ServerName;
        const float plenty = 1e12f;
        float need = 0f;
        for (int i = 0; i < months; i++)
        {
            // Without servers and support the customers would leave
            best.ActualUsers = users;
            best.UserPenalty = 0u;
            float power = i == 0 ? plenty : (float)(need * part);
            host.Power = power;
            servers.PowerSum = power;
            Example.SkipDay(1);
            if (i == 0) { need = best.ActualItemSales * Utilities.BandwidthFactor(0.05f, SDateTime.Now()); }
            Debug.Log("RUNNER takeover month " + SDateTime.Now().ToString() + " users " + best.ActualUsers + ", power " + N(power) + ", left " + N(best.AvailableBandwidth) + ", wanted " + N(best.ActualItemSales) + ", delivered " + N(best.ItemSales) + ", booked " + N(player.GetTotalCashflow("Distribution") - before));
        }
        Play();
        // Not a real piece of furniture, so it cannot be saved
        best.ServerName = null;
        GameSettings.Instance.RemoveServer(host, true);
        Debug.Log("RUNNER takeover end, booked " + N(player.GetTotalCashflow("Distribution") - before));
    }

    private void StorePlay()
    {
        try
        {
        Company player = GameSettings.Instance.MyCompany;
        StoreButtons("after closing");
        DesignDocumentWindow after = HUD.Instance.docWindow;
        Debug.Log("RUNNER own store list is back in " + after.NeedsRect.parent.name + " at " + after.NeedsLabel.transform.GetSiblingIndex() + " and " + after.NeedsRect.GetSiblingIndex());
        Debug.Log("RUNNER own store type outside the window asks for " + GameSettings.Instance.simulation.DigitalDistSoft.GetNeeds((string)null).Length);
        _own.PromoteAction();
        GameSettings.ForcePause = false;
        DistributionPlatform store = player.Distribution;
        Debug.Log("RUNNER own store released " + (store != null) + (store == null ? "" : ", software " + store.Software.ID + ", tools " + store.Software.ToolCount + ", quality " + N(store.Software.RealQuality) + ", open " + store.Open));
        if (store != null)
        {
            store.Open = true;
            store.SetAutoAcceptClients(true, false);
            // As if it were known everywhere at once, so that there is something to pay
            store.ActualUsers = 50000000u;
        }
        double digital = 0.0;
        int days = int.Parse(_jobs[_next].Split('|')[1]);
        Play();
        List<float> booked;
        int counted = 0;
        if (player.Cashflow.TryGetValue("Distribution", out booked)) { for (int i = Math.Max(0, booked.Count - days); i < booked.Count; i++) { digital += booked[i]; counted++; } }
        Debug.Log("RUNNER own store users " + (store == null ? 0u : store.ActualUsers) + ", the game booked " + N(digital) + " in " + counted + " entries");
        _own = null;
        }
        catch (Exception e)
        {
            Problem("playing", e);
            Debug.Log("RUNNER failed: store");
            _jobs = new string[0];
        }
    }

    // Everything the player would click: design, development, beta. The team's work is filled in.
    private void Make(string[] want)
    {
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        SoftwareProduct model = null;
        foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
        {
            if (p.Type.Name == want[2] && !p.InHouse && !p.IsMock && (model == null || p.Release > model.Release)) { model = p; }
        }
        Dictionary<string, SoftwareProduct> parts = Parts(model, want[1] == "best");
        List<SoftwareProduct> tools = new List<SoftwareProduct>();
        // "make:best:2D Editor:rent": sold as a subscription, at the usual price for one
        bool rent = want.Length > 3 && want[3] == "rent";
        float price = rent ? (float)(GameSettings.Instance.simulation.GetIdealMarketPrice(model.Category, true) * model.PerceivedValue(now, true)) : model.Price;
        DesignDocument design = new DesignDocument("SC Own", model.Type, model.Category, parts, rent ? new List<SoftwareProduct>(model.GetOSs()).ToArray() : new SoftwareProduct[0], price, rent, (double[])model.Submarkets.Clone(), now, player, null, false, 0.0,
            model.Features, new Dictionary<string, TechLevel>(model.TechLevels), null, null, null, null, null, tools, false, 0u, null);
        // Without any design work the game does not go on to development
        design.LeadWork = new Dictionary<Employee, float>();
        for (int i = 0; i < design.Features.Length; i++) { design.Features[i].Progress = design.Features[i].DevTime; }
        design.LastProgress = 1f;
        player.AddWorkItem(design);
        HashSet<WorkItem> before = new HashSet<WorkItem>(player.WorkItems);
        SoftwareAlpha alpha = design.PromoteAction() as SoftwareAlpha;
        foreach (WorkItem w in player.WorkItems) { if (!before.Contains(w) && w is SoftwareAlpha) { alpha = (SoftwareAlpha)w; } }
        if (alpha == null) { Debug.Log("RUNNER failed: the design did not become a project"); }
        for (int i = 0; i < alpha.Features.Length; i++)
        {
            SoftwareWorkItem.FeatureProgress f = alpha.Features[i];
            f.Progress = f.CDevTime;
            f.ArtProgress = f.ADevTime;
            f.Qual = 0.8;
            f.Qual2 = 0.8;
        }
        if (rent) { Debug.Log("RUNNER own project rents " + alpha.SubscriptionBased + " at " + N(alpha.Price)); }
        Debug.Log("RUNNER own project quality before beta " + N(alpha.GetQuality()));
        alpha.PromoteAction();
        Debug.Log("RUNNER own project in beta: " + alpha.InBeta + ", number " + alpha.SWID);
        alpha.Bugs = 0f;
        _own = alpha;

        // The same computer, ordered from a subsidiary
        Debug.Log("RUNNER own project looks for a subsidiary");
        SimulatedCompany sub = null;
        foreach (Company c in GameSettings.Instance.simulation.GetAllCompanies())
        {
            SimulatedCompany s = c as SimulatedCompany;
            if (s != null && !s.IsSubsidiary() && s.Releases.Count == 0 && s.Money > 1000000.0) { sub = s; break; }
        }
        if (sub == null) { Debug.Log("RUNNER no company for the order"); return; }
        sub.MakeSubsidiary(player, now);
        _ordered = new SimulatedCompany.ProductPrototype("SC Ordered", model.Type, model.Category, new Dictionary<string, SoftwareProduct>(parts), new SoftwareProduct[0], 1.0, 1.0, 0.8, 0.8, model.Price, false,
            (double[])model.Submarkets.Clone(), sub, false, 0.5f, null, model.Features, new Dictionary<string, TechLevel>(model.TechLevels), 0.0, null, null);
        sub.ProjectQueue.Add(_ordered);
        Debug.Log("RUNNER ordered from " + sub.ID + ", owned by the player: " + sub.IsPlayerOwned(true) + ", quality " + N(_ordered.CodeQuality) + ", parts " + _ordered.Needs.Count);
    }

    private void MakeGroup(string[] want)
    {
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        HashSet<string> needed = new HashSet<string>();
        Dictionary<SimulatedCompany, int> busy = new Dictionary<SimulatedCompany, int>();
        List<SoftwareProduct> all = new List<SoftwareProduct>(GameSettings.Instance.simulation.GetAllProducts(false));
        foreach (SoftwareProduct p in all)
        {
            SimulatedCompany maker = p.DevCompany as SimulatedCompany;
            foreach (ValueTuple<SoftwareProduct, float> tool in p.GetTools())
            {
                if (Array.IndexOf(want, "computers") >= 0 && !p.Category.Hardware) { break; }
                needed.Add(tool.Item1.Type.Name);
                if (maker != null && !maker.IsSubsidiary() && !maker.Bankrupt && (now - p.Release).Year < 4) { busy[maker] = (busy.ContainsKey(maker) ? busy[maker] : 0) + 1; }
            }
        }
        // First the parts, so that the new subsidiaries do not bring their own
        foreach (string type in needed)
        {
            SoftwareProduct pick = null;
            foreach (SoftwareProduct p in all)
            {
                if (p.Type.Name != type || p.InHouse || p.IsMock || (now - p.Release).Year >= 2) { continue; }
                if (pick == null || (want[1] == "best" ? p.RealQuality > pick.RealQuality : p.RealQuality < pick.RealQuality)) { pick = p; }
            }
            if (pick == null) { continue; }
            pick.Trade(player, now);
            Debug.Log("RUNNER part " + type + " " + pick.ID + " quality " + N(pick.RealQuality) + " own");
        }
        for (int i = 0; i < int.Parse(want[2]); i++)
        {
            SimulatedCompany sub = null;
            foreach (KeyValuePair<SimulatedCompany, int> b in busy) { if (!b.Key.IsSubsidiary() && (sub == null || b.Value > busy[sub] || (b.Value == busy[sub] && b.Key.ID < sub.ID))) { sub = b.Key; } }
            if (sub == null) { break; }
            sub.MakeSubsidiary(player, now);
            sub.SetAutonomy(true, false);
            Debug.Log("RUNNER own company " + sub.ID + " owned " + sub.IsPlayerOwned(true) + " runs itself " + sub.Autonomous);
        }
    }

    // The same game or computer as the newest one on sale, with the worst parts of other companies, ordered from the first company of the group
    private void Order()
    {
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        SoftwareProduct model = null;
        foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
        {
            if (!p.InHouse && !p.IsMock && p.Type.Name == "Game" && (model == null || p.Release > model.Release)) { model = p; }
        }
        Dictionary<string, SoftwareProduct> parts = new Dictionary<string, SoftwareProduct>();
        foreach (string need in model.Type.GetNeeds(model.Features, model.Category.Name))
        {
            SoftwareProduct pick = null;
            foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
            {
                if (p.Type.Name != need || p.InHouse || p.IsMock || p.DevCompany == player || p.DevCompany.IsPlayerOwned(true) || (now - p.Release).Year >= 5) { continue; }
                if (pick == null || p.RealQuality < pick.RealQuality) { pick = p; }
            }
            if (pick != null) { parts[need] = pick; }
        }
        foreach (Company c in GameSettings.Instance.simulation.GetAllCompanies())
        {
            SimulatedCompany sub = c as SimulatedCompany;
            if (sub == null || !sub.IsPlayerOwned(true)) { continue; }
            _ordered = new SimulatedCompany.ProductPrototype("SC Ordered", model.Type, model.Category, new Dictionary<string, SoftwareProduct>(parts), new SoftwareProduct[0], 1.0, 1.0, 0.8, 0.8, model.Price, false,
                (double[])model.Submarkets.Clone(), sub, false, 0.5f, null, model.Features, new Dictionary<string, TechLevel>(model.TechLevels), 0.0, null, null);
            sub.ProjectQueue.Insert(0, _ordered);
            Debug.Log("RUNNER ordered from " + sub.ID + ", runs itself: " + sub.Autonomous);
            foreach (KeyValuePair<string, SoftwareProduct> need in parts) { Debug.Log("RUNNER ordered part " + need.Key + " " + need.Value.ID); }
            return;
        }
    }

    private void Prepare()
    {
        string[] job = _jobs[_next].Split('|');
        if (job.Length < 6 || job[5] == "")
        {
            Play();
            return;
        }
        GameSettings.Instance.DisableAllAchievements();
        if (job[5] == "move")
        {
            if (_moved) { Play(); }
            else { Move(int.Parse(job[1])); }
            return;
        }
        if (job[5].StartsWith("news"))
        {
            _news = new NewsLook(job[5].EndsWith(":show"));
            if (job[2] != "0")
            {
                GameSettings.Instance.simulation.Random = new System.Random(int.Parse(job[2]));
                UnityEngine.Random.InitState(int.Parse(job[2]));
            }
            if (job[4] != "") { GiveToPlayer(job[4].Split(':'), "gave"); }
            Example.SkipDay(int.Parse(job[1]));
            _state = 60;
            _wait = Time.realtimeSinceStartup + 2f;
            return;
        }
        if (job[5].StartsWith("court"))
        {
            Play();
            return;
        }
        if (job[5] == "broken")
        {
            ToggleLook.Broken(int.Parse(job[1]));
            _jobs[_next] = job[0] + "|0|0|" + job[3] + "||";
            Play();
            return;
        }
        if (job[5] == "toggle")
        {
            ToggleLook.Run(int.Parse(job[1]));
            _jobs[_next] = job[0] + "|0|0|" + job[3] + "||";
            Play();
            return;
        }
        if (job[5] == "look")
        {
            Look();
            Play();
            return;
        }
        if (job[5].StartsWith("auto:"))
        {
            AutoPrepare(job[5].Split(':'), job[4]);
            return;
        }
        if (job[5].StartsWith("publish:window"))
        {
            Example.SkipDay(1);
            _state = 33;
            _wait = Time.realtimeSinceStartup + 1f;
            return;
        }
        if (job[5].StartsWith("price"))
        {
            GiveToPlayer(job[4].Split(':'), "gave");
            // Two days, so the mod has seen the product
            Example.SkipDay(2);
            _state = 40;
            _wait = Time.realtimeSinceStartup + 1f;
            return;
        }
        if (job[5].StartsWith("design:"))
        {
            Example.SkipDay(1);
            _state = 50;
            _wait = Time.realtimeSinceStartup + 1f;
            return;
        }
        if (job[5].StartsWith("exclusive:"))
        {
            Exclusive(job[5].Split(':'), int.Parse(job[1]), int.Parse(job[2]));
            return;
        }
        if (job[5].StartsWith("publish"))
        {
            Publish(job[4].Split(':'), job[5].Split(':')[1]);
            Play();
            Published();
            return;
        }
        if (job[5].StartsWith("takeover"))
        {
            Takeover(int.Parse(job[1]), job[5].Contains(":") ? double.Parse(job[5].Split(':')[1], System.Globalization.CultureInfo.InvariantCulture) : 1.0);
            return;
        }
        if (job[5].StartsWith("store"))
        {
            if (job[4] != "") { GiveToPlayer(job[4].Split(':'), "gave"); }
            _state = 29;
            _wait = Time.realtimeSinceStartup + 2f;
            return;
        }
        if (job[5].StartsWith("subs:"))
        {
            MakeGroup(job[5].Split(':'));
            if (!job[5].EndsWith(":order"))
            {
                Play();
                return;
            }
            // The mod has to see the order in the queue first, as in a real game
            Order();
            _state = 6;
            _wait = Time.realtimeSinceStartup + 1f;
            return;
        }
        if (job[4] != "") { GiveToPlayer(job[4].Split(':'), "gave"); }
        Make(job[5].Split(':'));
        _state = 4;
        _wait = Time.realtimeSinceStartup + 1f;
    }

    // Saving pauses the game for a moment, so each of these steps gets its own frame
    private void SaveBeta()
    {
        Look();
        SaveGameManager.Instance.SaveMyGame(_jobs[_next].Split('|')[3] + "_B", null, false, true, null);
        _state = 5;
        _wait = Time.realtimeSinceStartup + 3f;
    }

    private void Release()
    {
        _own.PromoteAction();
        _ownID = _own.SWID.HasValue ? _own.SWID.Value : 0u;
        _product = GameSettings.Instance.simulation.GetProduct(_ownID, false, true, false);
        if (_product == null) { Debug.Log("RUNNER own product was not released"); }
        else
        {
            _product.PhysicalCopies = 200000u;
            // Somebody has to buy it
            if (_product.SubscriptionBased) { _product.PhysicalCopies = 20000000u; _product.Followers = 100000u; }
            Debug.Log("RUNNER own product " + _ownID + " released, quality " + N(_product.RealQuality));
        }
        _state = 6;
        _wait = Time.realtimeSinceStartup + 2f;
    }

    private double Lost(SoftwareProduct.LossType kind)
    {
        int i = (int)kind;
        return _product.LossBreakdown == null || _product.LossBreakdown.Length <= i ? 0.0 : _product.LossBreakdown[i];
    }

    // Month by month: what the game itself took for stores, against first payments for boxes and all payments online
    private void Rent()
    {
        double cut = 0.0;
        double made = 0.0;
        double tools = 0.0;
        for (int i = 0; i < 8; i++)
        {
            double users = _product.Userbase;
            uint boxed = _product.TotalPhysical;
            _product.SetAwareness(1f, false);
            Example.SkipDay(1);
            // For a subscription the game's list of online sales holds all new subscribers
            var fresh = _product.GetUnitSales(true);
            Debug.Log("RUNNER own rent " + (i + 1) + ": price " + N(_product.Price) + ", boxes " + (_product.TotalPhysical - boxed) + ", new subscribers " + (fresh.Count == 0 ? 0 : fresh[fresh.Count - 1]) + ", subscribers before " + users
                + ", income " + N(_product.Sum - made) + ", stores took " + N(Lost(SoftwareProduct.LossType.Distribution) - cut) + ", tools " + N(Lost(SoftwareProduct.LossType.Licenses) - tools));
            cut = Lost(SoftwareProduct.LossType.Distribution);
            made = _product.Sum;
            tools = Lost(SoftwareProduct.LossType.Licenses);
        }
    }

    // Opens the design window for a type, also as a subscription, and logs the table with costs: design:2D Editor
    private void DesignStep()
    {
        DesignDocumentWindow window = HUD.Instance.docWindow;
        string type = _jobs[_next].Split('|')[5].Split(':')[1];
        int step = _state;
        _state++;
        _wait = Time.realtimeSinceStartup + 2f;
        if (step == 50)
        {
            foreach (SoftwareCategory c in GameSettings.Instance.simulation.SoftwareTypes[type].Categories.Values)
            {
                if (!c.IsUnlocked(SDateTime.Now().Year)) { continue; }
                window.ShowWith(type, c.Name);
                break;
            }
            return;
        }
        VarValueSheet sheet = window.DescriptionSh;
        string[] names = sheet.VarText.text.Split('\n');
        string[] values = sheet.ValueText.text.Split('\n');
        for (int i = 0; i < names.Length; i++) { Debug.Log("RUNNER own design " + (step == 51 ? "sold" : "rented") + ": " + names[i].Trim() + " = " + (i < values.Length ? values[i].Trim() : "")); }
        for (int i = 0; i < sheet.ToolTips.Length; i++) { if (sheet.ToolTips[i] != null && sheet.ToolTips[i].StartsWith("*")) { Debug.Log("RUNNER own design tip " + sheet.ToolTips[i].Replace("\n", " // ")); } }
        if (_jobs[_next].Split('|')[5].EndsWith(":show")) { _wait = Time.realtimeSinceStartup + 6f; }
        if (step == 51) { window.SubscriptionToggle.isOn = true; window.SelectDefaultPrice(); return; }
        window.Window.Close();
        SaveGameManager.Instance.SaveMyGame(_jobs[_next].Split('|')[3], null, false, true, null);
        _next++;
        _state = 3;
    }

    // Books 1000 sales and shows what the player pays for the parts. The day before is the comparison.
    private void Bill()
    {
        Company player = GameSettings.Instance.MyCompany;
        double start = player.Money;
        Example.SkipDay(1);
        double usual = player.Money - start;
        double copies = Lost(SoftwareProduct.LossType.Copies);
        double licences = Lost(SoftwareProduct.LossType.Licenses);
        double income = 1000.0 * _product.Price;
        _product.AddLoss(100000f, SoftwareProduct.LossType.Copies, true, false);
        _product.AddToCashflow(0, 1000, 0, (float)income, 0f, SDateTime.Now());
        start = player.Money;
        Example.SkipDay(1);
        Debug.Log("RUNNER own bill for 1000 sold at " + N(_product.Price) + ": cash " + N(player.Money - start - usual) + ", usual day " + N(usual)
            + ", cost of copies " + N(Lost(SoftwareProduct.LossType.Copies) - copies - 100000.0) + ", licences " + N(Lost(SoftwareProduct.LossType.Licenses) - licences));
    }

    private void Follow()
    {
        if (GameSettings.ForcePause) { Debug.Log("RUNNER own project: the game was paused"); }
        GameSettings.ForcePause = false;
        if (_product != null && _product.SubscriptionBased) { Rent(); }
        else if (_product != null) { Bill(); }
        Play();
        if (_product != null) { Debug.Log("RUNNER own product sold " + _product.UnitSum + ", made " + N(_product.Sum)); }
        if (_ordered != null)
        {
            Debug.Log("RUNNER order started " + _ordered.DevStarted + ", quality " + N(_ordered.CodeQuality) + ", released " + (_ordered.Final == null ? "no" : _ordered.Final.ID + " quality " + N(_ordered.Final.RealQuality) + " sold " + _ordered.Final.UnitSum));
            foreach (KeyValuePair<string, SoftwareProduct> need in _ordered.Needs) { Debug.Log("RUNNER order part " + need.Key + " " + need.Value.ID); }
        }
        _own = null;
        _product = null;
        _ordered = null;
    }

    // Day by day, because a lawsuit stops the clock until somebody answers. button: 0 goes to court, 1 settles.
    private void WithCourt(int days, int button)
    {
        Company player = GameSettings.Instance.MyCompany;
        int cases = -1;
        for (int i = 0; i < days; i++)
        {
            Example.SkipDay(1);
            if (GameSettings.ForcePause)
            {
                DialogWindow[] open = UnityEngine.Object.FindObjectsOfType<DialogWindow>();
                if (open.Length == 0)
                {
                    Debug.Log("RUNNER court: paused without a window on " + SDateTime.Now().ToString());
                    return;
                }
                for (int j = 0; j < open.Length; j++)
                {
                    UnityEngine.UI.Button[] buttons = open[j].ButtonPanel.GetComponentsInChildren<UnityEngine.UI.Button>();
                    double before = player.Money;
                    Debug.Log("RUNNER court window " + SDateTime.Now().ToString() + ": " + open[j].DialogText.text.Replace("\n", " / ") + " [" + buttons.Length + " buttons]");
                    if (buttons.Length > 0) { buttons[Math.Min(button, buttons.Length - 1)].onClick.Invoke(); }
                    Debug.Log("RUNNER court pressed " + button + ", money " + N(player.Money - before) + ", still paused " + GameSettings.ForcePause);
                }
            }
            int now = 0;
            string text = "";
            foreach (WorkItem work in player.WorkItems)
            {
                LegalWork legal = work as LegalWork;
                if (legal == null) { continue; }
                now++;
                text += ", " + legal.GetSubjectName() + " for " + N(legal.Amount) + " by " + (legal.Plaintiff == null ? "nobody" : legal.Plaintiff.Name) + " until " + legal.Deadline.ToString();
            }
            if (now != cases) { Debug.Log("RUNNER court cases " + now + " on " + SDateTime.Now().ToString() + text + ", money " + N(player.Money) + ", reputation " + N(player.BusinessReputation)); }
            cases = now;
        }
    }

    private List<AutoDevWorkItem> _tasks = new List<AutoDevWorkItem>();
    private List<DesignDocument> _designs = new List<DesignDocument>();
    private int _step = 0;
    private int _frames = 0;
    private float _hold = 0f;
    private double _raw = 0.0;
    private bool _show = false;
    private float _until = 0f;

    private void AutoPrepare(string[] want, string own)
    {
        _tasks.Clear();
        _designs.Clear();
        _step = 0;
        _show = want.Length > 2 && want[2] == "show";
        if (own != "") { GiveToPlayer(own.Split(':'), "gave"); }
        Company player = GameSettings.Instance.MyCompany;
        SDateTime now = SDateTime.Now();
        SoftwareProduct model = null;
        foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
        {
            if (p.Type.Name == want[1] && !p.InHouse && !p.IsMock && p.DevCompany is SimulatedCompany && (model == null || p.Release > model.Release)) { model = p; }
        }
        model.Trade(player, now);
        Actor leader = GameSettings.Instance.sActorManager.Actors.Count == 0 ? null : GameSettings.Instance.sActorManager.Actors[0];
        if (leader != null) { leader.employee.SetSpecialization(Employee.EmployeeRole.Lead, "Automation", 3); }
        for (int i = 0; i < 3; i++)
        {
            AutoDevWorkItem task = new AutoDevWorkItem("Auto " + i, leader);
            task.AddPastRelease(model);
            foreach (string team in GameSettings.Instance.sActorManager.Teams.Keys) { task.DesignTeams.Add(team); }
            player.AddWorkItem(task);
            _tasks.Add(task);
        }
        Debug.Log("RUNNER auto model " + model.Name + ", leader " + (leader != null));
        _state = 20;
        _wait = Time.realtimeSinceStartup + 1f;
    }

    private static UnityEngine.UI.Button FindButton(string text)
    {
        UnityEngine.UI.Button[] all = UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>();
        for (int i = 0; i < all.Length; i++)
        {
            UnityEngine.UI.Text label = all[i].GetComponentInChildren<UnityEngine.UI.Text>();
            if (all[i].name == text || (label != null && label.text == text)) { return all[i]; }
        }
        return null;
    }

    private static GUIWindow FindWindow(string title)
    {
        GUIWindow[] all = UnityEngine.Object.FindObjectsOfType<GUIWindow>();
        for (int i = 0; i < all.Length; i++)
        {
            GUIWindow w = all[i];
            if (w != null && w.Shown && w.NonLocTitle == title) { return w; }
        }
        return null;
    }

    private void Click(string text)
    {
        UnityEngine.UI.Button b = FindButton(text);
        Debug.Log("RUNNER auto click " + text + ": " + (b != null));
        if (b != null) { b.onClick.Invoke(); }
    }

    private void Picture(string name)
    {
        if (!_show) { return; }
        // Time for whoever watches to take a picture: code mods cannot
        _hold = Time.realtimeSinceStartup + 6f;
        Debug.Log("RUNNER auto picture " + name);
    }

    private static string Lines(GUIWindow window)
    {
        string all = "";
        UnityEngine.UI.Text[] texts = window.GetComponentsInChildren<UnityEngine.UI.Text>();
        for (int i = 0; i < texts.Length; i++) { all += " / " + texts[i].text.Replace("\n", " "); }
        return all;
    }

    private static string Names(DesignDocument design)
    {
        string text = "";
        Company player = GameSettings.Instance.MyCompany;
        foreach (KeyValuePair<string, SoftwareProduct> n in design.Needs)
        {
            text += ", " + n.Key + "=" + n.Value.Name + " q" + N(n.Value.RealQuality) + (n.Value.DevCompany == player ? " own" : "")
                + (design.Tools.Contains(n.Value) ? "" : " NOT IN TOOLS");
        }
        // Taking another product may not leave the old licence behind
        int total = 0;
        foreach (SoftwareProduct l in player.GetLicenses()) { total += player.LicenseCount(l); }
        return text + ", all licences " + total + ", number " + (design.SWID.HasValue ? design.SWID.Value.ToString() : "none");
    }

    private static string Ports(AutoDevWorkItem task)
    {
        string text = ", items " + task.PortingItems.Count;
        foreach (SoftwarePort port in task.PortingItems) { foreach (SoftwarePort.PortProgress p in port.OSs) { text += ", " + port.Product.Name + " to " + p.Product.Name + (p.Product.DevCompany == GameSettings.Instance.MyCompany ? " own" : ""); } }
        return text;
    }

    private static string Systems(DesignDocument design, AutoDevWorkItem task)
    {
        string text = "";
        double work = 0.0;
        for (int i = 0; i < design.Features.Length; i++) { work += design.Features[i].DevTime; }
        if (design.OSs != null) { foreach (SoftwareProduct s in design.OSs) { text += ", " + s.Name + (s.DevCompany == GameSettings.Instance.MyCompany ? " own" : "") + " users " + s.Userbase; } }
        double months = 0.0;
        foreach (AutoDevWorkItem.AutoDevItem item in task.Items) { if (item.Document == design) { months = item.MonthsToSpend; } }
        return text + ", work " + N(work) + ", months " + N(months);
    }

    // One thing at a time, with a second between them, as if somebody clicked
    private void AutoStep()
    {
        // The first frames of a window take long, and the mod needs a few to add its button
        if (_frames++ < 20 || Time.realtimeSinceStartup < _hold) { return; }
        _frames = 0;
        _wait = Time.realtimeSinceStartup + 1.2f;
        int step = _step++;
        if (step < 9)
        {
            int i = step / 3;
            if (step % 3 == 0)
            {
                HUD.Instance.AutoDevWindow.Show(_tasks[i]);
                if (i == 0) { Picture("leader"); }
            }
            else if (step % 3 == 1)
            {
                AutoDevWindow d = HUD.Instance.AutoDevWindow;
                Debug.Log("RUNNER auto window shown " + d.Window.Shown + ", work " + (d.Work != null) + ", toggle " + (d.LicenseToggle != null && d.LicenseToggle.gameObject.activeInHierarchy));
                Click("SupplyChainLeader");
            }
            else
            {
                GUIWindow w = FindWindow("Software and prices");
                if (w == null) { Picture("missing"); Debug.Log("RUNNER auto NO window for the leader"); return; }
                GUICombobox[] boxes = w.GetComponentsInChildren<GUICombobox>();
                Debug.Log("RUNNER auto boxes " + boxes.Length + ", tools " + boxes[3].Items.Count + Lines(w));
                boxes[0].Selected = i + 1;
                // The other way around, so that parts and systems are seen to be separate choices
                boxes[1].Selected = 2 - i;
                boxes[2].Selected = i;
                boxes[3].Selected = i > 0 && boxes[3].Items.Count > 1 ? 1 : 0;
                Debug.Log("RUNNER auto set " + i + Lines(w));
                if (i == 1) { Picture("settings"); }
            }
        }
        else if (step == 9)
        {
            HUD.Instance.AutoDevWindow.Window.Close();
            Company player = GameSettings.Instance.MyCompany;
            for (int i = 0; i < _tasks.Count; i++)
            {
                List<SoftwareWorkItem> addons;
                DesignDocument design = _tasks[i].GenerateProduct(out addons) as DesignDocument;
                if (design == null) { Debug.Log("RUNNER auto " + i + " made nothing"); continue; }
                design.AutoDev = true;
                player.AddWorkItem(design);
                _tasks[i].Items.Add(new AutoDevWorkItem.AutoDevItem(design, addons, _tasks[i]));
                _designs.Add(design);
                Debug.Log("RUNNER auto " + i + " before" + Names(design));
                Debug.Log("RUNNER auto systems " + i + " before" + Systems(design, _tasks[i]));
            }
        }
        else if (step == 10)
        {
            for (int i = 0; i < _designs.Count; i++) { Debug.Log("RUNNER auto " + i + " after" + Names(_designs[i])); Debug.Log("RUNNER auto systems " + i + " after" + Systems(_designs[i], _tasks[i])); }
            int ours = 0;
            foreach (NotificationHeader h in NotificationManager.Instance.Headers)
            {
                foreach (UINotification n in h.Notifications) { if (n.Message != null && n.Message.Icon == "SupplyChain") { ours++; Debug.Log("RUNNER auto notification, own picture " + (n.Icon.sprite != null && n.Icon.sprite.texture.width == 64) + ": " + n.Label.text); } }
            }
            Debug.Log("RUNNER auto notifications " + ours);
            Picture("notification");
        }
        else if (step == 11)
        {
            for (int i = 0; i < _tasks.Count; i++) { _tasks[i].LastEffectiveness = 0.2f; }
            _raw = 0.0;
            _until = Time.realtimeSinceStartup + 5f;
            _state = 21;
            _wait = 0f;
        }
        else if (step == 12)
        {
            double before = GameSettings.Instance.MyCompany.Money;
            // First the one that may only use our systems: ports of the same product are not started twice
            for (int i = _tasks.Count - 1; i >= 0; i -= 2)
            {
                _tasks[i].Porting = true;
                Example.SkipDay(1);
                Debug.Log("RUNNER auto ports asked " + i + Ports(_tasks[i]));
            }
            Debug.Log("RUNNER auto month, money " + N(GameSettings.Instance.MyCompany.Money - before));
            HUD.Instance.AutoDevWindow.Show(_tasks[1]);
        }
        else if (step == 13) { Click("SupplyChainLeader"); }
        else if (step == 14)
        {
            GUIWindow w = FindWindow("Software and prices");
            for (int i = 0; i < _tasks.Count; i++)
            {
                Debug.Log("RUNNER auto ports " + i + Ports(_tasks[i]));
            }
            Debug.Log("RUNNER auto after a month" + (w == null ? " no window" : Lines(w)));
            Picture("paid");
        }
        else if (step == 15)
        {
            HUD.Instance.AutoDevWindow.Window.Close();
            foreach (KeyValuePair<string, RectTransform> p in HUD.Instance.BottomPanels)
            {
                foreach (GUIToolTipper t in p.Value.GetComponentsInChildren<GUIToolTipper>(true)) { if (t.ToolTipValue == "Supply chain" || t.TooltipDescription == "Supply chain") { t.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke(); } }
            }
        }
        else if (step < 19)
        {
            GUIWindow w = FindWindow("Supply chain");
            if (w == null) { Debug.Log("RUNNER failed: no Supply chain window"); return; }
            if (step > 16) { w.GetComponentInChildren<GUICombobox>().Selected = step - 16; }
            if (step == 16)
            {
                GUIListView[] lists = w.GetComponentsInChildren<GUIListView>();
                for (int i = 0; i < lists[0].Items.Count; i++)
                {
                    lists[0].Select(lists[0].Items[i], false);
                    if (lists[1].Items.Count > 2) { break; }
                }
                Debug.Log("RUNNER auto lists " + lists.Length + ", products " + lists[0].Items.Count + ", built on it " + lists[1].Items.Count);
                for (int i = 0; i < Math.Min(8, lists[1].Items.Count); i++) { Debug.Log("RUNNER auto row " + lists[1]["Product"].Label(lists[1].Items[i]) + ": " + lists[1]["Type"].Label(lists[1].Items[i])); }
            }
            Debug.Log("RUNNER auto view " + (step - 16) + ": " + Lines(w).Substring(0, Math.Min(900, Lines(w).Length)));
            Picture("view" + (step - 16));
        }
        else if (step == 19)
        {
            GUIWindow w = FindWindow("Supply chain");
            if (w != null) { w.Close(); }
            ProductWindow list = HUD.Instance.GetProductWindow(null);
            list.Show(false, "Products", false, false);
        }
        else if (step == 20)
        {
            ProductWindow list = HUD.Instance.GetProductWindow(null);
            GUIColumn column = list.ProductList["ProductLicence"];
            Dictionary<string, int> count = new Dictionary<string, int>();
            SoftwareProduct open = null;
            if (column != null)
            {
                foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(false))
                {
                    string label = column.Label(p).ToString();
                    int n;
                    count.TryGetValue(label, out n);
                    count[label] = n + 1;
                    if (label.StartsWith("Open") && (open == null || p.Release > open.Release)) { open = p; }
                }
            }
            string text = "";
            foreach (KeyValuePair<string, int> c in count) { text += ", " + c.Key + " " + c.Value; }
            Debug.Log("RUNNER auto licence column " + (column != null) + text);
            Picture("licence");
            if (open == null) { Debug.Log("RUNNER auto no open source product"); }
            else { list.ShowProductDetails(open); }
        }
        else if (step == 21)
        {
            HUD.Instance.GetProductWindow(null).Window.Close();
            ProductDetailWindow[] all = UnityEngine.Object.FindObjectsOfType<ProductDetailWindow>();
            for (int i = 0; i < all.Length; i++)
            {
                List<object> items = all[i].ActionCombo.Items;
                for (int j = 0; j < items.Count; j++)
                {
                    if (items[j].ToString() != "Support the volunteers") { continue; }
                    Debug.Log("RUNNER auto support is offered");
                    ((GUICombobox.ComboAction)items[j]).DoAction();
                    break;
                }
            }
        }
        else if (step == 22)
        {
            GUIWindow[] all = UnityEngine.Object.FindObjectsOfType<GUIWindow>();
            for (int i = 0; i < all.Length; i++)
            {
                GUIWindow w = all[i];
                if (w == null || !w.Shown || w.NonLocTitle == null || !w.NonLocTitle.StartsWith("Support ")) { continue; }
                w.GetComponentInChildren<GUICombobox>().Selected = 2;
                Debug.Log("RUNNER auto support" + Lines(w));
            }
            Picture("support");
        }
        else
        {
            Play();
        }
    }

    // The same leader works the same time on every task
    private void AutoWork()
    {
        GameSettings.ForcePause = false;
        GameSettings.GameSpeed = 1f;
        if (Time.realtimeSinceStartup < _until && _tasks[0].Leader != null)
        {
            // Not to the top, where every leader is as good
            // The same sums as DoWork, without needing the leader at a desk
            float gain = Utilities.PerDay(24f, Time.deltaTime, true);
            _raw += gain;
            for (int i = 0; i < _tasks.Count; i++)
            {
                _tasks[i].LastEffectiveness = Math.Min(3f, _tasks[i].LastEffectiveness + gain);
                _tasks[i].LastEffGainTime = SDateTime.Now();
            }
            return;
        }
        GameSettings.GameSpeed = 0f;
        for (int i = 0; i < _tasks.Count; i++) { Debug.Log("RUNNER auto " + i + " keeps up from 0.2 to " + N(_tasks[i].LastEffectiveness) + ", worked " + N(_raw) + ", loss " + N(_tasks[i].LastEffLoss)); }
        _state = 20;
        _wait = Time.realtimeSinceStartup + 1f;
    }

    private void Play()
    {
        string[] job = _jobs[_next].Split('|');
        int days = int.Parse(job[1]);
        int seed = int.Parse(job[2]);
        GameSettings.Instance.DisableAllAchievements();
        if (seed != 0)
        {
            GameSettings.Instance.simulation.Random = new System.Random(seed);
            UnityEngine.Random.InitState(seed);
        }
        if (job.Length > 4 && job[4] != "" && _own == null && !job[5].StartsWith("auto:")) { GiveToPlayer(job[4].Split(':'), "gave"); }
        ShowServers("before");
        float began = Time.realtimeSinceStartup;
        Debug.Log("RUNNER playing " + job[3] + " from " + SDateTime.Now().ToString() + " at " + began);
        string[] again = job.Length > 4 ? job[4].Split(':') : new string[0];
        int every = again.Length > 3 ? int.Parse(again[3]) : days;
        for (int left = days; left > 0; left -= every)
        {
            if (left < days) { GiveToPlayer(again, "later gave"); }
            if (job.Length > 5 && job[5].StartsWith("court")) { WithCourt(Math.Min(every, left), job[5] == "court:settle" ? 1 : 0); }
            else { Example.SkipDay(Math.Min(every, left)); }
        }
        Debug.Log("RUNNER played " + job[3] + " to " + SDateTime.Now().ToString() + " in " + (Time.realtimeSinceStartup - began) + " s");
        ShowServers("after");
        SaveGameManager.Instance.SaveMyGame(job[3], null, false, true, null);
        Debug.Log("RUNNER saved " + job[3]);
        _online = null;
        _next++;
        _state = 3;
        _wait = Time.realtimeSinceStartup + 3f;
    }
}

// Stands in for a server room in the takeover test
public class TestServer : IServerHost
{
    public string ServerName { get; set; }
    public float Power { get; set; }
    // Asked for since 2.0
    public float GetServerSecurity() { return 1f; }
    public int GetServerCount() { return 1; }
}
