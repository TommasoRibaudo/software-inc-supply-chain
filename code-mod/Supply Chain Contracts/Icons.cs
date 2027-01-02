using System;
using System.Collections.Generic;
using UnityEngine;

// The mod's own picture. It is drawn here, because the game offers no way to add one, and a picture of the game would mean two things.
public static class Icons
{
    // Notifications carry this name. The game does not know it and shows its own "Info", also when this mod is gone.
    public const string Name = "SupplyChain";

    private const int Size = 64;
    private static Sprite _chain;

    // Two links of a chain
    public static Sprite Chain
    {
        get
        {
            if (_chain != null) { return _chain; }
            Color[] pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    // Turned by 45 degrees, so u runs along the chain
                    double dx = x - (Size - 1) / 2.0;
                    double dy = y - (Size - 1) / 2.0;
                    double u = (dx + dy) * 0.70710678;
                    double v = (dy - dx) * 0.70710678;
                    double left = Ring(u + 12.0, v);
                    double right = Ring(u - 12.0, v);
                    // Each link goes over the other one once, with a gap next to it
                    if (v > 0.0) { left = Math.Min(left, Gap(u - 12.0, v)); }
                    else { right = Math.Min(right, Gap(u + 12.0, v)); }
                    pixels[y * Size + x] = new Color(1f, 1f, 1f, (float)Math.Max(left, right));
                }
            }
            Texture2D picture = new Texture2D(Size, Size, TextureFormat.ARGB32, false);
            picture.wrapMode = TextureWrapMode.Clamp;
            picture.SetPixels(pixels);
            picture.Apply();
            _chain = Sprite.Create(picture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f));
            return _chain;
        }
    }

    // Distance to the middle line of a long rounded link
    private static double Line(double u, double v)
    {
        double along = Math.Max(0.0, Math.Abs(u) - 7.0);
        return Math.Abs(Math.Sqrt(along * along + v * v) - 11.0);
    }

    private static double Ring(double u, double v) { return PartChoice.Clamp(3.5 - Line(u, v)); }
    private static double Gap(double u, double v) { return PartChoice.Clamp(Line(u, v) - 5.5); }

    // The game's own arrow next to a message. It opens the window at the product in the message.
    private static void AddArrow(UINotification n)
    {
        if (n.Collapsed || n.Goto == null || n.Goto.gameObject.activeSelf) { return; }
        n.Goto.gameObject.SetActive(true);
        n.Goto.onClick.RemoveAllListeners();
        string text = n.Message.Message;
        n.Goto.onClick.AddListener(delegate { UsedInWindow.Open(text); });
        n.Goto.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        if (ObjectDatabase.Instance != null) { n.Goto.image.sprite = ObjectDatabase.Instance.GetSprite(true, true, false, false); }
        // Room for the arrow, so the text may need another line
        n.Label.rectTransform.offsetMax = new Vector2(-34f, 0f);
        float width = NotificationManager.Instance.GetNotificationWidth() - n.Label.rectTransform.offsetMin.x - 34f;
        float high = n.Label.cachedTextGeneratorForLayout.GetPreferredHeight(text, n.Label.GetGenerationSettings(new Vector2(width, 0f))) / Options.UISize;
        n.Self.sizeDelta = new Vector2(n.GetWidth(), Mathf.Max(n.MinHeight, high + n.Margin * 2f));
        NotificationManager.Instance.UpdateY();
    }

    // The game looks up pictures by name and does not find ours, also after loading a save
    public static void Paint()
    {
        NotificationManager all = NotificationManager.Instance;
        if (all == null || all.Headers == null) { return; }
        for (int i = 0; i < all.Headers.Length; i++)
        {
            if (all.Headers[i] == null || all.Headers[i].Notifications == null) { continue; }
            List<UINotification> list = all.Headers[i].Notifications;
            for (int j = 0; j < list.Count; j++)
            {
                UINotification n = list[j];
                if (n == null || n.Message == null || n.Message.Icon != Name) { continue; }
                if (n.Icon != null && n.Icon.sprite != Chain) { n.Icon.sprite = Chain; }
                AddArrow(n);
            }
        }
    }
}
