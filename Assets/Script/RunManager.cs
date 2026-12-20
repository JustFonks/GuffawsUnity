using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Controla a "corrida": sala inicial -> 4 salas sorteadas -> boss. Antes do boss podes fazer loop.
// Só existe uma sala de cada vez: a anterior é destruída e a nova é criada a partir do prefab.
[RequireComponent(typeof(GameRefs))]
public class RunManager : MonoBehaviour
{
    public static RunManager Instance;

    [Header("Salas (prefabs)")]
    public GameObject startRoom;
    public GameObject[] puzzleRooms;     // variantes de salas de puzzle (sorteia uma)
    public GameObject[] combatRooms;     // variantes de salas de combate (sorteia uma)
    public GameObject bossRoom;

    [Header("Quantas salas antes do boss")]
    public int puzzleCount = 2;
    public int combatCount = 2;

    [Header("Cena")]
    public CameraFollows cam;
    public CanvasGroup fade;             // ecrã preto para as transições
    public float fadeTime = 0.3f;
    public string menuScene = "Main_Menu";

    public int loop;                     // 0 = primeira volta, 1 = primeiro loop, ...

    // Só se pode usar uma porta quando não há transição nem popup/pausa/inventário abertos
    public bool CanInteract { get { return !busy && player != null && player.canMove; } }

    private Movement player;
    private List<GameObject> rooms = new List<GameObject>();   // as salas sorteadas desta volta
    private int index = -1;              // -1 = sala inicial, 0..N-1 = salas sorteadas, N = boss
    private GameObject current;
    private bool busy;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        player = GetComponent<GameRefs>().player;

        if (fade != null) fade.alpha = 1f;   // começa tudo a preto e abre

        BuildRun();
        StartCoroutine(Load(startRoom));
    }

    // Sorteia a ordem das salas: ex. puzzle, combate, combate, puzzle
    void BuildRun()
    {
        List<bool> isPuzzle = new List<bool>();
        for (int i = 0; i < puzzleCount; i++) isPuzzle.Add(true);
        for (int i = 0; i < combatCount; i++) isPuzzle.Add(false);
        Shuffle(isPuzzle);

        rooms.Clear();
        foreach (bool p in isPuzzle)
        {
            GameObject[] pool = p ? puzzleRooms : combatRooms;
            if (pool == null || pool.Length == 0) pool = p ? combatRooms : puzzleRooms;   // se faltar um tipo, usa o outro
            if (pool == null || pool.Length == 0) continue;

            rooms.Add(pool[Random.Range(0, pool.Length)]);
        }
    }

    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    // Chamado pela Door quando o jogador carrega em E numa porta aberta
    public void UseDoor(DoorType type)
    {
        if (busy) return;
        busy = true;

        if (type == DoorType.Loop) StartCoroutine(DoLoop());
        else if (type == DoorType.Finish) StartCoroutine(DoFinish());
        else StartCoroutine(DoNext());
    }

    IEnumerator DoNext()
    {
        index++;

        if (index < rooms.Count) yield return StartCoroutine(Load(rooms[index]));
        else if (bossRoom != null) yield return StartCoroutine(Load(bossRoom));
        else yield return StartCoroutine(DoFinish());
    }

    // Volta ao início com as salas sorteadas outra vez e inimigos mais fortes
    IEnumerator DoLoop()
    {
        loop++;
        index = -1;
        BuildRun();

        yield return StartCoroutine(Load(startRoom));

        if (Notificacao.Instance != null)
            Notificacao.Instance.Mostrar("LOOP " + loop + " - INIMIGOS MAIS FORTES", new Color(0.7f, 0.3f, 1f));
    }

    IEnumerator DoFinish()
    {
        busy = true;
        player.canMove = false;

        if (Notificacao.Instance != null)
            Notificacao.Instance.Mostrar("FIM DA DEMO - OBRIGADO POR JOGAR!", Color.white);

        yield return new WaitForSecondsRealtime(2.5f);
        yield return StartCoroutine(Fade(1f));

        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }

    // Destroi a sala atual, cria a nova, põe lá o jogador e a câmara
    IEnumerator Load(GameObject prefab)
    {
        busy = true;
        player.canMove = false;

        yield return StartCoroutine(Fade(1f));

        if (current != null)
        {
            current.SetActive(false);
            Destroy(current);
        }

        current = Instantiate(prefab, Vector3.zero, Quaternion.identity);

        RoomInfo info = current.GetComponent<RoomInfo>();
        Vector3 spawn = Vector3.zero;

        if (info == null)
        {
            Debug.LogError("[RUN] O prefab " + prefab.name + " não tem o script RoomInfo na raiz!");
        }
        else
        {
            bool lastBeforeBoss = (index == rooms.Count - 1);
            info.Begin(loop, lastBeforeBoss);

            if (info.playerSpawn != null) spawn = info.playerSpawn.position;
            else Debug.LogError("[RUN] " + prefab.name + ": falta o Player Spawn no RoomInfo!");

            if (info.bounds != null) cam.roomBounds = info.bounds;
            else Debug.LogError("[RUN] " + prefab.name + ": falta o Bounds no RoomInfo!");
        }

        player.transform.position = spawn;
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;

        yield return null;   // espera um frame para a sala arrancar

        ShowRoomName();
        yield return StartCoroutine(Fade(0f));

        player.canMove = true;
        busy = false;
    }

    void ShowRoomName()
    {
        if (Notificacao.Instance == null || index < 0) return;

        if (index >= rooms.Count) Notificacao.Instance.Mostrar("BOSS", Color.red);
        else Notificacao.Instance.Mostrar("SALA " + (index + 1) + " / " + rooms.Count, Color.white);
    }

    // Usa tempo "real" porque pode haver timeScale = 0 (pausa)
    IEnumerator Fade(float target)
    {
        if (fade == null) yield break;

        float start = fade.alpha;
        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            fade.alpha = Mathf.Lerp(start, target, t / fadeTime);
            yield return null;
        }
        fade.alpha = target;
    }
}
