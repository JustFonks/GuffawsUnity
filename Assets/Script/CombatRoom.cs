using UnityEngine;

public class CombatRoom : MonoBehaviour
{
    public Door exitDoor;          // a porta desta sala (se ficar vazia, vem do RoomInfo)

    private Enemy[] enemies;
    private bool cleared;

    void Start()
    {
        // O CombatRoom e os inimigos são "irmãos" no prefab, por isso procura na sala toda
        RoomInfo info = GetComponentInParent<RoomInfo>();
        Transform root = (info != null) ? info.transform : transform;

        enemies = root.GetComponentsInChildren<Enemy>();

        if (exitDoor == null && info != null) exitDoor = info.exitDoor;
        if (exitDoor == null) Debug.LogError("[RUN] CombatRoom sem porta de saída em " + root.name);

        Debug.Log("[RUN] CombatRoom: " + enemies.Length + " inimigo(s) em " + root.name);
    }

    void Update()
    {
        if (cleared || enemies == null || exitDoor == null) return;

        // Conta quantos inimigos ainda existem (o Health faz Destroy ao morrerem)
        foreach (Enemy enemy in enemies)
            if (enemy != null) return;   // ainda há pelo menos um vivo

        cleared = true;
        exitDoor.Open();
    }
}
