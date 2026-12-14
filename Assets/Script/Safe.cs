using UnityEngine;
using TMPro;

public class Safe : MonoBehaviour
{
    public PuzzleRoom room;
    public TMP_InputField input;   // caixa onde o jogador escreve o código
    public TMP_Text feedback;      // texto "Código certo/errado"
    private bool solved;

    // Ligado ao botão "Confirmar" (On Click)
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