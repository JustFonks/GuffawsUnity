using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Ecrã final (morte ou vitória), construído por código e inspirado no "Game Report" do Risk of Rain 2.
// O RunManager chama Show(...). Não precisas de montar nada no editor.
public class EndScreen : MonoBehaviour
{
    private CanvasGroup rootGroup;
    private List<CanvasGroup> reveal = new List<CanvasGroup>();   // linhas que aparecem uma a uma
    private TextMeshProUGUI scoreTxt;
    private Button menuButton;
    private int finalScore;
    private bool shown;

    private Color gold = new Color(1f, 0.82f, 0.25f);
    private Color red = new Color(0.92f, 0.22f, 0.22f);
    private Color purple = new Color(0.78f, 0.42f, 1f);
    private Color grey = new Color(0.82f, 0.82f, 0.86f);

    public void Show(bool won, int loops, string roomLabel, string killer)
    {
        if (shown) return;
        shown = true;

        Cursor.visible = true;

        // ---- dados ----
        Movement pm = (GameRefs.Instance != null) ? GameRefs.Instance.player : null;
        PlayerAttack pa = (pm != null) ? pm.GetComponent<PlayerAttack>() : null;
        Health ph = (pm != null) ? pm.GetComponent<Health>() : null;

        finalScore = RunStats.Score(loops, won);
        bool newRecord = RunStats.SaveRecords(finalScore, loops);
        Color accent = won ? gold : red;

        // ---- fundo e canvas ----
        Canvas canvas = UIKit.MakeCanvas("EndScreen", 100, transform, true);
        rootGroup = canvas.gameObject.AddComponent<CanvasGroup>();
        rootGroup.alpha = 0f;

        Image dim = UIKit.Img("Dim", canvas.transform, new Color(0.02f, 0.02f, 0.04f, 0.93f));
        UIKit.Stretch(dim.rectTransform, 0f);

        // ---- título ----
        Vector2 topC = new Vector2(0.5f, 1f);
        TextMeshProUGUI title = UIKit.Label(canvas.transform, won ? "VITÓRIA" : "MORRESTE", 96f, accent, TextAlignmentOptions.Center, true);
        title.characterSpacing = 14f;
        UIKit.Place(title.rectTransform, topC, topC, new Vector2(0f, -40f), new Vector2(1200f, 110f));

        string sub;
        if (won) sub = "Terminaste a demo com " + loops + (loops == 1 ? " loop" : " loops") + " completos";
        else
        {
            sub = (killer != "" ? "Derrotado por " + killer + "   -   " : "") + roomLabel + "   -   Loop " + loops;
        }
        TextMeshProUGUI subtitle = UIKit.Label(canvas.transform, sub, 34f, grey, TextAlignmentOptions.Center, false);
        UIKit.Place(subtitle.rectTransform, topC, topC, new Vector2(0f, -150f), new Vector2(1500f, 50f));

        Image line = UIKit.Img("Line", canvas.transform, new Color(accent.r, accent.g, accent.b, 0.8f));
        UIKit.Place(line.rectTransform, topC, topC, new Vector2(0f, -215f), new Vector2(1560f, 3f));

        // ---- três colunas ----
        RectTransform cols = UIKit.Rect("Columns", canvas.transform);
        Vector2 mid = new Vector2(0.5f, 0.5f);
        UIKit.Place(cols, mid, mid, new Vector2(0f, 15f), new Vector2(1560f, 540f));
        HorizontalLayoutGroup hg = cols.gameObject.AddComponent<HorizontalLayoutGroup>();
        hg.spacing = 36f;
        hg.childControlWidth = true;
        hg.childControlHeight = true;
        hg.childForceExpandWidth = true;
        hg.childForceExpandHeight = true;

        // Coluna 1: resumo
        Transform c1 = Column(cols, "RESUMO", accent);
        Row(c1, "Resultado", won ? "VITÓRIA" : "DERROTA", accent, Color.white, false);
        Row(c1, "Loops completos", loops.ToString(), purple, Color.white, false);
        Row(c1, "Salas concluídas", RunStats.roomsCleared.ToString(), Color.white, Color.white, false);
        Row(c1, "Tempo de jogo", RunStats.FormatTime(RunStats.time), Color.white, Color.white, false);
        Row(c1, "Boss derrotado", RunStats.bossDefeated ? "Sim" : "Não", RunStats.bossDefeated ? gold : Color.white, Color.white, false);
        Row(c1, "Dano causado", RunStats.damageDealt.ToString(), Color.white, Color.white, false);
        Row(c1, "Dano sofrido", RunStats.damageTaken.ToString(), Color.white, Color.white, false);
        Row(c1, "Dano por ataque", pa != null ? pa.damage.ToString() : "-", Color.white, Color.white, false);
        Row(c1, "Vida máxima", ph != null ? ph.Max.ToString() : "-", Color.white, Color.white, false);

        // Coluna 2: inimigos derrotados
        Transform c2 = Column(cols, "INIMIGOS DERROTADOS", accent);
        List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>(RunStats.kills);
        list.Sort((a, b) => b.Value.CompareTo(a.Value));

        if (list.Count == 0) Row(c2, "Nenhum", "", Color.white, Color.white, false);

        int shownRows = 0;
        int others = 0;
        foreach (KeyValuePair<string, int> kv in list)
        {
            if (shownRows < 7)
            {
                Row(c2, kv.Key, kv.Value.ToString(), Color.white, Color.white, false);
                shownRows++;
            }
            else others += kv.Value;
        }
        if (others > 0) Row(c2, "Outros", others.ToString(), Color.white, Color.white, false);
        Separator(c2);
        Row(c2, "Total", RunStats.totalKills.ToString(), accent, Color.white, false);

        // Coluna 3: upgrades
        Transform c3 = Column(cols, "UPGRADES", accent);
        int totalUp = 0;
        if (Inventory.Instance != null)
        {
            foreach (InventoryEntry e in Inventory.Instance.entries)
            {
                if (e.quantidade <= 0) continue;
                Row(c3, e.nome, "x" + e.quantidade, Color.white, e.cor, true);
                totalUp += e.quantidade;
            }
        }
        if (totalUp == 0) Row(c3, "Nenhum upgrade", "", Color.white, Color.white, false);
        else
        {
            Separator(c3);
            Row(c3, "Total", totalUp.ToString(), accent, Color.white, false);
        }

        // ---- pontuação e recorde ----
        Vector2 botC = new Vector2(0.5f, 0f);
        scoreTxt = UIKit.Label(canvas.transform, "PONTUAÇÃO  0", 60f, accent, TextAlignmentOptions.Center, true);
        UIKit.Place(scoreTxt.rectTransform, botC, botC, new Vector2(0f, 185f), new Vector2(1000f, 70f));

        string recText = newRecord ? "NOVO RECORDE!" : "RECORDE: " + RunStats.FormatNumber(RunStats.BestScore);
        TextMeshProUGUI rec = UIKit.Label(canvas.transform, recText, 30f, newRecord ? gold : grey, TextAlignmentOptions.Center, newRecord);
        UIKit.Place(rec.rectTransform, botC, botC, new Vector2(0f, 140f), new Vector2(1000f, 40f));
        AddReveal(rec.gameObject);

        // ---- botões ----
        menuButton = MakeButton(canvas.transform, "MENU PRINCIPAL", new Vector2(-210f, 40f), accent, GoMenu);
        MakeButton(canvas.transform, "TENTAR OUTRA VEZ", new Vector2(210f, 40f), accent, Retry);

        StartCoroutine(Play());
    }

    // ---------- construção ----------

    Transform Column(Transform parent, string title, Color accent)
    {
        RectTransform rt = UIKit.Rect("Column", parent);
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.color = new Color(0.07f, 0.07f, 0.1f, 0.95f);
        bg.raycastTarget = false;

        VerticalLayoutGroup vg = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(28, 28, 22, 22);
        vg.spacing = 6f;
        vg.childAlignment = TextAnchor.UpperLeft;
        vg.childControlWidth = true;
        vg.childControlHeight = true;
        vg.childForceExpandWidth = true;
        vg.childForceExpandHeight = false;

        TextMeshProUGUI t = UIKit.Label(rt, title, 30f, accent, TextAlignmentOptions.Left, true);
        t.characterSpacing = 6f;
        LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 46f;
        AddReveal(t.gameObject);

        Separator(rt);
        return rt;
    }

    void Separator(Transform col)
    {
        Image sep = UIKit.Img("Sep", col, new Color(1f, 1f, 1f, 0.18f));
        LayoutElement le = sep.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 3f;
    }

    void Row(Transform col, string label, string value, Color valueColor, Color chip, bool hasChip)
    {
        RectTransform row = UIKit.Rect("Row", col);
        HorizontalLayoutGroup hg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        hg.spacing = 12f;
        hg.childAlignment = TextAnchor.MiddleLeft;
        hg.childControlWidth = true;
        hg.childControlHeight = true;
        hg.childForceExpandWidth = false;
        hg.childForceExpandHeight = false;

        LayoutElement rowLE = row.gameObject.AddComponent<LayoutElement>();
        rowLE.preferredHeight = 40f;
        AddReveal(row.gameObject);

        if (hasChip)
        {
            Image sq = UIKit.Img("Chip", row, chip);
            LayoutElement q = sq.gameObject.AddComponent<LayoutElement>();
            q.preferredWidth = 26f;
            q.preferredHeight = 26f;
        }

        TextMeshProUGUI l = UIKit.Label(row, label, 28f, grey, TextAlignmentOptions.Left, false);
        LayoutElement ll = l.gameObject.AddComponent<LayoutElement>();
        ll.flexibleWidth = 1f;

        TextMeshProUGUI v = UIKit.Label(row, value, 30f, valueColor, TextAlignmentOptions.Right, true);
        LayoutElement vl = v.gameObject.AddComponent<LayoutElement>();
        vl.minWidth = 70f;
    }

    void AddReveal(GameObject go)
    {
        CanvasGroup g = go.AddComponent<CanvasGroup>();
        g.alpha = 0f;
        reveal.Add(g);
    }

    Button MakeButton(Transform parent, string text, Vector2 pos, Color accent, UnityEngine.Events.UnityAction onClick)
    {
        Vector2 botC = new Vector2(0.5f, 0f);
        RectTransform rt = UIKit.Rect("Button", parent);
        UIKit.Place(rt, botC, botC, pos, new Vector2(380f, 76f));

        Image img = rt.gameObject.AddComponent<Image>();
        img.color = Color.white;

        Outline outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.16f, 0.16f, 0.2f, 1f);
        cb.highlightedColor = new Color(0.34f, 0.34f, 0.42f, 1f);
        cb.selectedColor = new Color(0.34f, 0.34f, 0.42f, 1f);
        cb.pressedColor = new Color(0.5f, 0.5f, 0.6f, 1f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        b.onClick.AddListener(onClick);

        TextMeshProUGUI t = UIKit.Label(rt, text, 32f, Color.white, TextAlignmentOptions.Center, true);
        UIKit.Stretch(t.rectTransform, 0f);
        return b;
    }

    // ---------- ações ----------

    void GoMenu()
    {
        Time.timeScale = 1f;
        string scene = (RunManager.Instance != null) ? RunManager.Instance.menuScene : "Main_Menu";
        SceneManager.LoadScene(scene);
    }

    void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ---------- animação (usa tempo "real" porque o jogo está parado) ----------

    IEnumerator Play()
    {
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            rootGroup.alpha = Mathf.Clamp01(t / 0.5f);
            yield return null;
        }
        rootGroup.alpha = 1f;

        float step = 0.05f;
        float total = reveal.Count * step + 0.3f;
        t = 0f;
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            for (int i = 0; i < reveal.Count; i++)
                reveal[i].alpha = Mathf.Clamp01((t - i * step) / 0.25f);
            yield return null;
        }
        for (int i = 0; i < reveal.Count; i++) reveal[i].alpha = 1f;

        // pontuação a subir
        t = 0f;
        while (t < 1.2f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 1.2f);
            k = 1f - (1f - k) * (1f - k);
            scoreTxt.text = "PONTUAÇÃO  " + RunStats.FormatNumber(Mathf.RoundToInt(finalScore * k));
            yield return null;
        }
        scoreTxt.text = "PONTUAÇÃO  " + RunStats.FormatNumber(finalScore);

        if (EventSystem.current != null && menuButton != null)
            EventSystem.current.SetSelectedGameObject(menuButton.gameObject);
    }
}
