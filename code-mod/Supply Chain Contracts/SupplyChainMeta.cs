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
        label.text = "Companies build on each other's software, and whoever made the tool gets a share. With Hardware Expansion, computers are built from parts that companies sell. Make one yourself and computer makers will order it from you.\nOpen it in a game with the Supply chain button.";
        WindowManager.AddElementToElement(label.gameObject, parent.gameObject, new Rect(0f, 0f, 500f, 128f), new Rect(0f, 0f, 0f, 0f));
    }
}
