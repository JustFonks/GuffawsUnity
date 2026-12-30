using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LogicOrderPuzzle : MonoBehaviour
{
    [System.Serializable]
    public class SymbolOption
    {
        public string nome = "Estrela";
        public string artigo = "A"; // "A" ou "O"
        public string corHex = "#8A5A00";
        public Sprite sprite;
    }

    enum ClueKind { ImmediateBefore, Before, NotAt, NotAdjacent, Between }

    struct ClueRule
    {
        public ClueKind kind;
        public int a, b, c, pos;

        public bool Matches(int[] perm)
        {
            int pa = System.Array.IndexOf(perm, a);
            int pb = System.Array.IndexOf(perm, b);

            switch (kind)
            {
                case ClueKind.ImmediateBefore: return pa + 1 == pb;
                case ClueKind.Before: return pa < pb;
                case ClueKind.NotAt: return pa != pos;
                case ClueKind.NotAdjacent: return Mathf.Abs(pa - pb) > 1;
                case ClueKind.Between:
                    int pc = System.Array.IndexOf(perm, c);
                    return (pb < pa && pa < pc) || (pc < pa && pa < pb);
            }
            return false;
        }
    }

    [Header("Referências")]
    public PuzzleRoom puzzleRoom;
    public LogicPedestal[] pedestals;
    public Interactable[] clues;
    public Light2D[] pedestalLights;
    public SymbolOption[] symbols;

    [Header("Flutuação")]
    public float floatHeight = 0.06f;
    public float floatSpeed = 2f;

    public bool IsSolved { get; private set; }

    int[] solution = new int[4];
    List<int[]> allPerms = new List<int[]>();
    Coroutine flashCo;

    void Start()
    {
        if (puzzleRoom == null)
        {
            RoomInfo info = GetComponentInParent<RoomInfo>();
            puzzleRoom = info != null ? info.GetComponentInChildren<PuzzleRoom>() : GetComponent<PuzzleRoom>();
        }

        if (symbols == null || symbols.Length != 4 || pedestals == null || pedestals.Length != 4)
        {
            Debug.LogError("LogicOrderPuzzle precisa de 4 símbolos e 4 pedestais em " + name);
            return;
        }

        GeneratePerms(new[] { 0, 1, 2, 3 }, 0);
        SetupPuzzle();
    }

    void GeneratePerms(int[] arr, int start)
    {
        if (start == arr.Length)
        {
            allPerms.Add((int[])arr.Clone());
            return;
        }

        for (int i = start; i < arr.Length; i++)
        {
            (arr[start], arr[i]) = (arr[i], arr[start]);
            GeneratePerms(arr, start + 1);
            (arr[start], arr[i]) = (arr[i], arr[start]);
        }
    }

    void SetupPuzzle()
    {
        IsSolved = false;
        solution = (int[])allPerms[Random.Range(0, allPerms.Count)].Clone();

        for (int i = 0; i < pedestals.Length; i++)
        {
            if (pedestals[i] == null) continue;
            pedestals[i].puzzle = this;
            pedestals[i].slotIndex = i;
            pedestals[i].SetSymbol(-1, false);
        }

        int loop = RunManager.Instance != null ? RunManager.Instance.loop : 0;
        List<ClueRule> chosen = PickClues(solution, loop);

        if (chosen == null)
        {
            chosen = new List<ClueRule>
            {
                new ClueRule { kind = ClueKind.ImmediateBefore, a = solution[0], b = solution[1] },
                new ClueRule { kind = ClueKind.ImmediateBefore, a = solution[1], b = solution[2] },
                new ClueRule { kind = ClueKind.ImmediateBefore, a = solution[2], b = solution[3] },
                new ClueRule { kind = ClueKind.NotAt, a = solution[3], pos = 0 }
            };
        }

        Shuffle(chosen);

        for (int i = 0; i < clues.Length && i < chosen.Count; i++)
        {
            if (clues[i] == null) continue;
            clues[i].SetClue("", FormatRule(chosen[i]));
        }
    }

    List<ClueRule> PickClues(int[] sol, int loop)
    {
        List<ClueRule> pool = new List<ClueRule>();

        for (int i = 0; i < 3; i++)
            pool.Add(new ClueRule { kind = ClueKind.ImmediateBefore, a = sol[i], b = sol[i + 1] });

        for (int i = 0; i < 4; i++)
        {
            for (int j = i + 1; j < 4; j++)
            {
                pool.Add(new ClueRule { kind = ClueKind.Before, a = sol[i], b = sol[j] });
                if (j - i > 1)
                    pool.Add(new ClueRule { kind = ClueKind.NotAdjacent, a = sol[i], b = sol[j] });
            }

            for (int p = 0; p < 4; p++)
            {
                if (p != i)
                    pool.Add(new ClueRule { kind = ClueKind.NotAt, a = sol[i], pos = p });
            }
        }

        for (int mid = 1; mid <= 2; mid++)
            for (int l = 0; l < mid; l++)
                for (int r = mid + 1; r < 4; r++)
                    pool.Add(new ClueRule { kind = ClueKind.Between, a = sol[mid], b = sol[l], c = sol[r] });

        int maxImmediate = loop > 0 ? 1 : 2;

        for (int attempt = 0; attempt < 200; attempt++)
        {
            Shuffle(pool);
            List<ClueRule> pick = new List<ClueRule>();
            int immediateCount = 0;

            foreach (ClueRule r in pool)
            {
                if (pick.Count == 4) break;
                if (r.kind == ClueKind.ImmediateBefore && immediateCount >= maxImmediate) continue;
                if (HasConflict(pick, r)) continue;

                pick.Add(r);
                if (r.kind == ClueKind.ImmediateBefore) immediateCount++;
            }

            if (pick.Count == 4 && CountSolutions(pick) == 1)
                return pick;
        }

        return null;
    }

    bool HasConflict(List<ClueRule> pick, ClueRule r)
    {
        foreach (ClueRule ex in pick)
        {
            if (ex.kind == r.kind && ex.a == r.a) return true;
            if (ex.kind == ClueKind.ImmediateBefore && r.kind == ClueKind.Before && ex.a == r.a && ex.b == r.b) return true;
            if (r.kind == ClueKind.ImmediateBefore && ex.kind == ClueKind.Before && ex.a == r.a && ex.b == r.b) return true;
        }
        return false;
    }

    int CountSolutions(List<ClueRule> rules)
    {
        int count = 0;
        foreach (int[] perm in allPerms)
        {
            bool ok = true;
            foreach (ClueRule r in rules)
            {
                if (!r.Matches(perm)) { ok = false; break; }
            }

            if (ok && ++count > 1) return count;
        }
        return count;
    }

    public void CyclePedestal(LogicPedestal p)
    {
        if (IsSolved || p == null) return;

        Sons.Tocar("simbolo");

        int next = (p.CurrentSymbol + 1) % symbols.Length;
        p.SetSymbol(next, true);
        CheckState();
    }

    void CheckState()
    {
        bool[] used = new bool[symbols.Length];
        bool match = true;

        for (int i = 0; i < pedestals.Length; i++)
        {
            int s = pedestals[i].CurrentSymbol;
            if (s < 0) return;

            used[s] = true;
            if (s != solution[i]) match = false;
        }

        if (match)
        {
            IsSolved = true;
            foreach (LogicPedestal p in pedestals)
            {
                if (p.prompt != null) p.prompt.SetActive(false);
                p.SetHighlight(new Color(0.85f, 1f, 0.85f), 1f);
            }

            if (flashCo != null) StopCoroutine(flashCo);
            SetLights(new Color(0.45f, 1f, 0.58f), 2f);
            if (puzzleRoom != null) puzzleRoom.Solve();
            return;
        }

        foreach (bool u in used)
            if (!u) return;

        if (flashCo != null) StopCoroutine(flashCo);
        flashCo = StartCoroutine(WrongFlash());
    }

    IEnumerator WrongFlash()
    {
        Sons.Tocar("puzzle_errado");

        CameraFollows.Shake(0.08f, 0.14f);
        if (Notificacao.Instance != null)
            Notificacao.Instance.Mostrar("A ORDEM AINDA NÃO ESTÁ CERTA", new Color(1f, 0.5f, 0.4f));

        SetLights(new Color(1f, 0.28f, 0.24f), 1.8f);
        yield return new WaitForSeconds(0.45f);
        SetLights(new Color(0.95f, 0.86f, 0.65f), 1.35f);
    }

    void SetLights(Color c, float intensity)
    {
        if (pedestalLights == null) return;
        foreach (Light2D l in pedestalLights)
        {
            if (l == null) continue;
            l.color = c;
            l.intensity = intensity;
        }
    }

    void Update()
    {
        if (pedestals == null) return;

        for (int i = 0; i < pedestals.Length; i++)
        {
            LogicPedestal p = pedestals[i];
            if (p == null || p.tokenRenderer == null || p.CurrentSymbol < 0) continue;

            float y = 1.85f + Mathf.Sin(Time.time * floatSpeed + i * 1.1f) * floatHeight;
            p.tokenRenderer.transform.localPosition = new Vector3(0f, y, 0f);
        }
    }

    string FormatRule(ClueRule r)
    {
        switch (r.kind)
        {
            case ClueKind.ImmediateBefore:
                return $"{Cap(Art(r.a))} {Sym(r.a)}\nestá <b>imediatamente à esquerda</b> {De(r.b)} {Sym(r.b)}.";
            case ClueKind.Before:
                return $"{Cap(Art(r.a))} {Sym(r.a)}\nestá <b>antes</b> {De(r.b)} {Sym(r.b)}.";
            case ClueKind.NotAt:
                return $"{Cap(Art(r.a))} {Sym(r.a)}\n<b>não</b> está na <b>{r.pos + 1}.ª posição</b>.";
            case ClueKind.NotAdjacent:
                return $"{Cap(Art(r.a))} {Sym(r.a)} e {Art(r.b)} {Sym(r.b)}\n<b>não</b> ficam lado a lado.";
            case ClueKind.Between:
                return $"{Cap(Art(r.a))} {Sym(r.a)}\nestá <b>entre</b> {Art(r.b)} {Sym(r.b)}\ne {Art(r.c)} {Sym(r.c)}.";
        }
        return "";
    }

    string Sym(int i) => $"<color={symbols[i].corHex}><b>{symbols[i].nome.ToUpper()}</b></color>";
    string Art(int i) => symbols[i].artigo.ToLower();
    string De(int i) => symbols[i].artigo.ToLower() == "o" ? "do" : "da";
    string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}