using UnityEngine;
using TMPro;

public class Clue : MonoBehaviour
{
    public PuzzleRoom room;
    public int digitIndex;   // 0, 1 ou 2: qual dígito do código esta pista mostra

    // OnEnable corre sempre que o popup abre, por isso o texto fica sempre atualizado
    void OnEnable()
    {
        GetComponent<TMP_Text>().text = "Dígito " + (digitIndex + 1) + ": " + room.Code[digitIndex];
    }
}