// What businesses spend, as a row in the design window's own table, for software that they sign contracts for.
public class DesignMarket
{
    // The game makes a new list of tips each time it fills the table, so this tells whether it did
    private string[] _tips = null;

    public void Show(DesignDocumentWindow window, SoftwareCategory category)
    {
        VarValueSheet sheet = window.DescriptionSh;
        if (sheet == null || sheet.ToolTips == null || sheet.ToolTips == _tips) { return; }
        _tips = sheet.ToolTips;
        if (category == null || window.IsDistribution() || window.Subsidiairy != null || (window.HouseToggle != null && window.HouseToggle.isOn)) { return; }
        double yearly = SupplyLedger.Instance.Businesses.Spending(category);
        if (yearly > 0.0 && SheetRows.Add(sheet, new string[] { "Businesses spend" }, new string[] { BusinessCustomers.Money(yearly) + " a year" },
            new string[] { "What all businesses together spend on this kind of software" })) { _tips = sheet.ToolTips; }
    }
}
