using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WhackAFlyGame : MonoBehaviour
{
    [System.Serializable]
    public class Hole
    {
        public Image pipeImage;
        public Image flyImage;
        public Button hitButton;
        [System.NonSerialized] public float age;
        [System.NonSerialized] public bool up;
    }
    [Header("Art - replace Pipe Sprite with your finished pipe")]
    public Sprite pipeSprite, flySprite, hitSprite;
    public Hole[] holes;
    public GameObject board, mainMenuPanel, gameOverPanel;
    public TMP_Text scoreText, resultText;
    public AudioSource scoreSource, hitSource;
    public float roundSeconds = 45f;
    public int startingLives = 3;
    public bool IsPlaying { get; private set; }
    public int Score { get; private set; }
    public int Lives { get; private set; }
    float remaining, nextSpawn;
    public void NextGame() { PhoneAppManager.Instance?.minigameSelector?.NextGame(); }

    void Awake()
    {
        MountedPhoneUI.HideChildren(transform);
        var screen = MountedPhoneUI.Frame(transform);
        GetComponentInParent<PhoneArcadeSelectionUI>().StyleScreen(screen, "WHACK-A-FLY", true);
        mainMenuPanel = MountedPhoneUI.Box(screen,"Menu",.035f,.035f,.965f,.78f,Color.clear).gameObject;
        var hero = MountedPhoneUI.Box(mainMenuPanel.transform,"Fly",.26f,.52f,.74f,.92f,Color.white).GetComponent<Image>();
        hero.sprite = flySprite;
        hero.preserveAspect = true;
        MountedPhoneUI.Label(mainMenuPanel.transform,"Tap a fly before it escapes!",.08f,.30f,.92f,.52f,1.85f).color = MountedPhoneUI.Ink;
        MountedPhoneUI.Action(mainMenuPanel.transform,"Play",.16f,.045f,.84f,.26f,BeginRun);

        board = MountedPhoneUI.Box(screen,"Board",.025f,.03f,.975f,.78f,Color.clear).gameObject;
        var scoreboard = MountedPhoneUI.Box(board.transform,"Scoreboard",.035f,.76f,.965f,.98f,MountedPhoneUI.Ink);
        scoreText = MountedPhoneUI.Label(scoreboard,"Score",.04f,.04f,.96f,.96f,1.8f);
        holes = new Hole[6];
        for (int i=0;i<holes.Length;i++)
        {
            int index=i;
            float x=.04f+(i%3)*.31f, y=.39f-(i/3)*.36f;
            var tile=MountedPhoneUI.Box(board.transform,"Pipe",x,y,x+.29f,y+.34f,new Color32(178,213,224,255));
            MountedPhoneUI.ApplyFrame(tile.GetComponent<Image>());
            var pipe=MountedPhoneUI.Box(tile,"Pipe art",.08f,.03f,.92f,.44f,Color.white).GetComponent<Image>();
            pipe.sprite=pipeSprite;
            pipe.preserveAspect=true;
            var fly=MountedPhoneUI.Box(tile,"Fly",.1f,.36f,.9f,.98f,Color.white).GetComponent<Image>();
            fly.preserveAspect=true;
            tile.GetComponent<Image>().raycastTarget=true;
            var hit=tile.gameObject.AddComponent<Button>();
            hit.targetGraphic=tile.GetComponent<Image>();
            hit.transition=Selectable.Transition.None;
            hit.onClick.AddListener(()=>Whack(index));
            holes[i]=new Hole {pipeImage=pipe,flyImage=fly,hitButton=hit};
        }
        gameOverPanel=MountedPhoneUI.Box(screen,"Results",.04f,.04f,.96f,.78f,Color.clear).gameObject;
        resultText=MountedPhoneUI.Label(gameOverPanel.transform,"Score",.06f,.45f,.94f,.85f,2.4f);
        MountedPhoneUI.Action(gameOverPanel.transform,"Play again",.12f,.16f,.88f,.36f,BeginRun);
        resultText.color = MountedPhoneUI.Ink;
    }
    public void StartGame()
    {
        ResetGame();
        mainMenuPanel.SetActive(true);
        FlyMusicManager.Instance?.ReturnToFly1();
    }
    public void BeginRun()
    {
        Score = 0; Lives = startingLives; remaining = roundSeconds; nextSpawn = 0.4f;
        IsPlaying = true;
        mainMenuPanel.SetActive(false); gameOverPanel.SetActive(false); board.SetActive(true);
        foreach (var hole in holes) { hole.up = false; RenderHole(hole); }
        DopamineManager.Instance?.SetPlayingOnPhone(false);
        DopamineManager.Instance?.ResetPhoneGameMultiplier();
        FlyMusicManager.Instance?.RequestTransitionToGameplay();
        UpdateUI();
    }
    public void ResetGame()
    {
        IsPlaying = false;
        if (board != null) board.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (holes != null) foreach (var hole in holes) { hole.up = false; RenderHole(hole); }
        DopamineManager.Instance?.SetPlayingOnPhone(false);
        DopamineManager.Instance?.ResetPhoneGameMultiplier();
        FlyMusicManager.Instance?.StopMusic();
    }
    void OnDisable() { ResetGame(); }
    void Update()
    {
        if (!IsPlaying || Time.timeScale == 0) return;
        remaining -= Time.deltaTime;
        if (remaining <= 0) { Finish(); return; }
        float visibleTime = Mathf.Max(0.7f, 1.65f - Score * 0.025f);
        foreach (var hole in holes)
        {
            if (!hole.up) continue;
            hole.age += Time.deltaTime;
            if (hole.age >= visibleTime)
            {
                hole.up = false; Lives--;
                if (hitSource != null) hitSource.Play();
                if (Lives <= 0) { Finish(); return; }
            }
            RenderHole(hole);
        }
        nextSpawn -= Time.deltaTime;
        if (nextSpawn <= 0)
        {
            int start = Random.Range(0, holes.Length);
            for (int i = 0; i < holes.Length; i++)
            {
                var hole = holes[(start + i) % holes.Length];
                if (hole.up) continue;
                hole.up = true; hole.age = 0; RenderHole(hole); break;
            }
            nextSpawn = Mathf.Max(0.4f, 0.95f - Score * 0.015f);
        }
        UpdateUI();
    }
    public void Whack(int index)
    {
        if (!IsPlaying || Time.timeScale == 0 || index < 0 || index >= holes.Length) return;
        var hole = holes[index];
        if (!hole.up) return;
        hole.up = false; Score++;
        RenderHole(hole);
        if (scoreSource != null) scoreSource.Play();
        var dopamine = DopamineManager.Instance;
        if (dopamine != null)
        {
            dopamine.IncreasePhoneGameMultiplier();
            dopamine.AddDopamine(6f * dopamine.GetPhoneGameMultiplier() * TaxiBuildStats.DopamineGain);
        }
        TaxiRideManager.Instance?.RecordPhonePoint();
        UpdateUI();
    }
    void RenderHole(Hole hole)
    {
        if (hole.pipeImage != null && pipeSprite != null) hole.pipeImage.sprite = pipeSprite;
        if (hole.flyImage == null) return;
        hole.flyImage.sprite = flySprite;
        hole.flyImage.gameObject.SetActive(hole.up);
        hole.hitButton.interactable = IsPlaying && hole.up;
        float rise = Mathf.Clamp01(hole.age / 0.16f);
        hole.flyImage.rectTransform.anchoredPosition = new Vector2(0, -hole.flyImage.rectTransform.rect.height * (1 - rise));
    }
    void Finish()
    {
        IsPlaying = false;
        foreach (var hole in holes) { hole.up = false; RenderHole(hole); }
        board.SetActive(false);
        gameOverPanel.SetActive(true);
        resultText.text = (Lives > 0 ? "TIME UP!" : "GAME OVER") + "\nSCORE: " + Score;
        FlyMusicManager.Instance?.ReturnToFly1();
        UpdateUI();
    }
    void UpdateUI() { scoreText.text = $"SCORE: {Score}   LIVES: {Lives}\nTIME: {Mathf.CeilToInt(Mathf.Max(0, remaining))}"; }
}
