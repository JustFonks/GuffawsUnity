using System.Collections.Generic;
using UnityEngine;

public class BalloonCountPuzzle : MonoBehaviour
{
    [System.Serializable]
    public class BalloonColorOption
    {
        public string nome = "VERMELHOS";
        public string simbolo = "Estrela";
        public string corHex = "#9E1B1B";
        public Sprite sprite;
        public int minCount = 1;
        public int maxCount = 5;
    }

    enum ClueOp { Count, Add, Sub }

    class FloatingBalloon
    {
        public Transform tr;
        public Vector3 basePos;
        public float phase;
        public float speedMult;
    }

    [Header("Referências")]
    public PuzzleRoom puzzleRoom;
    public Interactable[] clues;
    public BalloonColorOption[] codeColors;
    public Sprite[] decoySprites;
    public int minDecoys = 0;
    public int maxDecoys = 2;

    [Header("Contas nas pistas")]
    public bool enableEquations = true;
    public int minEquationsLoop0 = 2;
    public bool allEquationsOnLoops = true;

    [Header("Spawns")]
    public Transform[] spawnPoints;
    public float balloonScale = 0.52f;
    public int sortingOrder = 2;

    [Header("Animação")]
    public float bobHeight = 0.14f;
    public float bobSpeed = 1.6f;
    public float swayAngle = 5f;

    [Header("Textos das pistas")]
    [TextArea(2, 3)]
    public string countTemplate = "Guffaw deixou o código a flutuar pela tenda...\n\n{ORD} dígito:\n{EXPR}";
    [TextArea(2, 3)]
    public string addTemplate = "Junta o que flutua sob as luzes!\n\n{ORD} dígito:\n{EXPR}";
    [TextArea(2, 3)]
    public string subTemplate = "Nem tudo se soma — tira o excesso!\n\n{ORD} dígito:\n{EXPR}";

    List<FloatingBalloon> spawned = new List<FloatingBalloon>();

    void Start()
    {
        if (puzzleRoom == null)
        {
            RoomInfo info = GetComponentInParent<RoomInfo>();
            puzzleRoom = info != null ? info.GetComponentInChildren<PuzzleRoom>() : GetComponent<PuzzleRoom>();
        }

        if (codeColors == null || codeColors.Length == 0 || spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("BalloonCountPuzzle sem cores ou spawnPoints em " + name);
            return;
        }

        SetupPuzzle();
    }

    void SetupPuzzle()
    {
        foreach (Transform p in spawnPoints)
        {
            if (p != null && p.TryGetComponent(out SpriteRenderer preview))
                preview.enabled = false;
        }

        foreach (FloatingBalloon b in spawned)
            if (b.tr != null) Destroy(b.tr.gameObject);
        spawned.Clear();

        List<Transform> freePoints = new List<Transform>();
        foreach (Transform p in spawnPoints)
            if (p != null) freePoints.Add(p);
        Shuffle(freePoints);

        List<BalloonColorOption> pool = new List<BalloonColorOption>(codeColors);
        Shuffle(pool);

        int[] counts = new int[pool.Count];
        int remaining = freePoints.Count;

        for (int i = 0; i < pool.Count; i++)
        {
            int minForRest = 0;
            for (int j = i + 1; j < pool.Count; j++)
                minForRest += Mathf.Max(1, pool[j].minCount);

            int minC = Mathf.Clamp(pool[i].minCount, 1, 9);
            int maxC = Mathf.Clamp(pool[i].maxCount, minC, 9);
            int allowedMax = Mathf.Max(minC, Mathf.Min(maxC, remaining - minForRest));

            counts[i] = Random.Range(minC, allowedMax + 1);
            remaining -= counts[i];
        }

        // Garante um par com quantidades diferentes para permitir subtrações válidas
        if (pool.Count >= 2 && AllEqual(counts))
        {
            if (remaining > 0 && counts[0] < 9) { counts[0]++; remaining--; }
            else if (counts[1] > 1) { counts[1]--; remaining++; }
        }

        int pointIdx = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            for (int k = 0; k < counts[i] && pointIdx < freePoints.Count; k++)
                SpawnBalloon(pool[i].sprite, freePoints[pointIdx++].position, $"Balloon_{pool[i].nome}_{k + 1}");
        }

        if (decoySprites != null && decoySprites.Length > 0 && remaining > 0 && maxDecoys > 0)
        {
            int decoys = Mathf.Min(Random.Range(minDecoys, maxDecoys + 1), remaining);
            for (int k = 0; k < decoys && pointIdx < freePoints.Count; k++)
            {
                Sprite ds = decoySprites[Random.Range(0, decoySprites.Length)];
                SpawnBalloon(ds, freePoints[pointIdx++].position, $"Balloon_Decoy_{k + 1}");
            }
        }

        int clueCount = (clues != null && clues.Length > 0) ? clues.Length : 3;
        List<ClueOp> ops = BuildOpList(clueCount);
        HashSet<string> usedKeys = new HashSet<string>();
        string code = "";

        for (int i = 0; i < clueCount; i++)
        {
            string ord = $"{i + 1}.º";
            if (!TryMakeClue(ops[i], pool, counts, usedKeys, ord, out int digit, out string body))
                TryMakeClue(ClueOp.Count, pool, counts, usedKeys, ord, out digit, out body);

            code += digit.ToString();

            if (clues != null && i < clues.Length && clues[i] != null)
                clues[i].SetClue("", body);
        }

        if (puzzleRoom != null)
            puzzleRoom.SetCode(code);

        if (Safe.Current != null && Safe.Current.input != null)
            Safe.Current.input.characterLimit = code.Length;
    }

    bool AllEqual(int[] arr)
    {
        for (int i = 1; i < arr.Length; i++)
            if (arr[i] != arr[0]) return false;
        return true;
    }

    List<ClueOp> BuildOpList(int clueCount)
    {
        List<ClueOp> ops = new List<ClueOp>();
        if (!enableEquations)
        {
            for (int i = 0; i < clueCount; i++) ops.Add(ClueOp.Count);
            return ops;
        }

        int loop = RunManager.Instance != null ? RunManager.Instance.loop : 0;
        int eqTarget = (allEquationsOnLoops && loop > 0) ? clueCount : Mathf.Clamp(minEquationsLoop0, 0, clueCount);

        for (int i = 0; i < eqTarget; i++)
            ops.Add(i % 2 == 0 ? ClueOp.Add : ClueOp.Sub);

        while (ops.Count < clueCount)
            ops.Add(ClueOp.Count);

        Shuffle(ops);
        return ops;
    }

    bool TryMakeClue(ClueOp op, List<BalloonColorOption> pool, int[] counts, HashSet<string> usedKeys, string ord, out int digit, out string body)
    {
        digit = 0;
        body = "";

        if (op == ClueOp.Add && pool.Count >= 2)
        {
            List<Vector2Int> candidates = new List<Vector2Int>();
            for (int a = 0; a < pool.Count; a++)
            {
                for (int b = a + 1; b < pool.Count; b++)
                {
                    int sum = counts[a] + counts[b];
                    if (sum >= 1 && sum <= 9 && !usedKeys.Contains($"add:{a}:{b}"))
                        candidates.Add(new Vector2Int(a, b));
                }
            }

            if (candidates.Count > 0)
            {
                Vector2Int pick = candidates[Random.Range(0, candidates.Count)];
                usedKeys.Add($"add:{pick.x}:{pick.y}");
                int a = Random.value < 0.5f ? pick.x : pick.y;
                int b = a == pick.x ? pick.y : pick.x;

                digit = counts[a] + counts[b];
                string expr = $"{FormatOption(pool[a])}\n<size=140%><b>+</b></size>\n{FormatOption(pool[b])}";
                body = FillTemplate(addTemplate, ord, expr);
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
                    int diff = counts[a] - counts[b];
                    if (a != b && diff >= 1 && diff <= 9 && !usedKeys.Contains($"sub:{a}:{b}"))
                        candidates.Add(new Vector2Int(a, b));
                }
            }

            if (candidates.Count > 0)
            {
                Vector2Int pick = candidates[Random.Range(0, candidates.Count)];
                usedKeys.Add($"sub:{pick.x}:{pick.y}");

                digit = counts[pick.x] - counts[pick.y];
                string expr = $"{FormatOption(pool[pick.x])}\n<size=140%><b>-</b></size>\n{FormatOption(pool[pick.y])}";
                body = FillTemplate(subTemplate, ord, expr);
                return true;
            }
        }

        List<int> singles = new List<int>();
        for (int i = 0; i < pool.Count; i++)
            if (counts[i] >= 0 && counts[i] <= 9 && !usedKeys.Contains($"cnt:{i}"))
                singles.Add(i);

        int idx = singles.Count > 0 ? singles[Random.Range(0, singles.Count)] : Random.Range(0, pool.Count);
        usedKeys.Add($"cnt:{idx}");
        digit = Mathf.Clamp(counts[idx], 0, 9);
        body = FillTemplate(countTemplate, ord, FormatOption(pool[idx]));
        return true;
    }

    string FormatOption(BalloonColorOption opt)
    {
        string label = string.IsNullOrEmpty(opt.simbolo) ? opt.nome : $"{opt.nome} ({opt.simbolo})";
        return $"<color={opt.corHex}><b>{label}</b></color>";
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
        for (int i = 0; i < spawned.Count; i++)
        {
            FloatingBalloon b = spawned[i];
            if (b.tr == null) continue;

            float wave = Mathf.Sin(Time.time * bobSpeed * b.speedMult + b.phase);
            b.tr.position = b.basePos + new Vector3(0f, wave * bobHeight, 0f);
            b.tr.rotation = Quaternion.Euler(0f, 0f, Mathf.Cos(Time.time * bobSpeed * 0.7f * b.speedMult + b.phase) * swayAngle);
        }
    }

    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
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