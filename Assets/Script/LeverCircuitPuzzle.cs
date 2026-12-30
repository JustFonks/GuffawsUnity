using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Puzzle de Circuito de Alavancas no Alto.
// 4 alavancas espalhadas pelas plataformas (alcançáveis com trampolins).
// Puxar na ordem indicada pelo quadro de pista ativa o circuito e abre a porta.
// Se falhar, todas as alavancas voltam para cima e o circuito recomeça.
public class LeverCircuitPuzzle : MonoBehaviour
{
    [System.Serializable]
    public class LeverMeta
    {
        public string nome = "Estrela";
        public string artigo = "A";
        public string corHex = "#8A5A00";
        public Sprite icon;
    }

    [Header("Referências")]
    public PuzzleRoom puzzleRoom;
    public LeverSwitch[] levers;          // as 4 alavancas
    public Interactable clueBoard;        // quadro/pergaminho no chão com a pista do circuito

    [Header("Símbolos das 4 alavancas (acessibilidade para daltonismo)")]
    public LeverMeta[] leverMetas;

    public bool IsSolved { get; private set; }

    private int[] order = new int[4];
    private int stepIndex;
    private bool resetting;

    void Start()
    {
        RoomInfo info = GetComponentInParent<RoomInfo>();
        if (puzzleRoom == null)
        {
            if (info != null) puzzleRoom = info.GetComponentInChildren<PuzzleRoom>();
            else puzzleRoom = GetComponent<PuzzleRoom>();
        }

        if (levers == null || levers.Length == 0 || leverMetas == null || leverMetas.Length < levers.Length)
        {
            Debug.LogError("[PUZZLE] LeverCircuitPuzzle mal configurado em " + name);
            return;
        }

        SetupPuzzle();
    }

    void SetupPuzzle()
    {
        IsSolved = false;
        resetting = false;
        stepIndex = 0;

        List<int> idxs = new List<int>();
        for (int i = 0; i < levers.Length; i++) idxs.Add(i);
        Shuffle(idxs);
        order = idxs.ToArray();

        for (int i = 0; i < levers.Length; i++)
        {
            LeverSwitch lv = levers[i];
            if (lv == null) continue;
            lv.puzzle = this;
            lv.leverIndex = i;
            if (lv.iconRenderer != null) lv.iconRenderer.sprite = leverMetas[i].icon;
            if (lv.idLabel != null) lv.idLabel.text = leverMetas[i].nome;
            lv.ApplyStateInstant(false);
        }

        // Constrói a pista no pergaminho (mais indireta nos Loops 1+)
        int loop = (RunManager.Instance != null) ? RunManager.Instance.loop : 0;
        if (clueBoard != null)
        {
            string title = "Esquema Elétrico";
            string body = BuildClueText(loop);
            clueBoard.SetClue(title, body);
        }

        string seqLog = "";
        for (int i = 0; i < order.Length; i++) seqLog += (i + 1) + ":" + leverMetas[order[i]].nome + "  ";
        Debug.Log("[PUZZLE] Circuito de Alavancas | Ordem: " + seqLog);
    }

    string BuildClueText(int loop)
    {
        if (loop == 0)
        {
            string lines = "Liga as 4 alavancas lá em cima\npela ordem do circuito:\n\n";
            for (int i = 0; i < order.Length; i++)
                lines += (i + 1) + ".º  Alavanca " + Sym(order[i]) + "\n";
            return lines.TrimEnd();
        }

        // No Loop 1+ a ordem vem baralhada em dicas relativas para aumentar o desafio!
        string a = Sym(order[0]);
        string b = Sym(order[1]);
        string c = Sym(order[2]);
        string d = Sym(order[3]);
        return "O esquema rasgou-se!\n\n"
             + "• Começa pela alavanca " + a + "\n"
             + "• A alavanca " + b + " vem antes da " + c + "\n"
             + "• Termina na alavanca " + d;
    }

    public void PullLever(LeverSwitch lv)
    {
        if (IsSolved || resetting || lv == null) return;

        Sons.Tocar("alavanca");

        int expected = order[stepIndex];
        if (lv.leverIndex == expected)
        {
            lv.SetStateAnimated(true);
            if (lv.prompt != null) lv.prompt.SetActive(false);
            stepIndex++;

            if (stepIndex >= order.Length)
            {
                IsSolved = true;
                if (puzzleRoom != null) puzzleRoom.Solve();
            }
            else if (Notificacao.Instance != null)
            {
                Notificacao.Instance.Mostrar("CIRCUITO " + stepIndex + " / " + order.Length, new Color(0.55f, 0.95f, 0.6f));
            }
        }
        else
        {
            StartCoroutine(WrongSequence(lv));
        }
    }

    IEnumerator WrongSequence(LeverSwitch pulled)
    {
        resetting = true;
        pulled.SetStateAnimated(true);
        if (pulled.prompt != null) pulled.prompt.SetActive(false);

        Sons.Tocar("puzzle_errado");

        CameraFollows.Shake(0.16f, 0.25f);
        if (Notificacao.Instance != null)
            Notificacao.Instance.Mostrar("ORDEM ERRADA! CIRCUITO DESLIGADO", new Color(1f, 0.38f, 0.32f));

        yield return new WaitForSeconds(0.55f);

        foreach (LeverSwitch lv in levers)
            if (lv != null && lv.IsOn) lv.SetStateAnimated(false);

        stepIndex = 0;
        yield return new WaitForSeconds(0.35f);
        resetting = false;
    }

    string Sym(int i) => "<color=" + leverMetas[i].corHex + "><b>" + leverMetas[i].nome.ToUpper() + "</b></color>";
    string Art(int i) => leverMetas[i].artigo.ToLower();
    string De(int i) => leverMetas[i].artigo.ToLower() == "o" ? "do" : "da";
    string Pelo(int i) => leverMetas[i].artigo.ToLower() == "o" ? "pelo" : "pela";
    string Cap(string s) => string.IsNullOrEmpty(s) ? s : (char.ToUpper(s[0]) + s.Substring(1));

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
}
