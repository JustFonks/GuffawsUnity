using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Uma alavanca animada (5 frames) para a sala de Circuito no Alto.
// Estado: cima (desligada / OFF) ou baixo (ligada / ON).
public class LeverSwitch : MonoBehaviour
{
    public LeverCircuitPuzzle puzzle;
    public int leverIndex;                  // 0..3
    public SpriteRenderer leverRenderer;    // o sprite da alavanca
    public Sprite[] frames;                 // 5 frames: [0] cima (OFF) -> [4] baixo (ON)
    public SpriteRenderer iconRenderer;     // opcional: símbolo por cima da alavanca
    public TextMeshPro idLabel;             // opcional: letra/número por cima (ex.: A, B, C, D)
    public TextMeshPro statusLabel;         // "ON" / "OFF"
    public GameObject prompt;               // o "[E]" por cima

    public float frameDelay = 0.045f;
    public bool IsOn { get; private set; }

    private bool playerNear;
    private bool animating;
    private Coroutine animCo;

    void Start()
    {
        if (puzzle == null)
        {
            RoomInfo info = GetComponentInParent<RoomInfo>();
            if (info != null) puzzle = info.GetComponentInChildren<LeverCircuitPuzzle>();
        }

        if (leverRenderer == null) leverRenderer = GetComponent<SpriteRenderer>();
        if (prompt != null) prompt.SetActive(false);

        ApplyStateInstant(false);
    }

    public void ApplyStateInstant(bool on)
    {
        IsOn = on;
        if (frames != null && frames.Length > 0 && leverRenderer != null)
            leverRenderer.sprite = on ? frames[frames.Length - 1] : frames[0];

        UpdateStatusText();
    }

    public void SetStateAnimated(bool on)
    {
        if (IsOn == on && !animating) return;
        IsOn = on;

        if (animCo != null) StopCoroutine(animCo);
        if (gameObject.activeInHierarchy && frames != null && frames.Length > 1 && leverRenderer != null)
            animCo = StartCoroutine(AnimateTo(on));
        else
            ApplyStateInstant(on);

        UpdateStatusText();
    }

    void UpdateStatusText()
    {
        if (statusLabel == null) return;
        statusLabel.text = IsOn ? "ON" : "OFF";
        statusLabel.color = IsOn ? new Color(0.45f, 1f, 0.55f) : new Color(0.95f, 0.5f, 0.45f);
    }

    IEnumerator AnimateTo(bool on)
    {
        animating = true;
        int start = on ? 0 : frames.Length - 1;
        int end = on ? frames.Length - 1 : 0;
        int step = on ? 1 : -1;

        for (int i = start; i != end + step; i += step)
        {
            leverRenderer.sprite = frames[i];
            yield return new WaitForSeconds(frameDelay);
        }
        animating = false;
    }

    void Update()
    {
        if (!playerNear || animating || IsOn || puzzle == null || puzzle.IsSolved) return;
        if (Time.timeScale == 0f || InventoryUI.IsOpen) return;
        if (RunManager.Instance != null && !RunManager.Instance.CanInteract) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
            puzzle.PullLever(this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNear = true;
        if (prompt != null && !IsOn && (puzzle == null || !puzzle.IsSolved))
            prompt.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNear = false;
        if (prompt != null) prompt.SetActive(false);
    }
}
