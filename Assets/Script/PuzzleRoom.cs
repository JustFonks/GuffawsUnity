using UnityEngine;

public class PuzzleRoom : MonoBehaviour
{
    public Door exitDoor;
    public int codeLength = 3;
    public int cura = 1;   // vida recuperada ao resolver o puzzle
    public string Code { get; private set; }   // código sorteado nesta tentativa
    public bool IsSolved { get; private set; }

    [Header("Feedback ao resolver")]
    public bool shakeOnSolve = true;
    public string solvedMessage = "PORTA DESBLOQUEADA!";

    void Awake()
    {
        // Sorteia o código quando a sala é criada, por isso muda a cada tentativa
        Code = "";
        for (int i = 0; i < codeLength; i++) Code += Random.Range(0, 10);
    }

    // Permite que um puzzle específico (ex.: contar balões) defina o código do cofre
    public void SetCode(string newCode)
    {
        Code = newCode;
        codeLength = string.IsNullOrEmpty(newCode) ? 0 : newCode.Length;
    }

    public void Solve()
    {
        if (IsSolved) return;
        IsSolved = true;

        Sons.Tocar("puzzle_certo");

        if (exitDoor == null)
        {
            RoomInfo info = GetComponentInParent<RoomInfo>();
            if (info != null) exitDoor = info.exitDoor;   // se o slot ficou vazio, usa a porta do RoomInfo
        }

        if (shakeOnSolve) CameraFollows.Shake(0.18f, 0.3f);

        string mensagem = solvedMessage;

        Health vida = GameRefs.Instance.player.GetComponent<Health>();
        if (vida.Current < vida.Max)
        {
            vida.Heal(cura);
            mensagem += " +" + cura + " VIDA";
        }

        if (Notificacao.Instance != null && !string.IsNullOrEmpty(mensagem))
            Notificacao.Instance.Mostrar(mensagem, new Color(0.45f, 1f, 0.55f));

        if (exitDoor != null) exitDoor.Open();
        else Debug.LogError("[RUN] PuzzleRoom sem porta de saída!");
    }
}
