using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PhoneArcadeSelectionUI : MonoBehaviour
{
    [SerializeField] Image taxiBackground;
    [SerializeField] RectTransform shopBackButton;
    [SerializeField] WavyTMPText shopTitle;
    static readonly Color Ink = new Color32(29, 32, 35, 255);
    static readonly Color Sky = new Color32(112, 194, 247, 255);
    RectTransform screen;

    void Awake()
    {
        screen = MountedPhoneUI.Frame(transform);
        screen.name = "Arcade Selection";
        StyleScreen(screen, "ARCADE", false);
        var selector = GetComponent<PhoneMinigameSelector>();
        int visible = 0;
        for (int i = 0; i < selector.minigames.Count; i++)
        {
            var entry = selector.minigames[i];
            if (!selector.IsPlayable(entry)) continue;

            bool flappy = entry.gameType == PhoneMinigameType.FlyFlappy;
            float top = .75f - visible * .35f;
            var row = MountedPhoneUI.Box(screen, entry.gameType.ToString(), .045f, top - .32f, .955f, top, Color.white);
            var face = row.GetComponent<Image>();
            MountedPhoneUI.ApplyFrame(face);
            face.raycastTarget = true;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            int index = i;
            button.onClick.AddListener(() => selector.OpenGameAt(index));

            var tile = MountedPhoneUI.Box(row, "Game icon", .075f, .21f, .35f, .79f,
                flappy ? Sky : MountedPhoneUI.Gold);
            MountedPhoneUI.ApplyFrame(tile.GetComponent<Image>());
            var icon = MountedPhoneUI.Box(tile, "Artwork", .13f, .13f, .87f, .87f, Color.white).GetComponent<Image>();
            var fly = flappy ? entry.flyFlappyManager.fly : null;
            var flyImage = fly != null ? fly.GetComponentInChildren<Image>(true) : null;
            icon.sprite = flappy ? (flyImage != null ? flyImage.sprite : null) : entry.whackAFlyManager.pipeSprite;
            if (icon.sprite == null) icon.sprite = GetComponentInParent<PhoneAppManager>().arcadeIcon;
            icon.preserveAspect = true;

            MountedPhoneUI.Label(row, flappy ? "FLY AWAY" : "WHACK-A-FLY",
                .38f, .48f, .92f, .85f, 2.1f).color = Ink;
            MountedPhoneUI.Label(row, flappy ? "Dodge swatters" : "Tap the flies",
                .38f, .18f, .92f, .46f, 1.45f).color = Ink;
            visible++;
        }
        if (visible == 0)
            MountedPhoneUI.Label(screen, "No games ready", .08f, .35f, .92f, .62f, 2f).color = Ink;
        screen.gameObject.SetActive(false);
    }

    internal void StyleScreen(RectTransform screen, string heading, bool returnToArcade)
    {
        screen.GetComponent<Image>().enabled = false;

        // Start in the authored panel coordinate system so the transparent sprite margins
        // and the Shop button line up with the mounted phone, then follow the picker.
        var source = taxiBackground.rectTransform;
        var background = MountedPhoneUI.Box(source.parent, "Screen 1", 0, 0, 1, 1, taxiBackground.color);
        background.anchorMin = background.anchorMax = new Vector2(.5f, .5f);
        background.pivot = source.pivot;
        background.sizeDelta = source.rect.size;
        background.position = source.position;
        background.localRotation = source.localRotation;
        background.localScale = source.localScale;
        background.GetComponent<Image>().sprite = taxiBackground.sprite;
        background.SetParent(screen, true);

        var back = Instantiate(shopBackButton, background, false).GetComponent<Button>();
        if (returnToArcade)
        {
            for (int i = 0; i < back.onClick.GetPersistentEventCount(); i++)
                if (back.onClick.GetPersistentMethodName(i) == nameof(PhoneAppManager.OpenHome))
                    back.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
            back.onClick.AddListener(PhoneAppManager.Instance.OpenGame);
        }
        var title = MountedPhoneUI.Box(screen, "Title plate", .24f, .80f, .95f, .96f, Ink);
        var label = MountedPhoneUI.Label(title, heading, .045f, .10f, .955f, .90f, returnToArcade ? 2.1f : 3.4f);
        label.color = Sky;
        var wave = label.gameObject.AddComponent<WavyTMPText>();
        wave.frequency = shopTitle.frequency;
        wave.horizontalSpacing = shopTitle.horizontalSpacing;
        wave.amplitude = shopTitle.amplitude * shopTitle.transform.TransformVector(Vector3.up).magnitude
            / label.transform.TransformVector(Vector3.up).magnitude;
    }

    public void Show()
    {
        screen.SetAsLastSibling();
        screen.gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (screen != null) screen.gameObject.SetActive(false);
    }
}
