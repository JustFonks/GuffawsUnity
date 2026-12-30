using System.Collections;
using TMPro;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryUI : MonoBehaviour
{
    public static bool IsOpen;

    public GameObject panel;        // o InventoryPanel
    public Transform slotParent;    // o objeto Slots (com Grid Layout Group)
    public GameObject slotPrefab;
    public Movement player;

    public float animTime = 0.15f;  // duração da animação (segundos)

    private CanvasGroup group;
    private Coroutine anim;

    private Health health;
    private PlayerAttack attack;

    // textos com os valores (criados uma vez no Start)
    private TextMeshProUGUI vidaTxt, danoTxt, ataqueTxt, dpsTxt, alcanceTxt, velTxt, saltoTxt;

    // secção Guffaw's Gifts
    private Image giftIcon;
    private TextMeshProUGUI giftNome, giftTxt;

    void Start()
    {
        group = panel.GetComponent<CanvasGroup>();
        health = player.GetComponent<Health>();
        attack = player.GetComponent<PlayerAttack>();
        ArrumarLayout();
        BuildStats();
        BuildGift();

        IsOpen = false;
        panel.SetActive(false);
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.tabKey.wasPressedThisFrame) return;

        if (IsOpen) Close();
        else if (player.canMove) Open();   // não abre com popup ou pausa abertos
    }

    void Open()
    {
        IsOpen = true;
        Sons.Tocar("inventario");
        player.canMove = false;
        Time.timeScale = 0f;
        Refresh();

        group.alpha = 0f;
        panel.transform.localScale = Vector3.one * 0.85f;
        panel.SetActive(true);

        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(Animar(true));
    }

    void Close()
    {
        IsOpen = false;
        player.canMove = true;
        Time.timeScale = 1f;

        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(Animar(false));
    }

    // Usa unscaledDeltaTime porque o jogo está parado (timeScale = 0)
    IEnumerator Animar(bool abrir)
    {
        float t = 0f;
        while (t < animTime)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / animTime);
            float e = 1f - (1f - k) * (1f - k);   // começa rápido e abranda no fim
            float v = abrir ? e : 1f - e;

            group.alpha = v;
            panel.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, v);
            yield return null;
        }

        if (!abrir) panel.SetActive(false);
    }

    // Slots em cima, stats por baixo
    void ArrumarLayout()
    {
        panel.GetComponent<RectTransform>().sizeDelta = new Vector2(700f, 590f);

        Vector2 topo = new Vector2(0.5f, 1f);
        UIKit.Place((RectTransform)slotParent, topo, topo, new Vector2(0f, -70f), new Vector2(660f, 150f));
    }

    // ---------- stats ----------

    void BuildStats()
    {
        // coluna esquerda: combate
        vidaTxt = Row("Vida", 30f, -245f);
        danoTxt = Row("Dano", 30f, -290f);
        ataqueTxt = Row("Ataques/s", 30f, -335f);
        dpsTxt = Row("Dano/s", 30f, -380f);

        // coluna direita: alcance e movimento
        alcanceTxt = Row("Alcance", 370f, -245f);
        velTxt = Row("Velocidade", 370f, -290f);
        saltoTxt = Row("Salto", 370f, -335f);
    }

    // Cria "Nome ........ valor" e devolve o texto do valor
    TextMeshProUGUI Row(string label, float x, float y)
    {
        Vector2 topLeft = new Vector2(0f, 1f);

        TextMeshProUGUI nome = UIKit.Label(panel.transform, label, 26f, new Color(0.75f, 0.75f, 0.8f), TextAlignmentOptions.Left, false);
        UIKit.Place(nome.rectTransform, topLeft, topLeft, new Vector2(x, y), new Vector2(170f, 40f));

        TextMeshProUGUI valor = UIKit.Label(panel.transform, "", 28f, Color.white, TextAlignmentOptions.Right, true);
        UIKit.Place(valor.rectTransform, topLeft, topLeft, new Vector2(x + 150f, y), new Vector2(150f, 40f));
        valor.richText = true;
        return valor;
    }

    void BuildGift()
    {
        Vector2 tl = new Vector2(0f, 1f);

        TextMeshProUGUI titulo = UIKit.Label(panel.transform, "GUFFAW'S GIFTS", 26f, new Color(0.78f, 0.42f, 1f), TextAlignmentOptions.Left, true);
        UIKit.Place(titulo.rectTransform, tl, tl, new Vector2(30f, -430f), new Vector2(640f, 36f));

        giftIcon = UIKit.Img("GiftIcon", panel.transform, Color.gray);
        UIKit.Place(giftIcon.rectTransform, tl, tl, new Vector2(30f, -475f), new Vector2(90f, 90f));

        giftNome = UIKit.Label(panel.transform, "", 26f, Color.white, TextAlignmentOptions.Left, true);
        UIKit.Place(giftNome.rectTransform, tl, tl, new Vector2(140f, -470f), new Vector2(230f, 100f));

        giftTxt = UIKit.Label(panel.transform, "", 19f, Color.white, TextAlignmentOptions.Left, false);
        giftTxt.richText = true;
        UIKit.Place(giftTxt.rectTransform, tl, tl, new Vector2(380f, -465f), new Vector2(300f, 115f));
    }

    void RefreshGift()
    {
        Gift g = GuffawGifts.Current;

        if (g == GuffawGifts.None)
        {
            giftIcon.sprite = null;
            giftIcon.color = new Color(0.3f, 0.3f, 0.3f);
            giftNome.text = "Sem presente";
            giftTxt.text = "Faz um loop para ganhares um.";
            return;
        }

        RunManager.Instance.GetComponent<GiftScreen>().SetIcon(giftIcon, g);
        giftNome.text = g.nome;
        giftTxt.text = "<color=#66FF73>" + g.bom + "</color>\n<color=#FF6666>" + g.mau + "</color>";
    }

    void Refresh()
    {
        float ataquesPorSegundo = 1f / Mathf.Max(attack.FinalCooldown, 0.01f);

        vidaTxt.text = Mathf.Max(health.Current, 0) + " / " + health.Max + Bonus("vida");
        danoTxt.text = attack.FinalDamage + Bonus("dano");
        ataqueTxt.text = ataquesPorSegundo.ToString("0.0") + Bonus("ataque");
        dpsTxt.text = (attack.FinalDamage * ataquesPorSegundo).ToString("0.0");
        alcanceTxt.text = (attack.FinalRange + attack.FinalRadius).ToString("0.0");
        velTxt.text = player.FinalSpeed.ToString("0.0") + Bonus("velocidade");
        saltoTxt.text = player.FinalJump.ToString("0.0");

        RefreshSlots();
        RefreshGift();
    }

    void RefreshSlots()
    {
        foreach (Transform child in slotParent) Destroy(child.gameObject);

        if (Inventory.Instance == null) return;

        foreach (InventoryEntry e in Inventory.Instance.entries)
        {
            GameObject slot = Instantiate(slotPrefab, slotParent);
            slot.GetComponent<InventorySlot>().Set(e);
        }
    }

    // " +2" com a cor do upgrade, ou nada se ainda não apanhaste nenhum
    string Bonus(string id)
    {
        if (Inventory.Instance == null) return "";

        foreach (InventoryEntry e in Inventory.Instance.entries)
        {
            if (e.id == id && e.quantidade > 0)
                return " <color=#" + ColorUtility.ToHtmlStringRGB(e.cor) + ">+" + e.quantidade + "</color>";
        }
        return "";
    }
}
