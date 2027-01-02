using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// Test tool, only for the private copy of the game that bench.py uses. Never install it in the real game.
// Tests windows and buttons from inside the game, so nobody needs the screen, the mouse or the keyboard.
// bench.py writes the steps into the settings file, and reads the answers from the log: every line starts with BENCH.
// This mod should hardly ever change: each change needs a new Yes in the copy. New tests only need other steps.
// Steps, one after another with ;; between them:
//   load:NAME           loads a save and waits until the game runs
//   wait:SECONDS        real seconds
//   speed:0 to 3        0 is paused, like the game's own buttons
//   days:NUMBER         plays until so many game days have passed, at the speed set before
//   click:LABEL         presses the button with this text or tooltip, also without the mouse being there. click:LABEL~2 takes the second one
//   row:TEXT            selects the first line that has this text in a cell. row:2:TEXT looks in the second list only
//   pick:TEXT           chooses this line in the first dropdown on screen that has it, also in a product's Action list
//   texts:TITLE         writes down every text in the window with this title. Without a title: the messages and everything else on screen
//   tips:TITLE          writes down the texts that appear when the mouse is over a table of names and values or over a list's header
//   rows:TITLE          writes down every list in that window, with all cells
//   buttons:TITLE       writes down the buttons, and if they can be pressed
//   books               the company's money by month, in thousands
//   shot:NAME           a picture of the game, NAME.png in the folder of the copy
//   save:NAME           saves under this name
public class TestBench : ModBehaviour
{
    private string[] _steps = new string[0];
    private int _next = 0;
    private float _until = 0f;
    private bool _loading = false;
    private bool _hooked = false;
    private bool _ready = false;
    private float _day = -1f;
    private float _limit = 0f;
    private string _shot = null;

    public override void OnActivate()
    {
        _steps = LoadSetting("Steps", "").Split(new string[] { ";;" }, StringSplitOptions.RemoveEmptyEntries);
        _next = 0;
        _until = Time.realtimeSinceStartup + 3f;
        if (!_hooked)
        {
            _hooked = true;
            GameSettings.GameReady += OnGameReady;
        }
        Say("start, steps: " + _steps.Length);
    }

    public override void OnDeactivate()
    {
        if (_hooked)
        {
            GameSettings.GameReady -= OnGameReady;
        }
        _hooked = false;
        _steps = new string[0];
    }

    private void OnGameReady(object sender, EventArgs e)
    {
        _ready = true;
    }

    private static void Say(string text)
    {
        Debug.Log("BENCH " + text);
    }

    private void Update()
    {
        if ((_next >= _steps.Length && _shot == null) || Time.realtimeSinceStartup < _until) { return; }
        if (_shot != null)
        {
            // The game offers to send the picture as feedback. Nothing is sent.
            if (FeedbackWindow.Instance != null && FeedbackWindow.Instance.Window.Shown) { FeedbackWindow.Instance.Window.Close(); }
            Say("picture " + _shot);
            _shot = null;
            _until = Time.realtimeSinceStartup + 1.5f;
            if (_next >= _steps.Length) { End(); }
            return;
        }
        try { Step(_steps[_next].Trim()); }
        catch (Exception e)
        {
            Say("FAILED at " + _steps[_next] + ": " + e.ToString().Replace("\r", "").Replace("\n", " / "));
            End();
        }
    }

    private void End()
    {
        _steps = new string[0];
        Say("all done");
    }

    private void Done(float wait)
    {
        _next++;
        _limit = 0f;
        _until = Time.realtimeSinceStartup + wait;
        if (_next >= _steps.Length && _shot == null) { End(); }
    }

    private bool TooLong(float seconds)
    {
        if (_limit <= 0f) { _limit = Time.realtimeSinceStartup + seconds; }
        return Time.realtimeSinceStartup > _limit;
    }

    private static float Today()
    {
        SDateTime now = SDateTime.Now();
        return ((now.Year * 12) + now.Month) * GameSettings.DaysPerMonth + now.Day + (now.Hour * 60 + now.Minute) / 1440f;
    }

    private void Step(string step)
    {
        int colon = step.IndexOf(':');
        string what = colon < 0 ? step : step.Substring(0, colon);
        string with = colon < 0 ? "" : step.Substring(colon + 1);
        if (what == "load") { Load(with); return; }
        if (what == "wait")
        {
            Say(step);
            Done(float.Parse(with, CultureInfo.InvariantCulture));
            return;
        }
        if (what == "days")
        {
            if (_day < 0f) { _day = Today(); }
            if (Today() - _day < float.Parse(with, CultureInfo.InvariantCulture) && !TooLong(300f)) { return; }
            Say(step + ", now " + SDateTime.Now().ToString());
            _day = -1f;
            Done(0f);
            return;
        }
        Say(step);
        float pause = 0.5f;
        if (what == "speed") { GameSettings.GameSpeed = Speed(int.Parse(with)); }
        else if (what == "click") { Click(with); }
        else if (what == "row") { Row(with); }
        else if (what == "pick") { Pick(with); }
        else if (what == "tips") { Tips(with); }
        else if (what == "texts") { Texts(with); }
        else if (what == "rows") { Rows(with); }
        else if (what == "buttons") { Buttons(with); }
        else if (what == "books") { Books(); }
        else if (what == "shot")
        {
            // The game's own picture of everything on screen. bench.py gives the file its name.
            HUD.Instance.StartCoroutine(HUD.Instance.ReportScreen());
            _shot = with;
            pause = 2.5f;
        }
        else if (what == "save")
        {
            SaveGameManager.Instance.SaveMyGame(with, null, false, true, null);
            pause = 5f;
        }
        else { throw new Exception("unknown step"); }
        Done(pause);
    }

    private static float Speed(int button)
    {
        return button <= 0 ? 0f : (button == 1 ? 1f : (button == 2 ? 10f : 30f));
    }

    private void Load(string name)
    {
        // The menu sets this at the end of its own start-up. Loading before that fails.
        if (SaveGameManager.Instance == null)
        {
            _until = Time.realtimeSinceStartup + 1f;
            return;
        }
        if (!_loading)
        {
            SaveGame save = SaveGameManager.FindSave(name);
            if (save == null) { throw new Exception("no save with this name"); }
            _loading = true;
            _ready = false;
            Say("loading " + name);
            SaveGameManager.LoadGame(save, null, new SDateTime(), false, true, true, false);
            return;
        }
        if (TooLong(180f)) { throw new Exception("it does not finish loading"); }
        if (!_ready) { return; }
        _loading = false;
        Say("loaded, " + SDateTime.Now().ToString());
        Done(5f);
    }

    private static GUIWindow Window(string title)
    {
        GUIWindow found = null;
        foreach (GUIWindow w in UnityEngine.Object.FindObjectsOfType<GUIWindow>())
        {
            if (w.gameObject.activeInHierarchy && w.Shown && (w.NonLocTitle ?? "").StartsWith(title)) { found = w; }
        }
        if (found == null) { throw new Exception("no window called " + title); }
        return found;
    }

    private static T[] In<T>(string title) where T : Component
    {
        return title == "" ? UnityEngine.Object.FindObjectsOfType<T>() : Window(title).GetComponentsInChildren<T>();
    }

    private static string Label(Button button)
    {
        StringBuilder text = new StringBuilder();
        foreach (Text t in button.GetComponentsInChildren<Text>()) { text.Append(text.Length > 0 ? " " : "").Append(t.text); }
        return text.ToString().Trim();
    }

    private static string Tip(Button button)
    {
        GUIToolTipper tip = button.GetComponent<GUIToolTipper>();
        return tip == null || tip.ToolTipValue == null ? "" : (tip.Localize ? Localization.LocTry(tip.ToolTipValue) : tip.ToolTipValue);
    }

    // The exact label first, then one that starts with it
    private static void Click(string with)
    {
        int place = 1;
        int mark = with.LastIndexOf('~');
        if (mark > 0)
        {
            place = int.Parse(with.Substring(mark + 1));
            with = with.Substring(0, mark);
        }
        for (int round = 0; round < 2; round++)
        {
            int seen = 0;
            foreach (Button button in UnityEngine.Object.FindObjectsOfType<Button>())
            {
                if (!button.gameObject.activeInHierarchy) { continue; }
                string label = Label(button);
                string tip = Tip(button);
                bool fits = round == 0 ? label == with || tip == with : label.StartsWith(with) || tip.StartsWith(with);
                if (!fits || ++seen != place) { continue; }
                if (!button.interactable) { throw new Exception("this button cannot be pressed now"); }
                Say("pressed " + (label == "" ? tip : label));
                button.onClick.Invoke();
                return;
            }
        }
        throw new Exception("no such button");
    }

    private static List<GUIListView> Lists(string title)
    {
        List<GUIListView> lists = new List<GUIListView>();
        foreach (GUIListView list in In<GUIListView>(title)) { if (list.gameObject.activeInHierarchy) { lists.Add(list); } }
        // From the top of the screen down
        lists.Sort(delegate(GUIListView a, GUIListView b) { return b.transform.position.y.CompareTo(a.transform.position.y); });
        return lists;
    }

    private static string Cell(GUIColumn column, object item)
    {
        // Your releases also has hidden columns for add-ons and frameworks, which do not understand a product
        object value = column.Label == null || !column.gameObject.activeInHierarchy ? null : column.Label(item);
        return value == null ? "" : value.ToString();
    }

    private static void Row(string with)
    {
        int only = 0;
        int colon = with.IndexOf(':');
        if (colon > 0 && int.TryParse(with.Substring(0, colon), out only)) { with = with.Substring(colon + 1); }
        List<GUIListView> lists = Lists("");
        for (int i = 0; i < lists.Count; i++)
        {
            if (only > 0 && i != only - 1) { continue; }
            foreach (object item in lists[i].ActualItems)
            {
                foreach (GUIColumn column in lists[i].GUIColumns)
                {
                    if (!Cell(column, item).Contains(with)) { continue; }
                    lists[i].Select(item, true);
                    return;
                }
            }
        }
        throw new Exception("no line with this text");
    }

    private static string Flat(string text)
    {
        return text.Replace("\r", "").Replace("\n", " / ");
    }

    private static void Pick(string with)
    {
        for (int round = 0; round < 2; round++)
        {
            foreach (GUICombobox box in UnityEngine.Object.FindObjectsOfType<GUICombobox>())
            {
                if (!box.gameObject.activeInHierarchy || box.Items == null) { continue; }
                for (int i = 0; i < box.Items.Count; i++)
                {
                    string item = box.Items[i] == null ? "" : box.Items[i].ToString();
                    if (round == 0 ? item != with : !item.StartsWith(with)) { continue; }
                    Say("picked " + item);
                    box.Selected = i;
                    return;
                }
            }
        }
        throw new Exception("no dropdown with this text");
    }

    private static void Tips(string title)
    {
        foreach (VarValueSheet sheet in In<VarValueSheet>(title))
        {
            if (!sheet.gameObject.activeInHierarchy || sheet.ToolTips == null) { continue; }
            Say("  table, tips: " + sheet.ToolTips.Length);
            foreach (string tip in sheet.ToolTips) { Say("    " + (tip == null ? "-" : Flat(tip))); }
        }
        foreach (GUIColumn column in In<GUIColumn>(title))
        {
            if (!column.gameObject.activeInHierarchy || column.TipPanel == null || string.IsNullOrEmpty(column.TipPanel.TooltipDescription)) { continue; }
            Say("  header " + column.HeaderValue + ": " + Flat(column.TipPanel.TooltipDescription));
        }
    }

    private static void Texts(string title)
    {
        foreach (Text text in In<Text>(title))
        {
            if (text.gameObject.activeInHierarchy && text.text != null && text.text.Trim() != "") { Say("  text " + Flat(text.text)); }
        }
    }

    private static void Rows(string title)
    {
        List<GUIListView> lists = Lists(title);
        for (int i = 0; i < lists.Count; i++)
        {
            Say("  list " + (i + 1) + ", lines: " + lists[i].ActualItems.Count);
            List<object> chosen = new List<object>(lists[i].GetSelected<object>());
            foreach (object item in lists[i].ActualItems)
            {
                StringBuilder line = new StringBuilder();
                foreach (GUIColumn column in lists[i].GUIColumns) { line.Append(line.Length > 0 ? " | " : "").Append(Flat(Cell(column, item))); }
                Say((chosen.Contains(item) ? "  > " : "    ") + line);
            }
        }
    }

    private static void Buttons(string title)
    {
        foreach (Button button in In<Button>(title))
        {
            string label = Label(button);
            if (label == "") { label = Tip(button); }
            if (button.gameObject.activeInHierarchy && label != "") { Say("  button " + Flat(label) + (button.interactable ? "" : " (cannot be pressed)")); }
        }
    }

    private static void Books()
    {
        foreach (KeyValuePair<string, List<float>> kind in GameSettings.Instance.MyCompany.Cashflow)
        {
            StringBuilder line = new StringBuilder();
            bool any = false;
            foreach (float amount in kind.Value)
            {
                line.Append(' ').Append(Mathf.Round(amount / 1000f));
                any = any || amount != 0f;
            }
            if (any) { Say("  books " + kind.Key + ":" + line); }
        }
    }
}
