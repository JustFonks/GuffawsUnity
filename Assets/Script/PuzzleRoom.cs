using UnityEngine;

public class PuzzleRoom : MonoBehaviour
{
    public Door exitDoor;
    public int codeLength = 3;
    public string Code { get; private set; }   // código sorteado nesta tentativa

    void Awake()
    {
        // Sorteia o código quando a cena começa, por isso muda a cada tentativa
        Code = "";
        for (int i = 0; i < codeLength; i++) Code += Random.Range(0, 10);
    }

    public void Solve()
    {
        if (exitDoor == null)
        {
            RoomInfo info = GetComponentInParent<RoomInfo>();
            if (info != null) exitDoor = info.exitDoor;   // se o slot ficou vazio, usa a porta do RoomInfo
        }

        if (exitDoor != null) exitDoor.Open();
        else Debug.LogError("[RUN] PuzzleRoom sem porta de saída!");
    }
}
