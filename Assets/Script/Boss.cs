using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// O Guffaw. Herda do Enemy (vida, direção, loops) mas decide sozinho o que fazer:
// golpe de perto, investida, salto com ondas de choque e (fase 2) invocar Sackers.
// Todos os ataques avisam antes (pisca) e todos podem levar parry.
public class Boss : Enemy
{
    [Header("Geral")]
    public string bossName = "GUFFAW";
    public float introTime = 2f;          // parado no início, enquanto a barra aparece
    public float attackPause = 1.2f;      // pausa entre ataques
    [Range(0.1f, 0.9f)] public float phase2At = 0.5f;   // fase 2 quando a vida chega a esta fração
    public float phase2Speed = 1.3f;      // multiplicador de velocidade na fase 2
    public float phase2PauseMult = 0.6f;  // pausas mais curtas na fase 2
    public float parryStun = 2f;          // atordoado se levar parry (fica vulnerável)

    [Header("Golpe de perto")]
    public float slamReach = 1.5f;        // alcance além da largura do corpo
    public float slamWindup = 0.7f;
    public float slamRecovery = 0.7f;
    public float slamLungeDistance = 3.5f;  // quanto avança no golpe (em unidades)
    public float slamLungeTime = 0.15f;     // duração do avanço
    public float slamStrikeHold = 0.35f;    // tempo que o frame do golpe (língua esticada) fica visível
    public Color slamColor = new Color(1f, 0.9f, 0.2f);   // cor do aviso (sem sprites)
    public Sprite[] slamFrames;             // opcional, 4 frames: preparação 1, preparação 2, golpe, recuperação

    [Header("Morte")]
    public Sprite[] deathFrames;          // opcional: o derretimento, por ordem (sem sprites ele achata-se e desaparece)
    public float deathFps = 6f;           // velocidade dos frames
    public float deathHold = 1f;          // quanto tempo o último frame (o charco) fica parado
    public float deathFade = 1.5f;        // tempo a desaparecer no fim
    public float deathShake = 0.3f;       // tremor de câmara quando morre

    [Header("Investida")]
    public float chargeWindup = 1.2f;
    public float chargeSpeed = 14f;
    public float chargeStun = 1.6f;       // fica vulnerável depois de bater na parede
    public float clearHeight = 1.2f;      // se os teus pés estiverem acima disto (saltaste), não levas dano
    public Color chargeColor = new Color(1f, 0.25f, 0.2f);

    [Header("Sprites da investida")]
    public Sprite[] foldFrames;           // dobra-se numa bola, salta e aterra (windup)
    public Sprite[] rollFrames;           // a bola a rodar (em ciclo)
    public Sprite[] unfoldFrames;         // desdobra-se depois de bater
    public float rollFps = 8f;            // velocidade da rotação (sobe se parecer que patina)
    public float unfoldTime = 0.5f;

    [Header("Sprites de andar")]
    public Sprite[] walkFrames;       // ciclo a andar
    public float walkFps = 9f;

    [Header("Salto")]
    public float leapWindup = 0.6f;
    public float leapTime = 1.1f;         // tempo no ar
    public float maxLeapSpeed = 14f;
    public float leapRecovery = 0.8f;
    public float shockSpeed = 8f;         // velocidade das ondas de choque no chão
    public float shockScale = 0.7f;
    public Sprite shockSprite;            // vazio = bola amarela simples
    public Color leapColor = new Color(0.4f, 1f, 0.5f);

    [Header("Invocar (só na fase 2)")]
    public Enemy minionPrefab;            // arrasta aqui o prefab do Sacker
    public int maxMinions = 2;
    public float summonTime = 1.2f;
    public Color summonColor = new Color(0.8f, 0.4f, 1f);

    public Color stunColor = new Color(0.5f, 0.7f, 1f);

    private enum Move { Slam, Charge, Leap, Summon }

    private Health health;
    private Collider2D col;
    private Collider2D[] playerCols;
    private RoomInfo room;
    private bool phase2;
    private bool dying;
    private float nextAction;
    private float stuckTimer, lastX;
    private float proximoPasso;
    private Move lastMove = Move.Summon;
    private Sprite standSprite;               // o sprite normal, para voltar a ele
    private readonly List<Enemy> minions = new List<Enemy>();

    // barra de vida grande
    private GameObject barCanvas;
    private CanvasGroup barGroup;
    private RectTransform barFill, barTrail;
    private float trail = 1f;
    private TextMeshProUGUI warnLabel;          // "SALTA!"
    private static Sprite whiteSprite;
    private readonly List<GameObject> strips = new List<GameObject>();   // faixas de aviso ativas

    private float Reach { get { return col.bounds.extents.x + slamReach; } }
    private float Speed { get { return chaseSpeed * (phase2 ? phase2Speed : 1f); } }

    protected override void Start()
    {
        base.Start();
        health = GetComponent<Health>();
        col = GetComponent<Collider2D>();
        playerCols = player.GetComponents<Collider2D>();
        room = GetComponentInParent<RoomInfo>();
        standSprite = sr.sprite;
        lastX = transform.position.x;

        BuildBar();
        StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        attacking = true;   // parado durante a apresentação
        Sons.Tocar("guffaw_riso");
        for (float t = 0f; t < introTime; t += Time.deltaTime)
        {
            barGroup.alpha = Mathf.Clamp01(t / (introTime * 0.5f));
            yield return null;
        }
        barGroup.alpha = 1f;
        nextAction = Time.time + 0.5f;
        attacking = false;
    }

    // ---------- Decisão ----------

    protected override void Update()
    {
        if (attacking || player == null) return;

        if (!phase2 && health.Current <= health.Max * phase2At)
        {
            StartCoroutine(Enrage());
            return;
        }

        float dist = Mathf.Abs(player.position.x - transform.position.x);
        float toPlayer = DirectionToPlayer();
        Face(toPlayer);

        bool close = dist <= Reach;
        SetState(close ? "PERTO" : "PERSEGUIR", dist);
        rb.linearVelocity = new Vector2(close ? 0f : toPlayer * Speed, rb.linearVelocity.y);
        if (!close && Time.time >= proximoPasso) { Sons.Tocar("guffaw_passo"); proximoPasso = Time.time + (phase2 ? 0.38f : 0.52f); }

        if (walkFrames != null && walkFrames.Length > 0)
        {
            sr.sprite = close ? standSprite
                : walkFrames[(int)(Time.time * walkFps) % walkFrames.Length];
        }

        // Anti-preso: se anda a tentar chegar ao jogador e não sai do sítio, salta por cima
        stuckTimer += Time.deltaTime;
        if (stuckTimer >= 1f)
        {
            stuckTimer = 0f;
            bool stuck = !close && Mathf.Abs(transform.position.x - lastX) < 0.3f;
            lastX = transform.position.x;
            if (stuck) { StartCoroutine(Run(Move.Leap)); return; }
        }

        if (Time.time >= nextAction) StartCoroutine(Run(Choose(close)));
    }

    // Sorteia o próximo ataque (com pesos) e evita repetir o último
    Move Choose(bool close)
    {
        bool nearWall = NearWall();
        float slam = close && !nearWall ? 4f : 0f;
        float charge = close ? 1f : 3f;
        float leap = close ? 1f : 2f;
        if (nearWall) { charge = 3f; leap = 3f; }   // sai da parede em vez de ficar preso nela
        float summon = (phase2 && minionPrefab != null && AliveMinions() < maxMinions) ? 2f : 0f;

        float[] w = { slam, charge, leap, summon };
        if (TotalWeight(w) > w[(int)lastMove]) w[(int)lastMove] *= 0.2f;   // quase nunca repete o ataque anterior

        float roll = Random.value * TotalWeight(w);
        for (int i = 0; i < w.Length; i++)
        {
            roll -= w[i];
            if (roll <= 0f && w[i] > 0f) return (Move)i;
        }
        return Move.Charge;
    }

    float TotalWeight(float[] w)
    {
        float s = 0f;
        foreach (float f in w) s += f;
        return s;
    }

    // Corre um ataque do princípio ao fim e depois volta a perseguir
    IEnumerator Run(Move move)
    {
        attacking = true;
        lastMove = move;

        if (move == Move.Slam) yield return StartCoroutine(Slam());
        else if (move == Move.Charge) yield return StartCoroutine(Charge());
        else if (move == Move.Leap) yield return StartCoroutine(Leap());
        else yield return StartCoroutine(Summon());

        sr.color = baseColor;
        if (standSprite != null) sr.sprite = standSprite;
        SetPassThrough(false);
        stuckTimer = 0f;
        lastX = transform.position.x;
        nextAction = Time.time + attackPause * (phase2 ? phase2PauseMult : 1f);
        attacking = false;
    }

    // ---------- Ataques ----------

    IEnumerator Slam()
    {
        bool frames = slamFrames != null && slamFrames.Length >= 4;

        if (frames)
        {
            // preparação com sprites: 1.º frame na primeira metade, 2.º na segunda
            for (float t = 0f; t < slamWindup; t += Time.deltaTime)
            {
                Face(DirectionToPlayer());
                sr.sprite = slamFrames[t < slamWindup * 0.5f ? 0 : 1];
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                yield return null;
            }
        }
        else
        {
            yield return StartCoroutine(Telegraph(slamWindup, slamColor, true));
        }

        float d = DirectionToPlayer();
        rb.linearVelocity = new Vector2(d * slamLungeDistance / slamLungeTime, rb.linearVelocity.y);
        if (frames) sr.sprite = slamFrames[2];

        Sons.Tocar("guffaw_golpe");
        bool parried = false;
        if (Mathf.Abs(player.position.x - transform.position.x) <= Reach * 1.1f) parried = HitPlayer();
        CameraFollows.Shake(0.25f, 0.2f);

        yield return new WaitForSeconds(slamLungeTime);
        Stop();
        if (frames && slamStrikeHold > slamLungeTime) yield return new WaitForSeconds(slamStrikeHold - slamLungeTime);
        if (frames) sr.sprite = slamFrames[3];
        yield return StartCoroutine(Recover(parried ? parryStun : slamRecovery, parried));
    }

    IEnumerator Charge()
    {
        Bounds b = room.bounds.bounds;
        float half = col.bounds.extents.x;

        // Aviso: faixa vermelha no chão com o caminho da investida + "SALTA!"
        SpriteRenderer lane, line;
        MakeLane(out lane, out line);
        SetWarn(true);

        float d = DirectionToPlayer();
        for (float t = 0f; t < chargeWindup; t += Time.deltaTime)
        {
            if (t < chargeWindup - 0.3f) d = DirectionToPlayer();   // nos últimos 0,3 s a direção fica fixa
            Face(d);
            float lim = d > 0f ? b.max.x - half : b.min.x + half;
            UpdateLane(lane, line, lim, t);

            if (foldFrames != null && foldFrames.Length > 0)
                ShowFrame(foldFrames, t / chargeWindup);   // dobra-se, salta e aterra como bola
            else
                sr.color = (Mathf.FloorToInt(t / 0.1f) % 2 == 0) ? chargeColor : baseColor;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            yield return null;
        }
        sr.color = baseColor;

        float limit = d > 0f ? b.max.x - half : b.min.x + half;

        Sons.Tocar("guffaw_investida");
        SetPassThrough(true);   // atravessa o jogador: se saltares, não levas dano
        bool hit = false, parried = false;

        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            float x = transform.position.x;
            if (d > 0f ? x >= limit : x <= limit) break;                    // chegou à parede
            if (t > 0.3f && Mathf.Abs(rb.linearVelocity.x) < 0.5f) break;   // bateu em algo

            rb.linearVelocity = new Vector2(d * chargeSpeed, rb.linearVelocity.y);
            UpdateLane(lane, line, limit, 0.1f);
            if (rollFrames != null && rollFrames.Length > 0)
                sr.sprite = rollFrames[Mathf.FloorToInt(t * rollFps) % rollFrames.Length];   // a bola roda

            if (!hit && Overlap(col.bounds, playerCols[0].bounds)
                && playerCols[0].bounds.min.y < col.bounds.min.y + clearHeight)
            {
                hit = true;
                parried = HitPlayer();
            }
            yield return null;
        }

        Stop();
        SetPassThrough(false);
        SetWarn(false);
        if (lane != null) Destroy(lane.gameObject);
        if (line != null) Destroy(line.gameObject);
        CameraFollows.Shake(0.5f, 0.35f);

        // Bateu na parede: desdobra-se e fica tonto (vulnerável)
        if (unfoldFrames != null && unfoldFrames.Length > 0)
        {
            for (float u = 0f; u < unfoldTime; u += Time.deltaTime)
            {
                ShowFrame(unfoldFrames, u / unfoldTime);
                yield return null;
            }
            sr.sprite = standSprite;
        }
        yield return StartCoroutine(Recover(parried ? parryStun : chargeStun, true));
    }

    IEnumerator Leap()
    {
        yield return StartCoroutine(Telegraph(leapWindup, leapColor, true));

        // Calcula um salto que cai em cima de onde o jogador está agora
        Bounds b = room.bounds.bounds;
        float half = col.bounds.extents.x;
        float targetX = Mathf.Clamp(player.position.x, b.min.x + half, b.max.x - half);
        float g = Mathf.Abs(Physics2D.gravity.y * rb.gravityScale);
        float vx = Mathf.Clamp((targetX - transform.position.x) / leapTime, -maxLeapSpeed, maxLeapSpeed);

        SetPassThrough(true);
        rb.linearVelocity = new Vector2(vx, g * leapTime * 0.5f);

        yield return new WaitForSeconds(leapTime * 0.9f);
        for (float t = 0f; t < 1.5f && Mathf.Abs(rb.linearVelocity.y) > 0.1f; t += Time.deltaTime)
            yield return null;

        // Aterrou
        Stop();
        Sons.Tocar("guffaw_aterra");
        CameraFollows.Shake(0.6f, 0.4f);

        bool parried = false;
        bool grounded = playerCols[0].bounds.min.y < col.bounds.min.y + clearHeight;
        if (grounded && Mathf.Abs(player.position.x - transform.position.x) <= half) parried = HitPlayer();

        SetPassThrough(false);
        Shockwave();
        if (phase2)
        {
            yield return new WaitForSeconds(0.45f);
            Shockwave();   // segunda onda: o jogador tem de saltar duas vezes
        }

        yield return StartCoroutine(Recover(parried ? parryStun : leapRecovery, true));
    }

    IEnumerator Summon()
    {
        Sons.Tocar("guffaw_riso");
        yield return StartCoroutine(Telegraph(summonTime, summonColor, false));

        Bounds b = room.bounds.bounds;
        float y = room.playerSpawn != null ? room.playerSpawn.position.y + 6f : transform.position.y + 6f;
        int toSpawn = maxMinions - AliveMinions();

        for (int i = 0; i < toSpawn; i++)
        {
            float x = MinionX(b);
            Enemy e = Instantiate(minionPrefab, new Vector3(x, y, transform.position.z), Quaternion.identity, transform.parent);

            // mesmos reforços dos loops que o resto dos inimigos
            int loop = RunManager.Instance != null ? RunManager.Instance.loop : 0;
            if (loop > 0)
            {
                e.damage += loop / 2;
                Health h = e.GetComponent<Health>();
                if (h != null) h.ScaleMaxHealth(1f + 0.5f * loop);
            }
            minions.Add(e);
        }

        yield return StartCoroutine(Recover(0.6f, false));
    }

    IEnumerator Enrage()
    {
        attacking = true;
        phase2 = true;
        Sons.Tocar("guffaw_riso");
        Stop();
        if (Notificacao.Instance != null) Notificacao.Instance.Mostrar(bossName + " ENFURECEU-SE", new Color(1f, 0.25f, 0.25f));
        CameraFollows.Shake(0.4f, 0.8f);

        yield return StartCoroutine(Telegraph(1.2f, chargeColor, false));

        nextAction = Time.time + 0.5f;
        attacking = false;
    }

    // ---------- Ferramentas ----------

    // Pisca na cor c durante 'time' segundos (o aviso do ataque)
    IEnumerator Telegraph(float time, Color c, bool trackPlayer)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            if (trackPlayer) Face(DirectionToPlayer());
            sr.color = (Mathf.FloorToInt(t / 0.1f) % 2 == 0) ? c : baseColor;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            yield return null;
        }
        sr.color = baseColor;
    }

    // Mostra o frame correspondente a um progresso de 0 a 1
    void ShowFrame(Sprite[] frames, float progress)
    {
        int i = Mathf.Clamp(Mathf.FloorToInt(progress * frames.Length), 0, frames.Length - 1);
        sr.sprite = frames[i];
    }

    // Parado depois do ataque: é a tua janela para bater
    IEnumerator Recover(float time, bool tinted)
    {
        Stop();
        sr.color = tinted ? stunColor : baseColor;
        yield return new WaitForSeconds(time);
        sr.color = baseColor;
    }

    void Stop()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    // Dá dano ao jogador. Devolve true se ele fez parry (a vida não mudou).
    bool HitPlayer()
    {
        Health h = player.GetComponent<Health>();
        h.TakeDamage(damage, bossName);
        return h.Parried;
    }

    // Enquanto salta ou investe, o boss atravessa o jogador (assim podes saltar "por dentro")
    void SetPassThrough(bool on)
    {
        foreach (Collider2D c in playerCols)
            if (c != null) Physics2D.IgnoreCollision(col, c, on);
    }

    // Duas ondas de choque rasteiras, uma para cada lado. Salta por cima ou faz parry.
    void Shockwave()
    {
        Bounds b = col.bounds;
        float radius = 0.5f * shockScale;
        float y = b.min.y + radius + 0.05f;

        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 pos = new Vector3(transform.position.x + side * (b.extents.x + 0.3f), y, transform.position.z);
            Projectile.Spawn(shockSprite, sr.sharedMaterial, pos, new Vector2(side * shockSpeed, 0f),
                             damage, bossName, shockScale, 0f, transform.parent);
        }
    }

    // Cria a faixa de aviso: zona vermelha até à altura que tens de saltar + linha branca no topo
    void MakeLane(out SpriteRenderer lane, out SpriteRenderer line)
    {
        if (whiteSprite == null)
        {
            Texture2D tex = new Texture2D(4, 4);
            Color[] px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);   // 1 unidade
        }

        lane = NewStrip("AvisoInvestida", 4);
        line = NewStrip("AvisoLinha", 5);
    }

    SpriteRenderer NewStrip(string n, int order)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(transform.parent, true);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = whiteSprite;
        r.sortingOrder = order;
        strips.Add(go);
        return r;
    }

    // Posiciona a faixa entre o boss e a parede de destino
    void UpdateLane(SpriteRenderer lane, SpriteRenderer line, float limitX, float t)
    {
        if (lane == null) return;

        float footY = col.bounds.min.y;
        float x0 = transform.position.x;
        float width = Mathf.Max(0.1f, Mathf.Abs(limitX - x0));
        float cx = (x0 + limitX) * 0.5f;
        float pulse = 0.25f + 0.2f * Mathf.Abs(Mathf.Sin(t * 12f));

        lane.transform.position = new Vector3(cx, footY + clearHeight * 0.5f, transform.position.z);
        lane.transform.localScale = new Vector3(width, clearHeight, 1f);
        lane.color = new Color(1f, 0.1f, 0.1f, pulse);

        line.transform.position = new Vector3(cx, footY + clearHeight, transform.position.z);
        line.transform.localScale = new Vector3(width, 0.12f, 1f);
        line.color = new Color(1f, 1f, 1f, 0.9f);
    }

    void SetWarn(bool on)
    {
        if (warnLabel != null) warnLabel.gameObject.SetActive(on);
    }

    bool NearWall()
    {
        Bounds b = room.bounds.bounds;
        float half = col.bounds.extents.x;
        return transform.position.x - half < b.min.x + 1.5f || transform.position.x + half > b.max.x - 1.5f;
    }

    static bool Overlap(Bounds a, Bounds b)
    {
        return a.min.x < b.max.x && a.max.x > b.min.x && a.min.y < b.max.y && a.max.y > b.min.y;
    }

    int AliveMinions()
    {
        minions.RemoveAll(m => m == null);
        return minions.Count;
    }

    // X para um Sacker: longe do jogador e fora das portas
    float MinionX(Bounds b)
    {
        float x = b.center.x;
        for (int i = 0; i < 12; i++)
        {
            x = Random.Range(b.min.x + 2f, b.max.x - 2f);
            if (Mathf.Abs(x - player.position.x) < 6f) continue;
            if (!OnDoor(x)) return x;
        }
        return x;
    }

    bool OnDoor(float x)
    {
        foreach (Door door in room.GetComponentsInChildren<Door>())
        {
            SpriteRenderer dsr = door.GetComponent<SpriteRenderer>();
            if (dsr == null) continue;
            if (x > dsr.bounds.min.x - 2f && x < dsr.bounds.max.x + 2f) return true;
        }
        return false;
    }

    // ---------- Barra de vida grande (topo do ecrã) ----------

    void BuildBar()
    {
        Canvas canvas = UIKit.MakeCanvas("BossBar", 0, null, false);
        barCanvas = canvas.gameObject;
        barGroup = barCanvas.AddComponent<CanvasGroup>();
        barGroup.alpha = 0f;

        Vector2 top = new Vector2(0.5f, 1f);

        TextMeshProUGUI label = UIKit.Label(canvas.transform, bossName, 40f, new Color(0.9f, 0.8f, 1f), TextAlignmentOptions.Center, true);
        UIKit.Place(label.rectTransform, top, top, new Vector2(0f, -25f), new Vector2(900f, 50f));

        warnLabel = UIKit.Label(canvas.transform, "!! SALTA !!", 72f, new Color(1f, 0.2f, 0.2f), TextAlignmentOptions.Center, true);
        UIKit.Place(warnLabel.rectTransform, top, top, new Vector2(0f, -150f), new Vector2(900f, 90f));
        warnLabel.gameObject.SetActive(false);

        Image frame = UIKit.Img("Moldura", canvas.transform, new Color(0.95f, 0.75f, 0.2f));
        UIKit.Place(frame.rectTransform, top, top, new Vector2(0f, -78f), new Vector2(1012f, 38f));

        Image back = UIKit.Img("Fundo", frame.transform, new Color(0.08f, 0.02f, 0.1f));
        UIKit.Stretch(back.rectTransform, 4f);

        Image trailImg = UIKit.Img("Rasto", back.transform, new Color(1f, 1f, 1f, 0.85f));
        barTrail = trailImg.rectTransform;
        Image fillImg = UIKit.Img("Vida", back.transform, new Color(0.65f, 0.1f, 0.7f));
        barFill = fillImg.rectTransform;

        // marca da fase 2
        Image mark = UIKit.Img("Fase2", back.transform, new Color(1f, 1f, 1f, 0.9f));
        RectTransform mr = mark.rectTransform;
        mr.anchorMin = new Vector2(phase2At, 0f);
        mr.anchorMax = new Vector2(phase2At, 1f);
        mr.sizeDelta = new Vector2(3f, 0f);

        SetBar(barFill, 1f);
        SetBar(barTrail, 1f);
    }

    static void SetBar(RectTransform rt, float ratio)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void LateUpdate()
    {
        if (barGroup == null || health == null) return;

        float ratio = Mathf.Clamp01(health.Current / (float)health.Max);
        SetBar(barFill, ratio);

        // o rasto branco desce devagar até à vida real
        trail = Mathf.MoveTowards(trail, ratio, 0.4f * Time.unscaledDeltaTime);
        if (trail < ratio) trail = ratio;
        SetBar(barTrail, trail);

        // o texto SALTA! pisca
        if (warnLabel != null && warnLabel.gameObject.activeSelf)
            warnLabel.alpha = Mathf.FloorToInt(Time.time * 8f) % 2 == 0 ? 1f : 0.35f;

        // esconde a barra se o jogador morreu
        Health playerHealth = player != null ? player.GetComponent<Health>() : null;
        if (playerHealth != null && playerHealth.Current <= 0) barGroup.alpha = 0f;
    }

    // ---------- Morte ----------

    // Chamado pelo Health quando a vida chega a 0 (em vez de destruir logo o boss).
    public void BeginDeath()
    {
        if (dying) return;
        dying = true;
        Sons.Tocar("guffaw_morte");

        StopAllCoroutines();
        attacking = true;                 // o Update deixa de decidir ataques
        Stop();
        SetWarn(false);
        SetPassThrough(true);             // o jogador passa por ele e deixa de levar dano de contacto
        foreach (GameObject g in strips)
            if (g != null) Destroy(g);
        strips.Clear();
        foreach (Enemy m in minions)
            if (m != null) Destroy(m.gameObject);
        minions.Clear();

        StartCoroutine(FadeBar());
        StartCoroutine(DeathRoutine());
    }

    IEnumerator FadeBar()
    {
        if (barGroup == null) yield break;
        float start = barGroup.alpha;
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            barGroup.alpha = start * (1f - t);
            yield return null;
        }
        barGroup.alpha = 0f;
    }

    IEnumerator DeathRoutine()
    {
        CameraFollows.Shake(deathShake, 0.6f);
        if (Notificacao.Instance != null)
            Notificacao.Instance.Mostrar(bossName + " DERROTADO", new Color(1f, 0.85f, 0.2f));
        sr.color = baseColor;

        // se morreu no ar, espera até pousar
        yield return new WaitForSeconds(0.15f);
        for (float w = 0f; w < 1.5f && Mathf.Abs(rb.linearVelocity.y) > 0.1f; w += Time.deltaTime)
            yield return null;
        rb.linearVelocity = Vector2.zero;
        rb.constraints = RigidbodyConstraints2D.FreezeAll;

        if (deathFrames != null && deathFrames.Length > 0)
        {
            float step = 1f / Mathf.Max(1f, deathFps);
            foreach (Sprite f in deathFrames)
            {
                sr.sprite = f;
                yield return new WaitForSeconds(step);
            }
            yield return new WaitForSeconds(deathHold);
        }
        else
        {
            // sem sprites: achata-se contra o chão
            Vector3 s = transform.localScale;
            float d = 2.5f;
            for (float t = 0f; t < d; t += Time.deltaTime)
            {
                float k = t / d;
                transform.localScale = new Vector3(s.x * (1f + 0.3f * k), s.y * (1f - 0.85f * k), s.z);
                yield return null;
            }
        }

        Color c = sr.color;
        for (float t = 0f; t < deathFade; t += Time.deltaTime)
        {
            sr.color = new Color(c.r, c.g, c.b, 1f - t / deathFade);
            yield return null;
        }

        Destroy(gameObject);              // o CombatRoom vê que já não há inimigos e abre a porta
    }

    void OnDestroy()
    {
        if (barCanvas != null) Destroy(barCanvas);
        foreach (GameObject g in strips)
            if (g != null) Destroy(g);
        foreach (Enemy m in minions)
            if (m != null) Destroy(m.gameObject);
    }
}

#if UNITY_EDITOR
// Esconde no Inspector os campos do Enemy que o Guffaw não usa (ou que passaram para "Golpe de perto").
// Os campos continuam a existir no Enemy: só deixam de aparecer aqui.
[UnityEditor.CustomEditor(typeof(Boss))]
public class BossEditor : UnityEditor.Editor
{
    static readonly string[] hidden =
    {
        "patrolSpeed", "patrolDistance", "detectRange",
        "attackRange", "attackCooldown", "windupTime",
        "lungeTime", "lungeDistance", "attackColor"
    };

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, hidden);
        serializedObject.ApplyModifiedProperties();
    }
}
#endif
