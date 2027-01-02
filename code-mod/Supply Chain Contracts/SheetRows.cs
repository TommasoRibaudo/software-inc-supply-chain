using System.Collections.Generic;
using UnityEngine;

// Adds rows to one of the game's own tables of names and values, such as the one in the design window.
// The game keeps the rows for itself but shows them, so they are read from the texts while the table is made tall enough for all of them.
public static class SheetRows
{
    // tips: shown when the mouse is over the row, without the game's translation. False when the table could not be read, and then nothing changes.
    public static bool Add(VarValueSheet sheet, string[] names, string[] values, string[] tips)
    {
        if (sheet == null || sheet.VarText == null || sheet.ValueText == null || sheet.Scroll == null) { return false; }
        RectTransform rect = sheet.rectTransform;
        Vector2 size = rect.sizeDelta;
        float place = sheet.Scroll.value;
        rect.sizeDelta = new Vector2(size.x, size.y + 4000f);
        sheet.UpdateText();
        string[] left = sheet.VarText.text.Replace("\r", "").Split('\n');
        string[] right = sheet.ValueText.text.Replace("\r", "").Split('\n');
        rect.sizeDelta = size;
        sheet.UpdateScroll();
        sheet.Scroll.value = place;

        List<string> allNames = new List<string>();
        List<string> allValues = new List<string>();
        for (int i = 0; i < left.Length; i++)
        {
            string value = i < right.Length ? right[i] : "";
            allNames.Add(left[i]);
            // A long row has its value one line lower. Blank lines at the very end are cut off.
            if (value == "" && i + 1 < right.Length && (i + 1 >= left.Length || left[i + 1] == "")) { value = right[++i]; }
            allValues.Add(value);
        }
        string[] old = sheet.ToolTips;
        if (old != null && old.Length != allNames.Count)
        {
            sheet.UpdateText();
            return false;
        }
        List<string> allTips = new List<string>();
        for (int i = 0; i < allNames.Count; i++) { allTips.Add(old == null ? null : old[i]); }
        for (int i = 0; i < names.Length; i++)
        {
            allNames.Add(names[i]);
            allValues.Add(values[i]);
            // The game takes a text with a star as it is
            allTips.Add("*" + tips[i]);
        }
        sheet.SetData(allNames.ToArray(), allValues.ToArray(), false);
        sheet.ToolTips = allTips.ToArray();
        return true;
    }
}
