using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public enum DoorType { Next, Loop, Finish }

public class Door : MonoBehaviour
{
    public DoorType type = DoorType.Next;   // Next = sala seguinte, Loop = voltar ao início (mais difícil), Finish = fim da demo
    public bool startsOpen;                 // ligar na sala inicial
    public GameObject prompt;               // o "E" por cima da porta (opcional)
    public Door alsoOpen;                   // outra porta que abre ao mesmo tempo (o RoomInfo preenche)

    [Header("Ao abrir")]
    public Sprite openSprite;               // opcional: desenho da porta aberta. Se vazio, a porta abre com uma animação
    public bool hingeLeft = false;          // lado das dobradiças: a porta encolhe para esse lado (a Door 8 tem a maçaneta à esquerda, por isso dobradiças à direita)
    public float openWidth = 0.18f;         // largura final da porta aberta (1 = igual à fechada)
    public float swingTime = 0.6f;          // duração da animação
    public Color doorwayColor = new Color(0.05f, 0.04f, 0.04f);   // cor do vão escuro por trás (a porta de loop usa roxo)
    public AudioClip openSound;             // opcional: som ao abrir
    public Color openColor = Color.green;   // só é usado em portas sem desenho (placeholders)

    private bool isOpen;
    private bool playerNear;
    private SpriteRenderer sr;
    private Collider2D col;
    private Transform visual;               // cópia do desenho da porta que é animada

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();

        if (type == DoorType.Loop)
            col.isTrigger = true;   // fechada nunca bloqueia o caminho
    }

    void Start()
    {
        if (prompt != null) prompt.SetActive(false);
        if (startsOpen) OpenDoor(true);
    }

    // Chamado pelo CombatRoom / PuzzleRoom quando a sala fica resolvida
    public void Open()
    {
        OpenDoor(false);
    }

    void OpenDoor(bool instant)
    {
        if (isOpen) return;
        isOpen = true;

        col.isTrigger = true;      // o jogador deixa de bater na porta e passa a poder entrar

        if (openSound != null && !instant)
            AudioSource.PlayClipAtPoint(openSound, transform.position);

        if (!instant) Sons.Tocar("porta");
        if (sr.sprite == null)
        {
            sr.color = openColor;                // placeholder sem desenho: só muda de cor
        }
        else if (openSprite != null)
        {
            sr.sprite = openSprite;              // troca para o desenho da porta aberta
        }
        else
        {
            BuildVisuals();                      // vão escuro + porta que se abre
            if (instant) Pose(openWidth);
            else StartCoroutine(Swing());
        }

        if (alsoOpen != null && alsoOpen.gameObject.activeInHierarchy) alsoOpen.Open();
    }

    // Esconde o desenho original e cria duas cópias: o vão escuro (atrás) e a porta (à frente)
    void BuildVisuals()
    {
        Color way = (type == DoorType.Loop) ? new Color(0.28f, 0.06f, 0.45f) : doorwayColor;

        MakeCopy("Doorway", way, sr.sortingOrder);
        visual = MakeCopy("DoorVisual", sr.color, sr.sortingOrder + 1);
        sr.enabled = false;
    }

    Transform MakeCopy(string n, Color c, int order)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(transform, false);

        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sr.sprite;
        r.flipX = sr.flipX;
        r.flipY = sr.flipY;
        r.color = c;
        r.sharedMaterial = sr.sharedMaterial;
        r.sortingLayerID = sr.sortingLayerID;
        r.sortingOrder = order;
        return go.transform;
    }

    // s = largura da porta (1 = fechada). A porta encolhe mantendo o lado das dobradiças no mesmo sítio.
    void Pose(float s)
    {
        float halfW = sr.sprite.bounds.size.x * 0.5f;
        float dir = hingeLeft ? -1f : 1f;

        visual.localScale = new Vector3(s, 1f, 1f);
        visual.localPosition = new Vector3(dir * halfW * (1f - s), 0f, 0f);
    }

    IEnumerator Swing()
    {
        float t = 0f;
        while (t < swingTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / swingTime);
            k = 1f - (1f - k) * (1f - k);   // começa rápido e abranda
            Pose(Mathf.Lerp(1f, openWidth, k));
            yield return null;
        }
        Pose(openWidth);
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
