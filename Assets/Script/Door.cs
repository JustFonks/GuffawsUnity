using UnityEngine;
using UnityEngine.InputSystem;

public enum DoorType { Next, Loop, Finish }

public class Door : MonoBehaviour
{
    public DoorType type = DoorType.Next;   // Next = sala seguinte, Loop = voltar ao início (mais difícil), Finish = fim da demo
    public bool startsOpen;                 // ligar na sala inicial
    public GameObject prompt;               // o "E" por cima da porta (opcional)
    public Color openColor = Color.green;   // cor da porta quando abre
    public Door alsoOpen;                   // outra porta que abre ao mesmo tempo (o RoomInfo preenche)

    private bool isOpen;
    private bool playerNear;
    private SpriteRenderer sr;
    private Collider2D col;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();

        if (type == DoorType.Loop)
            GetComponent<Collider2D>().isTrigger = true;
    }

    void Start()
    {
        if (prompt != null) prompt.SetActive(false);
        if (startsOpen) Open();
    }

    // Chamado pelo CombatRoom / PuzzleRoom quando a sala fica resolvida
    public void Open()
    {
        if (isOpen) return;
        isOpen = true;

        col.isTrigger = true;      // o jogador deixa de bater na porta e passa a poder entrar
        sr.color = openColor;      // feedback visual

        if (alsoOpen != null && alsoOpen.gameObject.activeInHierarchy) alsoOpen.Open();
    }

    void Update()
    {
        if (!isOpen || !playerNear) return;
        if (RunManager.Instance == null || !RunManager.Instance.CanInteract) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
            RunManager.Instance.UseDoor(type);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!isOpen || !other.CompareTag("Player")) return;
        playerNear = true;
        if (prompt != null) prompt.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNear = false;
        if (prompt != null) prompt.SetActive(false);
    }
}
