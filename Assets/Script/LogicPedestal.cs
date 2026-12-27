using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Um pedestal da sala de Dedução de Ordem.
// Carregar em E alterna a relíquia colocada (Vazio -> Estrela -> Lua -> Coroa -> Bilhete -> ...).
public class LogicPedestal : MonoBehaviour
{
    public LogicOrderPuzzle puzzle;
    public int slotIndex;                  // 0..3 (I, II, III, IV)
    public SpriteRenderer tokenRenderer;   // mostra o símbolo atual em cima do pedestal
    public TextMeshPro slotLabel;          // opcional: "I", "II", "III", "IV"
    public TextMeshPro symbolLabel;        // opcional: nome do símbolo (acessibilidade)
    public GameObject prompt;              // o "[E]" por cima

    public int CurrentSymbol { get; private set; } = -1;   // -1 = vazio

    private bool playerNear;
    private Vector3 tokenBasePos;
    private Vector3 tokenBaseScale;
    private Coroutine animCo;

    void Start()
    {
        if (puzzle == null)
        {
            RoomInfo info = GetComponentInParent<RoomInfo>();
            if (info != null) puzzle = info.GetComponentInChildren<LogicOrderPuzzle>();
        }

        if (tokenRenderer != null)
        {
            tokenBasePos = tokenRenderer.transform.localPosition;
            tokenBaseScale = tokenRenderer.transform.localScale;
        }

        if (prompt != null) prompt.SetActive(false);
        RefreshVisual();
    }

    public void SetSymbol(int index, bool animate)
    {
        CurrentSymbol = index;
        RefreshVisual();

        if (animate && tokenRenderer != null && tokenRenderer.gameObject.activeInHierarchy)
        {
            if (animCo != null) StopCoroutine(animCo);
            animCo = StartCoroutine(Pop());
        }
    }

    public void RefreshVisual()
    {
        if (puzzle == null || CurrentSymbol < 0 || CurrentSymbol >= puzzle.symbols.Length)
        {
            if (tokenRenderer != null) tokenRenderer.sprite = null;
            if (symbolLabel != null) symbolLabel.text = "—";
            return;
        }

        LogicOrderPuzzle.SymbolOption opt = puzzle.symbols[CurrentSymbol];
        if (tokenRenderer != null)
        {
            tokenRenderer.sprite = opt.sprite;
            tokenRenderer.color = Color.white;
        }
        if (symbolLabel != null) symbolLabel.text = opt.nome;
    }

    public void SetHighlight(Color color, float alpha = 1f)
    {
        if (tokenRenderer != null)
        {
            color.a = alpha;
            tokenRenderer.color = color;
        }
    }

    IEnumerator Pop()
    {
        float t = 0f;
        const float dur = 0.16f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            float bounce = 1f + Mathf.Sin(k * Mathf.PI) * 0.25f;
            tokenRenderer.transform.localScale = tokenBaseScale * bounce;
            tokenRenderer.transform.localPosition = tokenBasePos + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.12f);
            yield return null;
        }
        tokenRenderer.transform.localScale = tokenBaseScale;
        tokenRenderer.transform.localPosition = tokenBasePos;
    }

    void Update()
    {
        if (!playerNear || puzzle == null || puzzle.IsSolved) return;
        if (Time.timeScale == 0f || InventoryUI.IsOpen) return;
        if (RunManager.Instance != null && !RunManager.Instance.CanInteract) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
            puzzle.CyclePedestal(this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNear = true;
        if (prompt != null && (puzzle == null || !puzzle.IsSolved)) prompt.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNear = false;
        if (prompt != null) prompt.SetActive(false);
    }
}
