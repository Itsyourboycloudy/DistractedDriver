using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;

internal static class MountedPhoneUI
{
    internal static readonly Color Ink = new Color32(20,26,40,255);
    internal static readonly Color Card = new Color32(42,52,72,255);
    internal static readonly Color Gold = new Color32(255,208,88,255);

    internal static TMP_FontAsset Font(Transform host)
    {
        var phone = host.GetComponentInParent<PhoneAppManager>(true);
        return phone != null && phone.pixelFont != null ? phone.pixelFont : TMP_Settings.defaultFontAsset;
    }

    internal static void ApplyFrame(Image image)
    {
        var phone = image.GetComponentInParent<PhoneAppManager>(true);
        if (phone != null && phone.buttonFrame != null)
            image.sprite = phone.buttonFrame;
    }

    internal static RectTransform Frame(Transform host)
    {
        var rect = Box(host,"Phone display",0,0,1,1,Ink);
        Fit(rect);
        return rect;
    }

    internal static void Fit(RectTransform rect)
    {
        var manager = PhoneAppManager.Instance ?? Object.FindFirstObjectByType<PhoneAppManager>(FindObjectsInactive.Include);
        var home = manager.homePanel.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
        rect.sizeDelta = new Vector2(18,28);
        rect.position = home.position;
        rect.rotation = home.rotation * Quaternion.Euler(0,180,0);
        rect.localScale = Vector3.one;
        float width = rect.TransformVector(Vector3.right).magnitude;
        float height = rect.TransformVector(Vector3.up).magnitude;
        rect.localScale = new Vector3(home.TransformVector(Vector3.right).magnitude / width,
            home.TransformVector(Vector3.up).magnitude / height,1);
    }

    internal static RectTransform Box(Transform parent,string name,float x,float y,float r,float t,Color color)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Image));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent,false);
        rect.anchorMin = new Vector2(x,y);
        rect.anchorMax = new Vector2(r,t);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    internal static TMP_Text Label(Transform parent,string value,float x,float y,float r,float t,float size)
    {
        var rect = Box(parent,value,x,y,r,t,Color.clear);
        var label = new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));
        label.layer = parent.gameObject.layer;
        var child = (RectTransform)label.transform;
        child.SetParent(rect,false);
        child.anchorMin = Vector2.zero;
        child.anchorMax = Vector2.one;
        child.offsetMin = child.offsetMax = Vector2.zero;
        var text = label.GetComponent<TMP_Text>();
        text.font = Font(parent);
        text.text = value;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = text.fontSizeMax = size;
        text.fontSizeMin = size * .78f;
        text.enableAutoSizing = true;
        text.color = Color.white;
        text.margin = Vector4.zero;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    internal static Button Action(Transform parent,string title,float x,float y,float r,float t,UnityAction action, Sprite icon = null)
    {
        var rect = Box(parent,title,x,y,r,t,Gold);
        var image = rect.GetComponent<Image>();
        ApplyFrame(image);
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        if (icon != null)
        {
            var art = Box(rect,"App icon",.08f,.16f,.31f,.84f,Color.white).GetComponent<Image>();
            art.sprite = icon;
            art.preserveAspect = true;
        }
        Label(rect,title,icon != null ? .30f : .06f,.08f,.94f,.92f,2f).color = Ink;
        return button;
    }

    internal static void HideChildren(Transform panel)
    {
        foreach (Transform child in panel)
        {
            if (!child.TryGetComponent<CanvasGroup>(out var group))
                group = child.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = group.interactable = false;
        }
    }

    internal static void LayoutApps(PhoneAppManager manager)
    {
        var home = manager.homePanel.GetComponent<PhoneHomeUI>();
        HideChildren(manager.homePanel.transform);
        var screen = Frame(manager.homePanel.transform);
        if (manager.wallpaper != null)
        {
            var paper = new GameObject("Original wallpaper", typeof(RectTransform), typeof(RawImage));
            paper.layer = screen.gameObject.layer;
            var rect = (RectTransform)paper.transform;
            rect.SetParent(screen, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = paper.GetComponent<RawImage>();
            image.texture = manager.wallpaper;
            // The opaque phone illustration occupies 130 by 188 pixels of the 200-square source.
            image.uvRect = new Rect(.175f, .02f, .65f, .94f);
            image.raycastTarget = false;
        }
        Box(screen,"Status background",.06f,.64f,.94f,.97f,Ink);
        Label(screen,"DISPATCH",.06f,.84f,.94f,.98f,2.6f);
        var notice = Label(screen,home.taxiNotificationText.text,.07f,.65f,.93f,.83f,1.65f);
        home.taxiNotificationText = notice;
        Action(screen,"Taxi",.08f,.45f,.92f,.60f,manager.OpenUber,manager.taxiIcon);
        Action(screen,"Arcade",.08f,.26f,.92f,.41f,manager.OpenGame,manager.arcadeIcon);
        Action(screen,"Shop",.08f,.07f,.92f,.22f,manager.OpenShop,manager.shopIcon);

        var offers = manager.uberPanel.GetComponentInChildren<TaxiAppOffersUI>(true);
        if (offers == null) offers = Object.FindFirstObjectByType<TaxiAppOffersUI>(FindObjectsInactive.Include);
        if (offers == null || offers.slots.Length == 0) return;
        HideChildren(manager.uberPanel.transform);
        screen = Frame(manager.uberPanel.transform);
        Label(screen,"Ride requests",.06f,.89f,.94f,.99f,2.1f);
        float step = .74f / offers.slots.Length;
        for (int i=0;i<offers.slots.Length;i++)
        {
            var slot = offers.slots[i];
            if (slot == null) continue;
            float top = .87f - i * step;
            var row = Box(screen,"Offer",.035f,top-step+.015f,.965f,top,Card);
            slot.titleText = Label(row,slot.titleText.text,.23f,.33f,.97f,.97f,1.65f);
            var portrait = Box(row,"Passenger",.02f,.35f,.21f,.92f,Color.white).GetComponent<Image>();
            portrait.sprite = slot.portraitImage.sprite;
            portrait.preserveAspect = true;
            slot.portraitImage = portrait;
            for(int j=0;j<slot.starImages.Length;j++)
            {
                float left=.035f+j*.082f;
                var star=Box(row,"Rating",left,.075f,left+.078f,.28f,Color.white).GetComponent<Image>();
                star.sprite=slot.starImages[j].sprite;
                star.preserveAspect=true;
                slot.starImages[j]=star;
            }
            slot.acceptButton = Action(row,"Accept",.48f,.04f,.97f,.32f,()=>{});
        }
        Action(screen,"Back",.08f,.025f,.92f,.115f,manager.OpenHome);
        offers.Refresh();
    }
}

