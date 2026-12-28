using System;
using System.Collections.Generic;
using UnityEngine;

// The game marks software that does not fit the design with a sign, but its text names no technology.
// Here the sign says which one is missing or too old, and what happens when the software is chosen anyway.
public class WhyNot : ModBehaviour
{
    private Dictionary<GUIColumn, Func<object, object>> _changed = new Dictionary<GUIColumn, Func<object, object>>();
    private float _wait = 0f;

    public override void OnActivate()
    {
    }

    public override void OnDeactivate()
    {
        foreach (KeyValuePair<GUIColumn, Func<object, object>> old in _changed) { if (old.Key != null) { old.Key.Label = old.Value; } }
        _changed.Clear();
    }

    private void Update()
    {
        if (SupplyLedger.Instance == null || !SupplyLedger.Instance.Running || HUD.Instance == null) { return; }
        _wait -= Time.unscaledDeltaTime;
        if (_wait > 0f) { return; }
        _wait = 0.3f;
        // Tools, operating systems and what a product is moved to are all picked in this list
        ProductWindow picker = HUD.Instance.GetProductWindow("DesignDoc");
        if (picker == null || picker.ProductList == null) { return; }
        GUIColumn column = picker.ProductList["ProductSupport"];
        if (column == null || column.Label == null || _changed.ContainsKey(column)) { return; }
        Func<object, object> game = column.Label;
        _changed[column] = game;
        column.Label = delegate(object x) { return Explain(x as SoftwareProduct, game(x)); };
        column.UpdateElements();
    }

    // The game's label is text|icon|color
    private static object Explain(SoftwareProduct part, object label)
    {
        string text = label as string;
        if (part == null || text == null) { return label; }
        int bar = text.IndexOf('|');
        if (bar < 0) { return label; }
        string why = Reason(part);
        return why == "" ? label : why + text.Substring(bar);
    }

    public static string Reason(SoftwareProduct part)
    {
        Dictionary<string, TechLevel> design = ProductWindow.CurrentTechs;
        List<string> missing = new List<string>();
        List<string> old = new List<string>();
        List<string> off = new List<string>();
        List<string> back = new List<string>();
        // The same list is used to move a finished product to another system. Nothing in it can be switched off then.
        bool designing = HUD.Instance != null && HUD.Instance.docWindow != null && HUD.Instance.docWindow.Window.Shown;
        if (design != null)
        {
            // Without a list, all technologies of the design count. The years only matter for tools.
            bool tool = ProductWindow.TechSpecs != null;
            IEnumerable<string> needed = tool ? (IEnumerable<string>)ProductWindow.TechSpecs : design.Keys;
            foreach (string spec in needed)
            {
                string name = Localization.LocTry(spec);
                TechLevel has;
                if (!part.TechLevels.TryGetValue(spec, out has) || has == null)
                {
                    if (!missing.Contains(name)) { missing.Add(name); }
                    // A system only has to support some technologies
                    if (designing && (tool || MarketSimulation.Active.IsOSBacked(spec)) && !off.Contains(name)) { off.Add(name); }
                    continue;
                }
                TechLevel wanted;
                if (!tool || !design.TryGetValue(spec, out wanted) || wanted == null || has.Year >= wanted.Year) { continue; }
                string line = name + " from " + has.ActualYear + ", your design uses " + name + " from " + wanted.ActualYear;
                if (!old.Contains(line)) { old.Add(line); back.Add(name + " from " + has.ActualYear); }
            }
        }
        string text = "";
        if (missing.Count > 0)
        {
            text = part.Name + " has no " + Join(missing, " or ") + ". Your design needs " + (missing.Count == 1 ? "it" : "them") + ".";
            if (off.Count > 0) { text += "\nIf you choose it, " + Join(off, " and ") + (off.Count == 1 ? " is" : " are") + " switched off in your design."; }
        }
        if (old.Count > 0)
        {
            text += (text == "" ? "" : "\n") + part.Name + " is too old:";
            for (int i = 0; i < old.Count; i++) { text += "\n" + old[i]; }
            // The game waits until every tool for the technology is chosen, and then takes the oldest
            if (designing) { text += "\nIf you choose it, your design goes back to " + Join(back, " and ") + " once all tools for it are chosen."; }
        }
        if (text != "" && part.IsMock) { text += "\nIt is also still in development."; }
        // The game splits the label at this sign
        return text.Replace('|', '/');
    }

    private static string Join(List<string> names, string last)
    {
        string text = names[0];
        for (int i = 1; i < names.Count; i++) { text += (i == names.Count - 1 ? last : ", ") + names[i]; }
        return text;
    }
}
