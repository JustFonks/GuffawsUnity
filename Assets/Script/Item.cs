using UnityEngine;

public enum ItemType { Damage, Heal }

public class Item : MonoBehaviour
{
    public ItemType type;
    public bool randomType = true;   // se ligado, o tipo é sorteado quando o item aparece

    void Start()
    {
        if (randomType)
            type = (Random.value < 0.5f) ? ItemType.Damage : ItemType.Heal;

        // Cor para o jogador perceber qual é: laranja = dano, verde = vida
        GetComponent<SpriteRenderer>().color = (type == ItemType.Damage) ? new Color(1f, 0.5f, 0f) : Color.green;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (type == ItemType.Damage)
        {
            other.GetComponent<PlayerAttack>().damage += 1;
            Notificacao.Instance.Mostrar("UPGRADE: +1 DE DANO", new Color(1f, 0.5f, 0f));
            if (Inventory.Instance != null) Inventory.Instance.AddUpgrade("dano", "Dano", new Color(1f, 0.5f, 0f));
            Debug.Log("[ITEM] Apanhou +1 de dano. Dano atual: " + other.GetComponent<PlayerAttack>().damage);
        }
        else
        {
            other.GetComponent<Health>().AddMaxHealth(1);   // +1 secção de vida máxima (e cura-a)
            Notificacao.Instance.Mostrar("UPGRADE: +1 DE VIDA", Color.green);
            if (Inventory.Instance != null) Inventory.Instance.AddUpgrade("vida", "Vida", Color.green);
            Debug.Log("[ITEM] Apanhou +1 de vida.");
        }

        Destroy(gameObject);
    }
}