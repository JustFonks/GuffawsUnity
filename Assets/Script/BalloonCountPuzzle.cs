using System.Collections.Generic;
using UnityEngine;

// Puzzle de contar balões (com somas e subtrações acessíveis por cor + figura).
// Espalha balões pela sala a cada tentativa; o código do cofre é calculado
// a partir das contas mostradas nas 3 pistas.
public class BalloonCountPuzzle : MonoBehaviour
{
    [System.Serializable]
    public class BalloonColorOption
    {
        public string nome = "VERMELHOS";     // nome da cor mostrado na pista (plural)
        public string simbolo = "Estrela";    // figura desenhada no balão (acessibilidade para daltonismo)
        public string corHex = "#9E1B1B";     // tinta escura (legível em papel antigo)
        public Sprite sprite;                 // sprite desta cor/figura de balão
        public int minCount = 1;              // mínimo nesta sala
        public int maxCount = 5;              // máximo nesta sala
    }

    private enum ClueOp { Count, Add, Sub }

    [Header("Referências da sala")]
    public PuzzleRoom puzzleRoom;
    public Interactable[] clues;            // as 3 pistas (Clue1, Clue2, Clue3)

    [Header("Tipos de balão (cor + figura — usados nas contas)")]
    public BalloonColorOption[] codeColors;

    [Header("Balões de distração extra (opcional)")]
    public Sprite[] decoySprites;
    public int minDecoys = 0;
    public int maxDecoys = 2;

    [Header("Contas nas pistas (soma e subtração)")]
    public bool enableEquations = true;
    public int minEquationsLoop0 = 2;       // no loop 0: ex. 1 contagem + 1 soma + 1 subtração
    public bool allEquationsOnLoops = true; // no loop 1+: todas as 3 pistas são contas

    [Header("Posições onde os balões podem aparecer")]
    public Transform[] spawnPoints;
    public float balloonScale = 0.52f;
    public int sortingOrder = 2;

    [Header("Animação de flutuar")]
    public float bobHeight = 0.14f;
    public float bobSpeed = 1.6f;
    public float swayAngle = 5f;

    [Header("Títulos das pistas")]
    public string[] clueTitles = { "Cartaz Rasgado", "Diário no Camarim", "Bilhete no Baú" };

    [Header("Textos das pistas ({ORD}=1.º/2.º/3.º, {EXPR}=conta com cor e figura)")]
    [TextArea(2, 3)]
    public string countTemplate = "Guffaw deixou o código a flutuar pela tenda...\n\n{ORD} dígito:\n{EXPR}";
    [TextArea(2, 3)]
    public string addTemplate = "Junta o que flutua sob as luzes!\n\n{ORD} dígito:\n{EXPR}";
    [TextArea(2, 3)]
    public string subTemplate = "Nem tudo se soma — tira o excesso!\n\n{ORD} dígito:\n{EXPR}";

    private class FloatingBalloon
    {
        public Transform tr;
        public Vector3 basePos;
        public float phase;
        public float speedMult;
    }

    private readonly List<FloatingBalloon> spawned = new List<FloatingBalloon>();

    void Start()
    {
        RoomInfo info = GetComponentInParent<RoomInfo>();
        if (puzzleRoom == null)
        {
            if (info != null) puzzleRoom = info.GetComponentInChildren<PuzzleRoom>();
            else puzzleRoom = GetComponent<PuzzleRoom>();
        }

        if (codeColors == null || codeColors.Length == 0 || spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("[PUZZLE] BalloonCountPuzzle sem cores ou spawnPoints configurados em " + name);
            return;
        }

        SetupPuzzle();
    }

    void SetupPuzzle()
    {
        // Esconde os balões de pré-visualização que estão nos spawnPoints no Editor
        foreach (Transform p in spawnPoints)
        {
            if (p == null) continue;
            SpriteRenderer preview = p.GetComponent<SpriteRenderer>();
            if (preview != null) preview.enabled = false;
        }

        // Limpa balões antigos (caso seja reutilizado)
        foreach (FloatingBalloon b in spawned)
            if (b.tr != null) Destroy(b.tr.gameObject);
        spawned.Clear();

        // 1. Baralha os pontos de spawn disponíveis
        List<Transform> freePoints = new List<Transform>();
        foreach (Transform p in spawnPoints)
            if (p != null) freePoints.Add(p);
        Shuffle(freePoints);

        // 2. Baralha a ordem interna dos tipos de balão
        List<BalloonColorOption> pool = new List<BalloonColorOption>(codeColors);
        Shuffle(pool);

        // 3. Sorteia a quantidade de cada tipo (garantindo espaço para todos nos spawnPoints)
        int[] counts = new int[pool.Count];
        int remaining = freePoints.Count;

        for (int i = 0; i < pool.Count; i++)
        {
            BalloonColorOption opt = pool[i];
            int minForRest = 0;
            for (int j = i + 1; j < pool.Count; j++)
                minForRest += Mathf.Max(1, pool[j].minCount);

            int minC = Mathf.Clamp(opt.minCount, 1, 9);
            int maxC = Mathf.Clamp(opt.maxCount, minC, 9);
            int allowedMax = Mathf.Max(minC, Mathf.Min(maxC, remaining - minForRest));

            counts[i] = Random.Range(minC, allowedMax + 1);
            remaining -= counts[i];
        }

        // Garante que existe pelo menos um par com quantidades diferentes para permitir subtração limpa (resultado 1..9)
        bool hasDiffPair = false;
        for (int i = 0; i < counts.Length && !hasDiffPair; i++)
            for (int j = i + 1; j < counts.Length; j++)
                if (counts[i] != counts[j]) { hasDiffPair = true; break; }

        if (!hasDiffPair && pool.Count >= 2)
        {
            if (remaining > 0 && counts[0] < 9)
            {
                counts[0]++;
                remaining--;
            }
            else if (counts[1] > 1)
            {
                counts[1]--;
                remaining++;
            }
        }

        // 4. Instancia os balões de cada tipo
        int pointIdx = 0;
        string summary = "";
        for (int i = 0; i < pool.Count; i++)
        {
            BalloonColorOption opt = pool[i];
            summary += opt.nome + "(" + opt.simbolo + ")=" + counts[i] + "  ";
            for (int k = 0; k < counts[i] && pointIdx < freePoints.Count; k++)
                SpawnBalloon(opt.sprite, freePoints[pointIdx++].position, "Balloon_" + opt.nome + "_" + (k + 1));
        }

        // 5. Instancia balões extra de distração (se configurados e houver espaço)
        if (decoySprites != null && decoySprites.Length > 0 && remaining > 0 && maxDecoys > 0)
        {
            int decoys = Mathf.Min(Random.Range(minDecoys, maxDecoys + 1), remaining);
            for (int k = 0; k < decoys && pointIdx < freePoints.Count; k++)
            {
                Sprite ds = decoySprites[Random.Range(0, decoySprites.Length)];
                SpawnBalloon(ds, freePoints[pointIdx++].position, "Balloon_Decoy_" + (k + 1));
            }
            summary += "(extras=" + decoys + ")";
        }

        // 6. Gera as pistas (contagem simples, soma e subtração) e calcula o código real
        int clueCount = (clues != null && clues.Length > 0) ? clues.Length : 3;
        List<ClueOp> ops = BuildOpList(clueCount);
        HashSet<string> usedKeys = new HashSet<string>();
        string code = "";
        string eqLog = "";

        for (int i = 0; i < clueCount; i++)
        {
            string title = (clueTitles != null && i < clueTitles.Length) ? clueTitles[i] : ("Pista " + (i + 1));
            string ord = (i + 1) + ".º";

            int digit;
            string body;
            string logPiece;

            if (!TryMakeClue(ops[i], pool, counts, usedKeys, ord, out digit, out body, out logPiece))
            {
                // Fallback seguro: contagem simples
                TryMakeClue(ClueOp.Count, pool, counts, usedKeys, ord, out digit, out body, out logPiece);
            }

            code += digit.ToString();
            eqLog += "[" + (i + 1) + ": " + logPiece + "=" + digit + "] ";

            if (clues != null && i < clues.Length && clues[i] != null)
                clues[i].SetClue(title, body);
        }

        // 7. Define o código no PuzzleRoom e ajusta o limite do input do cofre
        if (puzzleRoom != null)
            puzzleRoom.SetCode(code);

        if (Safe.Current != null && Safe.Current.input != null)
            Safe.Current.input.characterLimit = code.Length;

        Debug.Log("[PUZZLE] Balões: " + summary + " | Pistas: " + eqLog + "| Código: " + code);
    }

    List<ClueOp> BuildOpList(int clueCount)
    {
        List<ClueOp> ops = new List<ClueOp>();
        if (!enableEquations)
        {
            for (int i = 0; i < clueCount; i++) ops.Add(ClueOp.Count);
            return ops;
        }

        int loop = (RunManager.Instance != null) ? RunManager.Instance.loop : 0;
        int eqTarget = (allEquationsOnLoops && loop > 0) ? clueCount : Mathf.Clamp(minEquationsLoop0, 0, clueCount);

        for (int i = 0; i < eqTarget; i++)
            ops.Add(i % 2 == 0 ? ClueOp.Add : ClueOp.Sub);   // garante mistura equilibrada de + e -

        while (ops.Count < clueCount)
            ops.Add(ClueOp.Count);

        Shuffle(ops);
        return ops;
    }

    bool TryMakeClue(
        ClueOp op,
        List<BalloonColorOption> pool,
        int[] counts,
        HashSet<string> usedKeys,
        string ord,
        out int digit,
        out string body,
        out string logPiece)
    {
        digit = 0;
        body = "";
        logPiece = "";

        if (op == ClueOp.Add && pool.Count >= 2)
        {
            List<Vector2Int> candidates = new List<Vector2Int>();
            for (int a = 0; a < pool.Count; a++)
            {
                for (int b = a + 1; b < pool.Count; b++)
                {
                    int sum = counts[a] + counts[b];
                    if (sum >= 1 && sum <= 9 && !usedKeys.Contains("add:" + a + ":" + b))
                        candidates.Add(new Vector2Int(a, b));
                }
            }
            if (candidates.Count > 0)
            {
                Vector2Int pick = candidates[Random.Range(0, candidates.Count)];
                usedKeys.Add("add:" + pick.x + ":" + pick.y);
                int a = (Random.value < 0.5f) ? pick.x : pick.y;
                int b = (a == pick.x) ? pick.y : pick.x;
                digit = counts[a] + counts[b];
                string expr = FormatOption(pool[a]) + "\n<size=140%><b>+</b></size>\n" + FormatOption(pool[b]);
                body = FillTemplate(addTemplate, ord, expr);
                logPiece = pool[a].nome + "+" + pool[b].nome;
                return true;
            }
        }

        if (op == ClueOp.Sub && pool.Count >= 2)
        {
            List<Vector2Int> candidates = new List<Vector2Int>();
            for (int a = 0; a < pool.Count; a++)
            {
                for (int b = 0; b < pool.Count; b++)
                {
                    if (a == b) continue;
                    int diff = counts[a] - counts[b];
                    if (diff >= 1 && diff <= 9 && !usedKeys.Contains("sub:" + a + ":" + b))
                        candidates.Add(new Vector2Int(a, b));
                }
            }
            if (candidates.Count > 0)
            {
                Vector2Int pick = candidates[Random.Range(0, candidates.Count)];
                usedKeys.Add("sub:" + pick.x + ":" + pick.y);
                digit = counts[pick.x] - counts[pick.y];
                string expr = FormatOption(pool[pick.x]) + "\n<size=140%><b>-</b></size>\n" + FormatOption(pool[pick.y]);
                body = FillTemplate(subTemplate, ord, expr);
                logPiece = pool[pick.x].nome + "-" + pool[pick.y].nome;
                return true;
            }
        }

        // Contagem simples
        List<int> singleCandidates = new List<int>();
        for (int i = 0; i < pool.Count; i++)
            if (counts[i] >= 0 && counts[i] <= 9 && !usedKeys.Contains("cnt:" + i))
                singleCandidates.Add(i);

        int idx = (singleCandidates.Count > 0)
            ? singleCandidates[Random.Range(0, singleCandidates.Count)]
            : Random.Range(0, pool.Count);

        usedKeys.Add("cnt:" + idx);
        digit = Mathf.Clamp(counts[idx], 0, 9);
        body = FillTemplate(countTemplate, ord, FormatOption(pool[idx]));
        logPiece = pool[idx].nome;
        return true;
    }

    string FormatOption(BalloonColorOption opt)
    {
        string label = string.IsNullOrEmpty(opt.simbolo) ? opt.nome : (opt.nome + " (" + opt.simbolo + ")");
        return "<color=" + opt.corHex + "><b>" + label + "</b></color>";
    }

    string FillTemplate(string tpl, string ord, string expr)
    {
        return tpl.Replace("{ORD}", ord).Replace("{EXPR}", expr);
    }

    void SpawnBalloon(Sprite sprite, Vector3 pos, string objName)
    {
        if (sprite == null) return;

        GameObject go = new GameObject(objName);
        go.transform.SetParent(transform, true);

        // Pequena variação de posição/tamanho para parecer natural e não demasiado rígido
        Vector3 jitter = new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.12f, 0.18f), 0f);
        go.transform.position = pos + jitter;
        float s = balloonScale * Random.Range(0.92f, 1.08f);
        go.transform.localScale = new Vector3(s, s, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        sr.flipX = Random.value < 0.5f;

        spawned.Add(new FloatingBalloon
        {
            tr = go.transform,
            basePos = go.transform.position,
            phase = Random.Range(0f, Mathf.PI * 2f),
            speedMult = Random.Range(0.85f, 1.2f)
        });
    }

    void Update()
    {
        float t = Time.time;
        for (int i = 0; i < spawned.Count; i++)
        {
            FloatingBalloon b = spawned[i];
            if (b.tr == null) continue;

            float wave = Mathf.Sin(t * bobSpeed * b.speedMult + b.phase);
            b.tr.position = b.basePos + new Vector3(0f, wave * bobHeight, 0f);
            b.tr.rotation = Quaternion.Euler(0f, 0f, Mathf.Cos(t * bobSpeed * 0.7f * b.speedMult + b.phase) * swayAngle);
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

    void OnDrawGizmosSelected()
    {
        if (spawnPoints == null) return;
        Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.8f);
        foreach (Transform p in spawnPoints)
            if (p != null) Gizmos.DrawWireSphere(p.position, 0.45f);
    }
}
