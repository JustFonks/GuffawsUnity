using UnityEngine;

public class CombatRoom : MonoBehaviour
{
    public Door exitDoor;          // a porta desta sala

    private Enemy[] enemies;
    private bool cleared;

    void Start()
    {
        // Os inimigos são todos os Enemy que estiverem dentro desta sala (prefab)
        enemies = GetComponentsInChildren<Enemy>();
    }

    void Update()
    {
        if (cleared || enemies == null) return;

        // Conta quantos inimigos ainda existem (o Health faz Destroy ao morrerem)
        foreach (Enemy enemy in enemies)
            if (enemy != null) return;   // ainda há pelo menos um vivo

        cleared = true;
        exitDoor.Open();
    }
}
