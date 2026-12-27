using UnityEngine;

public enum ItemType { Damage, Heal, Speed, AttackSpeed, Juggler }

public class Item : MonoBehaviour
{
    public ItemType type;
    public bool randomType = true;   // se ligado, o tipo é sorteado quando o item aparece

    void Start()
    {
        if (randomType)
            type = (ItemType)Random.Range(0, 5);

        // Cor para o jogador perceber qual é: laranja = dano, verde = vida, azul = velocidade, roxo = ataque, amarelo = reflexao
        Color cor;
        if (type == ItemType.Damage) cor = new Color(1f, 0.5f, 0f);
        else if (type == ItemType.Heal) cor = Color.green;
        else if (type == ItemType.Speed) cor = Color.blue;
        else if (type == ItemType.AttackSpeed) cor = new Color(0.7f, 0.3f, 1f);
        else cor = new Color(1f, 0.9f, 0.2f);

        GetComponent<SpriteRenderer>().color = cor;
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
        else if (type == ItemType.Heal && GuffawGifts.Current.vidaFixa > 0)
        {
            // Coração de Vidro: o item desaparece mas não conta
            Notificacao.Instance.Mostrar("O CORAÇÃO DE VIDRO RECUSA A VIDA", new Color(0.6f, 0.9f, 1f));
        }
        else if (type == ItemType.Heal)
        {
            other.GetComponent<Health>().AddMaxHealth(1);   // +1 secção de vida máxima (e cura-a)
            Notificacao.Instance.Mostrar("UPGRADE: +1 DE VIDA", Color.green);
            if (Inventory.Instance != null) Inventory.Instance.AddUpgrade("vida", "Vida", Color.green);
            Debug.Log("[ITEM] Apanhou +1 de vida.");
        }
        else if (type == ItemType.AttackSpeed)
        {
            other.GetComponent<PlayerAttack>().cooldown *= 0.95f;   // ataca 5% mais cedo
            Notificacao.Instance.Mostrar("UPGRADE: ATACAS MAIS DEPRESSA", new Color(0.7f, 0.3f, 1f));
            if (Inventory.Instance != null) Inventory.Instance.AddUpgrade("ataque", "Ataque", new Color(0.7f, 0.3f, 1f));
        }
        else if (type == ItemType.Juggler)
        {
            other.GetComponent<PlayerParry>().juggler += 1;
            Notificacao.Instance.Mostrar("UPGRADE: REFLETE PROJECTILES", new Color(1f, 0.9f, 0.2f));
            if (Inventory.Instance != null) Inventory.Instance.AddUpgrade("reflexao", "Reflexao", new Color(1f, 0.9f, 0.2f));
        }
        else
        {
            other.GetComponent<Movement>().speed += 1;
            Notificacao.Instance.Mostrar("UPGRADE: +1 DE VELOCIDADE", Color.blue);
            if (Inventory.Instance != null) Inventory.Instance.AddUpgrade("velocidade", "Velocidade", Color.blue);
            Debug.Log("[ITEM] Apanhou +1 de velocidade. Velocidade atual: " + other.GetComponent<Movement>().speed);
        }

            Destroy(gameObject);
    }
}