using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class Ui
{
    const float CornerPixels = 60f;

    public static readonly Color Ink = Hex(0x16284A), Coral = Hex(0xFF5A47), CoralDark = Hex(0xC2352A), Sun = Hex(0xFFCB2E), SunDark = Hex(0xD99410),
        Teal = Hex(0x18B4D0), TealDark = Hex(0x0B7C96), Cream = Hex(0xFFF6E0), CreamDark = Hex(0xDDCDA6), Grey = Hex(0x8C9BB0), GreyDark = Hex(0x5D6B82),
        Green = Hex(0x4CD164), Jelly = Hex(0xB58CFF);

    public static readonly Vector2 TopLeft = new(0f, 1f), TopRight = new(1f, 1f), Top = new(0.5f, 1f), Middle = new(0.5f, 0.5f), BottomLeft = new(0f, 0f), BottomRight = new(1f, 0f);

    public readonly RectTransform Root;
    readonly Font display, body;
    readonly Sprite block, disc, bolt, arrow, logo, star;

    static Color Hex(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

    public static Color Fade(Color c, float alpha) => new(c.r, c.g, c.b, alpha);

    public Ui()
    {
        display = Resources.Load<Font>("Fonts/LuckiestGuy-Regular");
        body = Resources.Load<Font>("Fonts/Nunito-Bold");
        block = Load("block", 62f);
        disc = Load("disc");
        bolt = Load("bolt");
        arrow = Load("arrow");
        logo = Load("logo");
        star = Load("star");
        var go = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Root = (RectTransform)go.transform;
    }

    static Sprite Load(string name, float border = 0f)
    {
        var tex = Resources.Load<Texture2D>("UI/" + name);
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Middle, 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
    }

    public RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = new Vector2(at.x, -at.y);
        rect.sizeDelta = size;
        return rect;
    }

    public RectTransform Screen(string name)
    {
        var rect = Box(Root, name, Middle, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        return rect;
    }

    public Image Plastic(Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Color color, float radius)
    {
        var image = Box(parent, "Plastic", anchor, at, size).gameObject.AddComponent<Image>();
        image.sprite = radius > 0f ? block : null;
        image.type = radius > 0f ? Image.Type.Sliced : Image.Type.Simple;
        if (radius > 0f) image.pixelsPerUnitMultiplier = CornerPixels / radius;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public Image Gloss(Transform parent, Vector2 at, Vector2 size, float alpha = 0.45f) => Plastic(parent, TopLeft, at, size, Fade(Color.white, alpha), Mathf.Min(size.x, size.y) * 0.5f);

    public Image Disc(Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Color color) => Picture(parent, disc, anchor, at, size, color);

    public Image Logo(Transform parent, Vector2 at, float width) => Picture(parent, logo, TopLeft, at, new Vector2(width, width * logo.rect.height / logo.rect.width), Color.white);

    Image Picture(Transform parent, Sprite sprite, Vector2 anchor, Vector2 at, Vector2 size, Color color)
    {
        var image = Plastic(parent, anchor, at, size, color, 0f);
        image.sprite = sprite;
        return image;
    }

    public Image Cover(Transform parent, Color color)
    {
        var image = Plastic(parent, Middle, Vector2.zero, new Vector2(6000f, 6000f), color, 0f);
        image.raycastTarget = true;
        return image;
    }

    public RectTransform Panel(Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Color face, Color side)
    {
        var root = Box(parent, "Panel", anchor, at, size);
        Plastic(root, TopLeft, new Vector2(-8f, -8f), size + new Vector2(16f, 32f), Ink, 56f);
        Plastic(root, TopLeft, new Vector2(0f, 14f), size, side, 48f);
        Plastic(root, TopLeft, Vector2.zero, size, face, 48f).raycastTarget = true;
        Gloss(root, new Vector2(40f, 14f), new Vector2(size.x - 80f, 14f));
        return root;
    }

    public Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 at, Vector2 box, Color color, bool title = true, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var label = Box(parent, "Label", anchor, at, box).gameObject.AddComponent<Text>();
        label.text = L.T(text);
        label.font = title ? display : body;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        return label;
    }

    public Text Outlined(Transform parent, string text, int size, Vector2 anchor, Vector2 at, Color color, bool title = true)
    {
        var label = Label(parent, text, size, anchor, at, new Vector2(900f, size * 1.4f), color, title);
        var outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = Ink;
        outline.effectDistance = Vector2.one * Mathf.Max(2f, size * 0.05f);
        outline.useGraphicAlpha = true;
        var shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectColor = Ink;
        shadow.effectDistance = new Vector2(0f, -size * 0.09f);
        return label;
    }

    public PushButton Button(Transform parent, string text, Vector2 at, Color face, Color side, UnityAction action, float width = 420f, float height = 112f, int size = 48)
    {
        var button = Tile(parent, text, at, new Vector2(width, height), face, side, action);
        button.label = Label(button.Cap, text, size, TopLeft, new Vector2(12f, height * 0.1f), button.Cap.sizeDelta - new Vector2(24f, 0f), Color.white);
        Fit(button.label, size);
        return button;
    }

    /// A button with nothing on it yet: whatever goes on the cap moves with it.
    public PushButton Tile(Transform parent, string name, Vector2 at, Vector2 size, Color face, Color side, UnityAction action)
    {
        var root = Box(parent, name, TopLeft, at, size);
        float round = Mathf.Min(40f, size.y * 0.36f);
        var socket = Plastic(root, TopLeft, new Vector2(0f, 12f), size - new Vector2(0f, 12f), Ink, round);
        socket.raycastTarget = true;
        Plastic(root, TopLeft, new Vector2(6f, 16f), size - new Vector2(12f, 24f), side, round - 4f);
        var cap = Box(root, "Cap", TopLeft, new Vector2(6f, 4f), size - new Vector2(12f, 26f));
        Plastic(cap, TopLeft, Vector2.zero, cap.sizeDelta, face, round - 4f).raycastTarget = true;
        Gloss(cap, new Vector2(24f, 7f), new Vector2(size.x - 60f, Mathf.Min(12f, size.y * 0.09f)), face == Cream ? 0.8f : 0.4f);
        var button = root.gameObject.AddComponent<PushButton>();
        button.Set(cap, socket);
        button.onClick.AddListener(Sfx.Click);
        if (action != null) button.onClick.AddListener(action);
        return button;
    }

    public static void Fit(Text label, int size)
    {
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 14;
        label.resizeTextMaxSize = size;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
    }

    /// Several lines inside a box.
    public Text Words(Transform parent, string text, int size, Vector2 at, Vector2 box, Color color, TextAnchor align = TextAnchor.UpperLeft, bool title = false)
    {
        var label = Label(parent, text, size, TopLeft, at, box, color, title, align);
        Fit(label, size);
        return label;
    }

    public Image Icon(Transform parent, string name, Vector2 anchor, Vector2 at, float size, bool dark = false)
    {
        var image = Picture(parent, Resources.Load<Sprite>("Icons/" + name), anchor, at, Vector2.one * size, dark ? Fade(Ink, 0.55f) : Color.white);
        image.preserveAspect = true;
        return image;
    }

    public void Stars(Transform parent, Vector2 anchor, Vector2 at, int lit, float size, int of = 3)
    {
        for (int i = 0; i < of; i++) Picture(parent, star, anchor, at + Vector2.right * ((anchor.x == 0.5f ? i - (of - 1) * 0.5f : i) * size * 1.05f), Vector2.one * size, i < lit ? Sun : Fade(Ink, 0.22f));
    }

    public Image Star(Transform parent, Vector2 at, float size) => Picture(parent, star, Top, at, Vector2.one * size, Sun);

    public Drum[] Counter(Transform parent, Vector2 at, int digits)
    {
        var drums = new Drum[digits];
        for (int i = 0; i < digits; i++)
        {
            var root = Box(parent, "Digit", TopLeft, at + Vector2.right * (80f * i), new Vector2(72f, 104f));
            Plastic(root, TopLeft, Vector2.zero, root.sizeDelta, Cream, 10f);
            var window = Box(root, "Window", TopLeft, Vector2.zero, root.sizeDelta);
            window.gameObject.AddComponent<RectMask2D>();
            drums[i] = root.gameObject.AddComponent<Drum>();
            drums[i].now = Label(window, "0", 78, TopLeft, Vector2.zero, root.sizeDelta, Ink);
            drums[i].old = Label(window, "", 78, TopLeft, Vector2.zero, root.sizeDelta, Ink);
            Plastic(root, TopLeft, Vector2.zero, new Vector2(72f, 26f), Fade(CreamDark, 0.6f), 10f);
            Plastic(root, TopLeft, new Vector2(0f, 78f), new Vector2(72f, 26f), Fade(CreamDark, 0.6f), 10f);
        }
        return drums;
    }

    public BatteryIcon Battery(Transform parent, Vector2 at)
    {
        var root = Box(parent, "Battery", BottomLeft, new Vector2(at.x, -at.y), new Vector2(76f, 132f));
        Plastic(root, TopLeft, new Vector2(24f, 0f), new Vector2(28f, 24f), Grey, 6f);
        Plastic(root, TopLeft, new Vector2(0f, 12f), new Vector2(76f, 120f), Ink, 18f);
        Plastic(root, TopLeft, new Vector2(7f, 19f), new Vector2(62f, 106f), GreyDark, 12f);
        var icon = root.gameObject.AddComponent<BatteryIcon>();
        icon.charge = Plastic(root, TopLeft, new Vector2(7f, 19f), new Vector2(62f, 106f), Green, 12f).gameObject;
        Picture(icon.charge.transform, bolt, TopLeft, new Vector2(17f, 28f), new Vector2(34f, 50f), Color.white);
        Gloss(root, new Vector2(14f, 26f), new Vector2(11f, 90f), 0.4f);
        return icon;
    }

    public ComboBulb Bulb(Transform parent, Vector2 at, int multiplier)
    {
        var root = Box(parent, "Bulb", TopLeft, at, new Vector2(84f, 84f));
        Disc(root, TopLeft, Vector2.zero, root.sizeDelta, Ink);
        var glass = Disc(root, TopLeft, new Vector2(8f, 8f), new Vector2(68f, 68f), TealDark);
        Disc(root, TopLeft, new Vector2(18f, 13f), new Vector2(34f, 20f), Fade(Color.white, 0.35f));
        var bulb = root.gameObject.AddComponent<ComboBulb>();
        bulb.glass = glass;
        bulb.label = Label(root, "x" + multiplier, 34, TopLeft, new Vector2(0f, 4f), root.sizeDelta, Grey);
        return bulb;
    }

    public LetterWheel Wheel(Transform parent, Vector2 at)
    {
        var root = Box(parent, "Letter", TopLeft, at, new Vector2(130f, 210f));
        var frame = Plastic(root, TopLeft, new Vector2(0f, 34f), new Vector2(130f, 142f), Ink, 24f);
        Plastic(root, TopLeft, new Vector2(9f, 43f), new Vector2(112f, 124f), Cream, 16f);
        Plastic(root, TopLeft, new Vector2(9f, 43f), new Vector2(112f, 24f), Fade(CreamDark, 0.6f), 12f);
        var wheel = root.gameObject.AddComponent<LetterWheel>();
        wheel.frame = frame;
        wheel.label = Label(root, "A", 100, TopLeft, new Vector2(0f, 40f), new Vector2(130f, 142f), Coral);
        foreach (int step in new[] { -1, 1 })
        {
            var hit = Plastic(root, TopLeft, new Vector2(0f, step < 0 ? -20f : 178f), new Vector2(130f, 54f), Color.clear, 0f);
            hit.raycastTarget = true;
            var tip = Picture(hit.transform, arrow, Middle, Vector2.zero, new Vector2(50f, 24f), SunDark);
            if (step > 0) tip.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            var button = hit.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => wheel.Turn(step));
        }
        return wheel;
    }

    public Dial Dial(Transform parent)
    {
        var root = Box(parent, "Clock", Top, new Vector2(0f, 12f), new Vector2(224f, 224f));
        Disc(root, TopLeft, Vector2.zero, root.sizeDelta, Ink);
        Disc(root, TopLeft, new Vector2(10f, 12f), new Vector2(204f, 204f), SunDark);
        Disc(root, TopLeft, new Vector2(10f, 8f), new Vector2(204f, 200f), Sun);
        Disc(root, TopLeft, new Vector2(28f, 24f), new Vector2(168f, 168f), CreamDark);
        var dial = root.gameObject.AddComponent<Dial>();
        dial.pie = Disc(root, TopLeft, new Vector2(28f, 24f), new Vector2(168f, 168f), Coral);
        dial.pie.type = Image.Type.Filled;
        dial.pie.fillMethod = Image.FillMethod.Radial360;
        dial.pie.fillOrigin = (int)Image.Origin360.Top;
        dial.pie.fillClockwise = false;
        Disc(root, TopLeft, new Vector2(46f, 42f), new Vector2(132f, 132f), Cream);
        dial.label = Label(root, "", 78, TopLeft, new Vector2(46f, 48f), new Vector2(132f, 132f), Ink);
        return dial;
    }
}
