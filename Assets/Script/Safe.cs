using UnityEngine;
using TMPro;

public class Safe : MonoBehaviour
{
    public static Safe Current;    // o cofre da sala atual (o botão Confirmar usa este)

    public PuzzleRoom room;        // se ficar vazio, procura na própria sala
    public TMP_InputField input;   // se ficarem vazios, vêm do GameRefs
    public TMP_Text feedback;
    private bool solved;

    void Start()
    {
        Current = this;

        RoomInfo info = GetComponentInParent<RoomInfo>();
        if (room == null && info != null) room = info.GetComponentInChildren<PuzzleRoom>();

        if (input == null) input = GameRefs.Instance.safeInput;
        if (feedback == null) feedback = GameRefs.Instance.safeFeedback;

        input.text = "";
        feedback.text = "Introduz Código";
    }

    // Chamado pelo GameRefs.ConfirmSafe (botão "Confirmar")
    public void Check()
    {
        if (solved) return;

        if (input.text == room.Code)
        {
            solved = true;
            feedback.text = "A porta abriu!";
            room.Solve();
        }
        else
        {
            feedback.text = "Código errado";
            input.text = "";
        }
    }
}