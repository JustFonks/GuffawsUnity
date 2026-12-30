using UnityEngine;
using TMPro;

public enum RoomType { Start, Puzzle, Combat, Boss }

// Vai na raiz de cada prefab de sala. Diz ao RunManager onde pôr o jogador e a câmara.
public class RoomInfo : MonoBehaviour
{
    public RoomType type;
    public Transform playerSpawn;   // onde o jogador aparece ao entrar
    public Collider2D bounds;       // a caixa que limita a câmara nesta sala

    [Header("Tipo de letra dos textos da sala")]
    public TMP_FontAsset font;

    [Header("Só nas salas de puzzle/combate")]
    public Door exitDoor;           // a porta normal (para a sala seguinte)
    public Door loopDoor;           // a porta de loop: só aparece na última sala antes do boss

    // Chamado pelo RunManager quando a sala é criada
    public void Begin(int loop, bool lastBeforeBoss)
    {
        if (exitDoor == null) exitDoor = FindExitDoor();   // se o slot ficou vazio, procura a porta na sala

        if (loopDoor != null)
        {
            loopDoor.gameObject.SetActive(lastBeforeBoss);
            if (lastBeforeBoss && exitDoor != null) exitDoor.alsoOpen = loopDoor;   // abrem as duas juntas
        }

        // Salas de combate: o jogo sorteia os inimigos (tem de ser antes de ScaleEnemies, para os loops os reforçarem)
        Sons.relva = type == RoomType.Start;
        if (type == RoomType.Combat && EnemySpawner.Instance != null)
            EnemySpawner.Instance.Spawn(this, loop);

        ScaleEnemies(loop);
        ApplyFont();
    }

    // Aplica o tipo de letra a todos os textos da sala
    void ApplyFont()
    {
        if (font == null) return;

        foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
            text.font = font;
    }

    // A primeira porta da sala que não seja a de loop
    Door FindExitDoor()
    {
        foreach (Door d in GetComponentsInChildren<Door>(true))
            if (d.type != DoorType.Loop) return d;
        return null;
    }

    // Cada volta (loop) deixa os inimigos mais fortes
    void ScaleEnemies(int loop)
    {
        if (loop <= 0) return;

        float mult = 1f + 0.5f * loop;   // +50% de vida por loop

        foreach (Enemy e in GetComponentsInChildren<Enemy>())
        {
            e.damage += loop / 2;                    // +1 de dano a cada 2 loops
            e.chaseSpeed *= 1f + 0.1f * loop;        // +10% de velocidade por loop

            Health h = e.GetComponent<Health>();
            if (h != null) h.ScaleMaxHealth(mult);
        }
    }
}