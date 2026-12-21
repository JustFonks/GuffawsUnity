using System.Collections;
using TMPro;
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

    void Start()
    {
        group = panel.GetComponent<CanvasGroup>();
        health = player.GetComponent<Health>();
        attack = player.GetComponent<PlayerAttack>();
        ArrumarLayout();
        BuildStats();

        IsOpen = false;
        panel.SetActive(false);
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.iKey.wasPressedThisFrame) return;

        if (IsOpen) Close();
        else if (player.canMove) Open();   // não abre com popup ou pausa abertos
    }

    void Open()
    {
        IsOpen = true;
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
        panel.GetComponent<RectTransform>().sizeDelta = new Vector2(700f, 440f);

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

    void Refresh()
    {
        float ataquesPorSegundo = 1f / Mathf.Max(attack.cooldown, 0.01f);

        vidaTxt.text = Mathf.Max(health.Current, 0) + " / " + health.Max + Bonus("vida");
        danoTxt.text = attack.damage + Bonus("dano");
        ataqueTxt.text = ataquesPorSegundo.ToString("0.0");
        dpsTxt.text = (attack.damage * ataquesPorSegundo).ToString("0.0");
        alcanceTxt.text = (attack.range + attack.radius).ToString("0.0");
        velTxt.text = player.speed.ToString("0.0") + Bonus("velocidade");
        saltoTxt.text = player.jumpSpeed.ToString("0.0");

        RefreshSlots();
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
