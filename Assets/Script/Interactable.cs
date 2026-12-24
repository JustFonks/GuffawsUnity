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

    private bool playerNear;

    void Start()
    {
        if (player == null) player = GameRefs.Instance.player;
        if (popup == null)
            popup = (popupKind == PopupKind.Clue) ? GameRefs.Instance.cluePopup : GameRefs.Instance.safePopup;

        if (room == null && popupKind == PopupKind.Clue)
        {
            RoomInfo info = GetComponentInParent<RoomInfo>();
            if (info != null) room = info.GetComponentInChildren<PuzzleRoom>();
        }

        prompt.SetActive(false);
        popup.SetActive(false);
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

            // Se esta pista está ligada ao puzzle, escreve o dígito no popup partilhado
            if (open && room != null)
            {
                popup.GetComponentInChildren<TMP_Text>(true).text =
                    "Dígito " + (digitIndex + 1) + ": " + room.Code[digitIndex] + "\n\nPress E to close";
            }

            popup.SetActive(open);
            prompt.SetActive(!open);
            player.canMove = !open;
            Debug.Log("[POPUP] " + name + (open ? " aberto" : " fechado"));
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
