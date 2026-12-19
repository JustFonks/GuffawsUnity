using System.Collections;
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

    void Start()
    {
        group = panel.GetComponent<CanvasGroup>();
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

    void Refresh()
    {
        foreach (Transform child in slotParent) Destroy(child.gameObject);

        foreach (InventoryEntry e in Inventory.Instance.entries)
        {
            GameObject slot = Instantiate(slotPrefab, slotParent);
            slot.GetComponent<InventorySlot>().Set(e);
        }
    }
}