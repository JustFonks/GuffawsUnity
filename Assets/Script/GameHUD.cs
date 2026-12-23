using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// HUD construído por código (o RunManager cria-o sozinho):
//  - em baixo à esquerda: barra de vida grande + indicador pequeno do inventário
//  - em cima à direita: contador de LOOPS, sala, tempo, abates e recorde
public class GameHUD : MonoBehaviour
{
    private Canvas canvas;
    private Health hp;

    // vida
    private RectTransform fillRT, trailRT, tickParent;
    private Image fillImg;
    private TextMeshProUGUI hpText;
    private int lastMax = -1;
    private int lastCur = -999;
    private float trailRatio = 1f;
    private float holdUntil;

    // inventário
    private RectTransform chipRow;
    private List<Image> chipImgs = new List<Image>();
    private List<TextMeshProUGUI> chipTxts = new List<TextMeshProUGUI>();
    private int chipCount = -1;
    private float chipTimer;

    // canto superior direito
    private TextMeshProUGUI loopTxt, roomTxt, timeTxt, killsTxt;
    private string cLoop = "", cRoom = "", cTime = "", cKills = "";

    private Color grey = new Color(0.75f, 0.75f, 0.8f);

    void Start()
    {
        canvas = UIKit.MakeCanvas("HUD", -1, transform, false);   // -1: fica por baixo dos popups, inventário e pausa

        GameRefs refs = GetComponent<GameRefs>();
        if (refs != null && refs.player != null) hp = refs.player.GetComponent<Health>();

        BuildHealth();
        BuildChipRow();
        BuildTopRight();
    }

    public void Hide()
    {
        if (canvas != null) canvas.enabled = false;
        enabled = false;
    }

    // ---------- construção ----------

    void BuildHealth()
    {
        RectTransform frame = UIKit.Rect("HealthFrame", canvas.transform);
        UIKit.Place(frame, Vector2.zero, Vector2.zero, new Vector2(50f, 50f), new Vector2(520f, 58f));
        Image fimg = frame.gameObject.AddComponent<Image>();
        fimg.color = new Color(0.02f, 0.02f, 0.03f, 0.92f);
        fimg.raycastTarget = false;

        RectTransform inner = UIKit.Rect("Inner", frame);
        UIKit.Stretch(inner, 5f);
        Image bg = inner.gameObject.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.05f, 0.05f, 1f);
        bg.raycastTarget = false;

        trailRT = MakeBar("Trail", inner, new Color(1f, 1f, 1f, 0.55f));   // rasto branco quando levas dano
        fillRT = MakeBar("Fill", inner, new Color(0.25f, 0.85f, 0.3f));
        fillImg = fillRT.GetComponent<Image>();

        tickParent = UIKit.Rect("Ticks", inner);
        UIKit.Stretch(tickParent, 0f);

        hpText = UIKit.Label(inner, "", 30f, Color.white, TextAlignmentOptions.Center, true);
        UIKit.Stretch(hpText.rectTransform, 0f);

        TextMeshProUGUI lbl = UIKit.Label(canvas.transform, "VIDA", 24f, grey, TextAlignmentOptions.Left, true);
        lbl.characterSpacing = 6f;
        UIKit.Place(lbl.rectTransform, Vector2.zero, Vector2.zero, new Vector2(54f, 112f), new Vector2(200f, 30f));
    }

    RectTransform MakeBar(string n, Transform parent, Color c)
    {
        Image im = UIKit.Img(n, parent, c);
        RectTransform rt = im.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    void BuildChipRow()
    {
        chipRow = UIKit.Rect("InventoryChips", canvas.transform);
        UIKit.Place(chipRow, Vector2.zero, Vector2.zero, new Vector2(54f, 150f), new Vector2(560f, 30f));
    }

    void BuildTopRight()
    {
        RectTransform box = UIKit.Rect("TopRight", canvas.transform);
        UIKit.Place(box, Vector2.one, Vector2.one, new Vector2(-40f, -36f), new Vector2(470f, 235f));
        Image bg = box.gameObject.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.4f);
        bg.raycastTarget = false;

        loopTxt = TopLine(box, 66f, new Color(0.78f, 0.42f, 1f), true, -8f, 80f);
        roomTxt = TopLine(box, 34f, Color.white, true, -88f, 42f);
        timeTxt = TopLine(box, 28f, grey, false, -130f, 34f);
        killsTxt = TopLine(box, 28f, grey, false, -162f, 34f);

        TextMeshProUGUI rec = TopLine(box, 24f, new Color(1f, 0.82f, 0.3f), false, -196f, 30f);
        rec.text = "RECORDE: LOOP " + RunStats.BestLoop;
    }

    TextMeshProUGUI TopLine(RectTransform box, float size, Color color, bool bold, float y, float h)
    {
        TextMeshProUGUI t = UIKit.Label(box, "", size, color, TextAlignmentOptions.Right, bold);
        UIKit.Place(t.rectTransform, Vector2.one, Vector2.one, new Vector2(-18f, y), new Vector2(430f, h));
        return t;
    }

    void BuildChips(int n)
    {
        chipCount = n;
        foreach (Transform old in chipRow) Destroy(old.gameObject);
        chipImgs.Clear();
        chipTxts.Clear();

        Vector2 mid = new Vector2(0f, 0.5f);
        for (int i = 0; i < n; i++)
        {
            RectTransform cell = UIKit.Rect("Chip", chipRow);
            UIKit.Place(cell, mid, mid, new Vector2(i * 92f, 0f), new Vector2(86f, 28f));

            Image sq = UIKit.Img("Color", cell, Color.white);
            UIKit.Place(sq.rectTransform, mid, mid, Vector2.zero, new Vector2(26f, 26f));

            TextMeshProUGUI num = UIKit.Label(cell, "0", 26f, Color.white, TextAlignmentOptions.Left, true);
            UIKit.Place(num.rectTransform, mid, mid, new Vector2(34f, 0f), new Vector2(50f, 28f));

            chipImgs.Add(sq);
            chipTxts.Add(num);
        }

        TextMeshProUGUI hint = UIKit.Label(chipRow, "[TAB]", 22f, grey, TextAlignmentOptions.Left, false);
        UIKit.Place(hint.rectTransform, mid, mid, new Vector2(n * 92f + 4f, 0f), new Vector2(60f, 28f));
    }

    // ---------- atualização ----------

    void Update()
    {
        UpdateHealth();
        UpdateChips();
        UpdateTopRight();
    }

    void UpdateHealth()
    {
        if (hp == null) return;

        int cur = Mathf.Max(hp.Current, 0);
        int max = hp.Max;

        if (max != lastMax)
        {
            lastMax = max;
            BuildTicks(max);
        }

        float ratio = (max > 0) ? (float)cur / max : 0f;

        if (cur < lastCur) holdUntil = Time.unscaledTime + 0.35f;   // levou dano: o rasto branco espera um bocadinho
        lastCur = cur;

        if (ratio >= trailRatio) trailRatio = ratio;
        else if (Time.unscaledTime > holdUntil)
            trailRatio = Mathf.MoveTowards(trailRatio, ratio, Time.unscaledDeltaTime * 0.8f);

        fillRT.anchorMax = new Vector2(ratio, 1f);
        trailRT.anchorMax = new Vector2(trailRatio, 1f);
        hpText.text = cur + " / " + max;

        Color c;
        if (ratio > 0.5f) c = new Color(0.25f, 0.85f, 0.3f);
        else if (ratio > 0.34f) c = new Color(0.95f, 0.8f, 0.2f);
        else
        {
            c = new Color(0.9f, 0.18f, 0.18f);
        }
        fillImg.color = c;
    }

    void BuildTicks(int max)
    {
        foreach (Transform old in tickParent) Destroy(old.gameObject);
        if (max > 20) return;

        for (int i = 1; i < max; i++)
        {
            Image im = UIKit.Img("Tick", tickParent, new Color(0f, 0f, 0f, 0.85f));
            RectTransform rt = im.rectTransform;
            float x = (float)i / max;
            rt.anchorMin = new Vector2(x, 0f);
            rt.anchorMax = new Vector2(x, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(3f, 0f);
            rt.anchoredPosition = Vector2.zero;
        }
    }

    void UpdateChips()
    {
        chipTimer -= Time.unscaledDeltaTime;
        if (chipTimer > 0f) return;
        chipTimer = 0.2f;

        Inventory inv = Inventory.Instance;
        if (inv == null) return;

        if (inv.entries.Count != chipCount) BuildChips(inv.entries.Count);

        for (int i = 0; i < chipCount && i < chipImgs.Count; i++)
        {
            InventoryEntry e = inv.entries[i];
            bool has = e.quantidade > 0;

            Color c = e.cor;
            c.a = has ? 1f : 0.22f;
            chipImgs[i].color = c;

            chipTxts[i].text = e.quantidade.ToString();
            chipTxts[i].color = has ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        }
    }

    void UpdateTopRight()
    {
        RunManager rm = RunManager.Instance;
        if (rm == null) return;

        Set(loopTxt, ref cLoop, "LOOP " + rm.loop);
        Set(roomTxt, ref cRoom, rm.RoomLabel);
        Set(timeTxt, ref cTime, "TEMPO " + RunStats.FormatTime(RunStats.time));
        Set(killsTxt, ref cKills, "ABATES: " + RunStats.totalKills);
    }

    // Só mexe no texto quando muda (evita trabalho desnecessário todos os frames)
    void Set(TextMeshProUGUI t, ref string cache, string value)
    {
        if (cache == value) return;
        cache = value;
        t.text = value;
    }
}
