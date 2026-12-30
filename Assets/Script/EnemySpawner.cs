using System.Collections.Generic;
using UnityEngine;

// Sorteia os inimigos de cada sala de combate: quantos, de que tipo e onde.
// Se a lista de inimigos estiver vazia,
// as salas ficam com os inimigos que lá estão postos à mão.
public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner Instance;

    [System.Serializable]
    public class Option
    {
        public GameObject prefab;     // o inimigo (prefab)
        public float weight = 1f;     // chance relativa de sair (2 = o dobro de vezes)
        public int minLoop = 0;       // só aparece a partir deste loop (0 = desde o início)
    }

    public Option[] enemies;

    [Header("Quantos por sala")]
    public int startMax = 1;          // máximo no primeiro ciclo
    public int extraPerLoop = 1;      // +1 de máximo a cada loop
    public int absoluteMax = 4;       // nunca passa disto

    [Header("Onde aparecem")]
    public float edgeMargin = 4f;             // distância mínima às paredes da sala
    public float minDistanceFromPlayer = 12f; // não nascem em cima de ti
    public float minSpacing = 4f;             // distância mínima entre inimigos
    public float dropHeight = 6f;             // nascem a esta altura acima do chão e caem
    public float doorMargin = 2f;             // espaço livre de cada lado das portas

    void Awake()
    {
        Instance = this;
    }

    // Chamado pelo RoomInfo.Begin quando uma sala de combate é criada
    public void Spawn(RoomInfo room, int loop)
    {
        if (!HasOptions(loop)) return;   // nada configurado: a sala fica como está

        // 1. Tira os inimigos postos à mão na sala (os sorteados vão substituí-los)
        foreach (Enemy old in room.GetComponentsInChildren<Enemy>())
        {
            old.gameObject.SetActive(false);   // desativa já, para não contar enquanto o Destroy não acontece
            Destroy(old.gameObject);
        }

        // 2. Quantos: sorteia entre 1 e o máximo deste loop
        int max = Mathf.Max(1, Mathf.Min(startMax + loop * extraPerLoop, absoluteMax));
        Sons.Tocar("inimigos_aparecem");
        int count = Random.Range(1, max + 1);

        // 3. Onde: uma faixa ao longo do chão da sala
        float minX, maxX, y;
        GetArea(room, out minX, out maxX, out y);
        float playerX = (room.playerSpawn != null) ? room.playerSpawn.position.x : minX - 1000f;

        List<float> used = new List<float>();
        string names = "";

        for (int i = 0; i < count; i++)
        {
            Option option = Pick(loop);
            float x = PickX(room, minX, maxX, playerX, used);
            used.Add(x);

            Vector3 pos = new Vector3(x, y + dropHeight, 0f);
            GameObject go = Instantiate(option.prefab, pos, Quaternion.identity, room.transform);
            names += go.name + " ";
        }

        Debug.Log("[RUN] Spawner (loop " + loop + "): " + count + " inimigo(s) -> " + names);
    }

    bool Usable(Option o, int loop)
    {
        return o != null && o.prefab != null && o.weight > 0f && loop >= o.minLoop;
    }

    bool HasOptions(int loop)
    {
        if (enemies == null) return false;
        foreach (Option o in enemies)
            if (Usable(o, loop)) return true;
        return false;
    }

    // Escolhe um tipo de inimigo, respeitando os pesos
    Option Pick(int loop)
    {
        float total = 0f;
        foreach (Option o in enemies)
            if (Usable(o, loop)) total += o.weight;

        float r = Random.value * total;
        Option last = null;

        foreach (Option o in enemies)
        {
            if (!Usable(o, loop)) continue;
            last = o;
            r -= o.weight;
            if (r <= 0f) return o;
        }
        return last;
    }

    // Escolhe uma posição X longe do jogador e dos outros inimigos (tenta algumas vezes)
    float PickX(RoomInfo room, float minX, float maxX, float playerX, List<float> used)
    {
        if (maxX <= minX) return (minX + maxX) * 0.5f;

        float fallback = (minX + maxX) * 0.5f;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            float x = Random.Range(minX, maxX);
            if (OnDoor(room, x)) continue;   // nunca em cima de uma porta
            fallback = x;

            if (Mathf.Abs(x - playerX) < minDistanceFromPlayer) continue;

            bool tooClose = false;
            foreach (float u in used)
                if (Mathf.Abs(x - u) < minSpacing) tooClose = true;
            if (tooClose) continue;

            return x;
        }
        return fallback;   // não encontrou sítio perfeito: usa o último que não era numa porta
    }

    // Verdadeiro se este X fica em cima de (ou colado a) uma porta visível nesta sala
    bool OnDoor(RoomInfo room, float x)
    {
        foreach (Door door in room.GetComponentsInChildren<Door>())
        {
            SpriteRenderer sr = door.GetComponent<SpriteRenderer>();
            if (sr == null) continue;

            Bounds b = sr.bounds;
            if (x > b.min.x - doorMargin && x < b.max.x + doorMargin) return true;
        }
        return false;
    }

    // A faixa horizontal da sala (vem do Bounds) e a altura do chão (vem do PlayerSpawn)
    void GetArea(RoomInfo room, out float minX, out float maxX, out float y)
    {
        minX = -10f;
        maxX = 10f;
        y = 0f;

        BoxCollider2D box = room.bounds as BoxCollider2D;
        if (box != null)
        {
            Vector3 c = box.transform.TransformPoint(box.offset);
            float half = box.size.x * Mathf.Abs(box.transform.lossyScale.x) * 0.5f;
            minX = c.x - half + edgeMargin;
            maxX = c.x + half - edgeMargin;
        }

        if (room.playerSpawn != null) y = room.playerSpawn.position.y;
    }
}