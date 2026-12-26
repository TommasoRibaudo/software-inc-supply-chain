using UnityEngine;

public class SupplyChainMeta : ModMeta
{
    // Save data is stored under this name. Do not change it.
    public override string Name
    {
        get { return "Supply Chain Contracts"; }
    }

    public override void ConstructOptionsScreen(RectTransform parent, bool inGame)
    {
        UnityEngine.UI.Text label = WindowManager.SpawnLabel();
        label.text = "Shows which products are built on yours, and pays the makers of computer parts. Companies order your parts in batches: see Part orders in the same window.\nOpen it in a game with the Supply chain button.";
        WindowManager.AddElementToElement(label.gameObject, parent.gameObject, new Rect(0f, 0f, 500f, 128f), new Rect(0f, 0f, 0f, 0f));
    }
}
