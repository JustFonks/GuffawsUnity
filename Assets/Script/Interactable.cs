using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public enum PopupKind { Clue, Safe }

public class Interactable : MonoBehaviour
{
    public GameObject prompt;
    public GameObject popup;          // nas salas (prefabs) fica vazio: vem do GameRefs
    public Movement player;           // idem

    [Header("Qual popup partilhado abrir (só se 'popup' estiver vazio)")]
    public PopupKind popupKind;

    [Header("Só para as pistas do puzzle (deixar vazio nos outros)")]
    public PuzzleRoom room;
    public int digitIndex;   // 0, 1 ou 2: qual dígito do código esta pista mostra
    public string clueTitle; // opcional: ex. "Cartaz Rasgado", "Diário"
    [TextArea(2, 4)]
    public string clueText;  // opcional: texto personalizado (usa {D} para inserir o dígito)

    private bool playerNear;

    void Start()
    {
        if (player == null && GameRefs.Instance != null) player = GameRefs.Instance.player;
        if (popup == null && GameRefs.Instance != null)
            popup = (popupKind == PopupKind.Clue) ? GameRefs.Instance.cluePopup : GameRefs.Instance.safePopup;

        if (room == null && popupKind == PopupKind.Clue)
        {
            RoomInfo info = GetComponentInParent<RoomInfo>();
            if (info != null) room = info.GetComponentInChildren<PuzzleRoom>();
        }

        if (prompt != null) prompt.SetActive(false);
        if (popup != null) popup.SetActive(false);
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;

        if (Time.timeScale == 0f) return;

        if (popup == null || prompt == null || player == null) return;

        if (!playerNear || kb == null || InventoryUI.IsOpen) return;

        if (kb.eKey.wasPressedThisFrame)
        {
            bool open = !popup.activeSelf;

            if (open && popupKind == PopupKind.Clue)
                FillClueText();

            popup.SetActive(open);
            prompt.SetActive(!open);
            player.canMove = !open;

            if (open && popupKind == PopupKind.Safe && GameRefs.Instance != null && GameRefs.Instance.safeInput != null)
            {
                GameRefs.Instance.safeInput.Select();
                GameRefs.Instance.safeInput.ActivateInputField();
            }

            Debug.Log("[POPUP] " + name + (open ? " aberto" : " fechado"));
        }
    }

    // Permite que scripts de puzzle (ex.: BalloonCountPuzzle) atualizem a pista dinamicamente
    public void SetClue(string title, string text)
    {
        clueTitle = title;
        clueText = text;
    }

    void FillClueText()
    {
        TMP_Text label = popup.GetComponentInChildren<TMP_Text>(true);
        if (label == null) return;

        bool hasDigit = room != null && !string.IsNullOrEmpty(room.Code) && digitIndex >= 0 && digitIndex < room.Code.Length;
        string digit = hasDigit ? room.Code[digitIndex].ToString() : "?";

        if (!string.IsNullOrEmpty(clueText))
        {
            string body = clueText.Replace("{D}", digit);
            string footer = "\n\n<size=78%><color=#5C4330>[E] Fechar</color></size>";
            if (!string.IsNullOrEmpty(clueTitle))
                label.text = "<size=118%><b>" + clueTitle + "</b></size>\n\n" + body + footer;
            else
                label.text = body + footer;
            return;
        }

        if (hasDigit)
        {
            string header = string.IsNullOrEmpty(clueTitle) ? "" : "<size=118%><b>" + clueTitle + "</b></size>\n\n";
            label.text = header + "Dígito " + (digitIndex + 1) + ": " + digit + "\n\n<size=78%><color=#5C4330>[E] Fechar</color></size>";
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNear = true;
        if (prompt != null) prompt.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNear = false;
        if (prompt != null) prompt.SetActive(false);   // só mexe se ainda existir
        if (popup != null && popup.activeSelf)
        {
            popup.SetActive(false);
            if (player != null) player.canMove = true;   // sem isto o jogador ficava preso
            Debug.Log("[POPUP] " + name + " fechado ao sair da zona");
        }
    }
}
