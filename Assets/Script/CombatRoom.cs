using UnityEngine;

public class CombatRoom : MonoBehaviour
{
    public Door exitDoor;          // a porta desta sala
    public GameObject[] enemies;   // os inimigos desta sala

    private bool cleared;

    void Update()
    {
        if (cleared) return;

        // Conta quantos inimigos ainda existem (o Health faz Destroy ao morrerem)
        foreach (GameObject enemy in enemies)
            if (enemy != null) return;   // ainda há pelo menos um vivo

        cleared = true;
        exitDoor.Open();
    }
}