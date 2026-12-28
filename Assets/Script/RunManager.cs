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
    public AudioSource musicaSalas;      // música contínua das salas (não toca no início nem no boss)

    public int loop;                     // 0 = primeira volta, 1 = primeiro loop, ...

    // Só se pode usar uma porta quando não há transição nem popup/pausa/inventário abertos
    public bool CanInteract { get { return !busy && !ended && player != null && player.canMove; } }

    private Movement player;
    private List<GameObject> rooms = new List<GameObject>();   // as salas sorteadas desta volta
    private List<GameObject> puzzleDeck = new List<GameObject>();   // baralho sem repetição
    private List<GameObject> combatDeck = new List<GameObject>();
    private int index = -1;              // -1 = sala inicial, 0..N-1 = salas sorteadas, N = boss
    private GameObject current;
    private bool busy;
    public float deathAnimTime = 1.4f;   // segundos até aparecer o ecrã de morte (tempo da animação + uma pausa)
    private bool ended;                  // a run acabou (morte ou vitória)
    private EndScreen endScreen;
    private GiftScreen giftScreen;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        player = GetComponent<GameRefs>().player;

        RunStats.Reset();
        GuffawGifts.Current = GuffawGifts.None;   // cada run começa sem Gift
        Time.timeScale = 1f;

        // O HUD e o ecrã final são criados por código, não precisas de os montar no editor
        if (GetComponent<GameHUD>() == null) gameObject.AddComponent<GameHUD>();
        endScreen = GetComponent<EndScreen>();
        if (endScreen == null) endScreen = gameObject.AddComponent<EndScreen>();

        giftScreen = GetComponent<GiftScreen>();
        if (giftScreen == null) giftScreen = gameObject.AddComponent<GiftScreen>();

        if (fade != null) fade.alpha = 1f;   // começa tudo a preto e abre

        BuildRun();
        StartCoroutine(Load(startRoom));
    }

    private float stuckTimer;

    void Update()
    {
        if (!ended) RunStats.time += Time.deltaTime;   // tempo "de jogo": a pausa não conta

        CheckStuck();
    }

    // Rede de segurança: se o jogador está bloqueado mas não há nada aberto que o justifique
    // (popup, inventário, pausa, transição), desbloqueia-o e deixa um aviso no Player.log.
    void CheckStuck()
    {
        if (ended || busy || player == null) { stuckTimer = 0f; return; }

        bool legitimate = player.canMove
            || Time.timeScale == 0f
            || InventoryUI.IsOpen
            || PopupOpen(GameRefs.Instance.cluePopup)
            || PopupOpen(GameRefs.Instance.safePopup);

        if (legitimate) { stuckTimer = 0f; return; }

        stuckTimer += Time.unscaledDeltaTime;
        if (stuckTimer > 0.5f)
        {
            Debug.LogWarning("[RUN] canMove estava preso a false sem nada aberto - desbloqueado. Sala: " + RoomLabel + ", loop " + loop);
            player.canMove = true;
            stuckTimer = 0f;
        }
    }

    bool PopupOpen(GameObject popup)
    {
        return popup != null && popup.activeSelf;
    }

    // Texto para o HUD: INÍCIO, SALA 2 / 4 ou BOSS
    public string RoomLabel
    {
        get
        {
            if (index < 0) return "INÍCIO";
            if (index >= rooms.Count) return "BOSS";
            return "SALA " + (index + 1) + " / " + rooms.Count;
        }
    }

    // Sorteia a ordem das salas sem repetir dentro do mesmo loop nem até esgotar o baralho entre loops
    void BuildRun()
    {
        List<bool> isPuzzle = new List<bool>();
        for (int i = 0; i < puzzleCount; i++) isPuzzle.Add(true);
        for (int i = 0; i < combatCount; i++) isPuzzle.Add(false);
        Shuffle(isPuzzle);

        rooms.Clear();
        GameObject lastPuzzle = null;
        GameObject lastCombat = null;

        foreach (bool p in isPuzzle)
        {
            GameObject pick = p
                ? DrawFromDeck(puzzleRooms, puzzleDeck, ref lastPuzzle)
                : DrawFromDeck(combatRooms, combatDeck, ref lastCombat);

            // Fallback se faltar um dos tipos
            if (pick == null)
                pick = p
                    ? DrawFromDeck(combatRooms, combatDeck, ref lastCombat)
                    : DrawFromDeck(puzzleRooms, puzzleDeck, ref lastPuzzle);

            if (pick != null) rooms.Add(pick);
        }
    }

    GameObject DrawFromDeck(GameObject[] pool, List<GameObject> deck, ref GameObject lastPicked)
    {
        if (pool == null || pool.Length == 0) return null;

        if (deck.Count == 0)
        {
            // Evita duplicados caso o mesmo prefab esteja listado duas vezes no Inspector
            foreach (GameObject r in pool)
                if (r != null && !deck.Contains(r)) deck.Add(r);

            if (deck.Count == 0) return null;

            Shuffle(deck);

            // Ao reencher o baralho, evita repetir imediatamente a última sala sorteada
            if (deck.Count > 1 && deck[0] == lastPicked)
            {
                int swap = Random.Range(1, deck.Count);
                GameObject tmp = deck[0];
                deck[0] = deck[swap];
                deck[swap] = tmp;
            }
        }

        GameObject chosen = deck[0];
        deck.RemoveAt(0);
        lastPicked = chosen;
        return chosen;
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

        if (type == DoorType.Loop)
        {
            RunStats.roomsCleared++;
            StartCoroutine(DoLoop());
        }
        else if (type == DoorType.Finish) StartCoroutine(DoFinish());
        else
        {
            if (index >= 0) RunStats.roomsCleared++;   // sair da sala inicial não conta
            StartCoroutine(DoNext());
        }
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
        LogbookAviso.RegistarLoop(loop);
        index = -1;
        BuildRun();

        // Escolha do Guffaw's Gift antes de voltar ao início (jogo parado)
        player.canMove = false;
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        Time.timeScale = 0f;
        yield return StartCoroutine(giftScreen.Choose());
        player.GetComponent<Health>().RefreshGift();
        Time.timeScale = 1f;

        yield return StartCoroutine(Load(startRoom));

        if (Notificacao.Instance != null)
            Notificacao.Instance.Mostrar("LOOP " + loop + " - INIMIGOS MAIS FORTES", new Color(0.7f, 0.3f, 1f));
    }

    IEnumerator DoFinish()
    {
        busy = true;
        ended = true;
        player.canMove = false;
        RunStats.roomsCleared++;

        yield return new WaitForSecondsRealtime(0.4f);
        ShowEnd(true, "");
    }

    // Chamado pelo Health quando o jogador morre
    public void PlayerDied(string killer)
    {
        if (ended) return;
        ended = true;
        busy = true;

        StopAllCoroutines();
        player.canMove = false;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        PlayDeathAnimation();
        StartCoroutine(DeathSequence(killer));
    }

    // Toca a animação de morte do jogador (o Animator precisa de um Trigger chamado "Die")
    void PlayDeathAnimation()
    {
        Animator anim = player.GetComponent<Animator>();
        if (anim == null) return;

        anim.updateMode = AnimatorUpdateMode.UnscaledTime;   // a animação corre à velocidade normal, mesmo com o jogo em câmara lenta

        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.name == "Die")
            {
                anim.SetTrigger("Die");
                return;
            }
        }
        Debug.LogWarning("[RUN] O Animator do jogador não tem o parâmetro Trigger 'Die' (animação de morte).");
    }

    // Câmara lenta enquanto o jogador cai, e depois o ecrã de morte
    IEnumerator DeathSequence(string killer)
    {
        Time.timeScale = 0.25f;
        yield return new WaitForSecondsRealtime(deathAnimTime);
        ShowEnd(false, killer);
    }

    void ShowEnd(bool won, string killer)
    {
        Time.timeScale = 0f;
        if (fade != null) fade.alpha = 0f;

        GameHUD hud = GetComponent<GameHUD>();
        if (hud != null) hud.Hide();

        endScreen.Show(won, loop, RoomLabel, killer);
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

        TrocarMusica(prefab);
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
        Debug.Log("[RUN] " + RoomLabel + " | loop " + loop + " | " + prefab.name);
    }

    // Pausa em vez de parar, para depois continuar no mesmo sítio
    void TrocarMusica(GameObject sala)
    {
        if (musicaSalas == null) return;

        if (sala == startRoom || sala == bossRoom) musicaSalas.Pause();
        else
        {
            musicaSalas.UnPause();
            if (!musicaSalas.isPlaying) musicaSalas.Play();
        }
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
