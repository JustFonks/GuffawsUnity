using UnityEngine;

// A bola que o Sacker atira. É criada por código (não precisas de prefab).
public class Projectile : MonoBehaviour
{
    private int damage;
    private string source;
    private bool returned;   // já foi devolvida por um parry?

    private static Sprite fallback;

    // Cria uma bola que voa com a velocidade dada. 'parent' deve ser a sala (assim desaparece com ela).
    public static void Spawn(Sprite sprite, Material material, Vector3 position, Vector2 velocity,
                             int damage, string source, float scale, float gravity, Transform parent)
    {
        if (sprite == null) sprite = Fallback();

        GameObject go = new GameObject("Ball");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * scale;
        go.transform.SetParent(parent, true);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (material != null) sr.sharedMaterial = material;   // mesma luz/material que o resto do jogo
        sr.sortingOrder = 5;

        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = sprite.bounds.extents.x;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = gravity;
        rb.linearVelocity = velocity;
        rb.angularVelocity = 360f * Mathf.Sign(velocity.x);   // a bola roda enquanto voa

        Projectile p = go.AddComponent<Projectile>();
        p.damage = damage;
        p.source = source;

        Destroy(go, 6f);   // segurança: nunca fica para sempre
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger) return;               // ignora zonas invisíveis (Bounds, pistas, portas abertas)

        if (other.CompareTag("Enemy"))
        {
            if (!returned) return;                 // as bolas normais não batem nos inimigos
            Health enemy = other.GetComponent<Health>();
            if (enemy != null) enemy.TakeDamage(damage);
        }
        else if (other.CompareTag("Player"))
        {
            if (returned) return;                  // a bola devolvida já não te magoa
            Health h = other.GetComponent<Health>();
            h.TakeDamage(damage, source);

            PlayerParry parry = other.GetComponent<PlayerParry>();
            if (h.Parried && parry.juggler > 0)   // só reflete com o upgrade
            {
                Return(parry.juggler);
                return;
            }
        }

        Destroy(gameObject);   // bateu no jogador, num inimigo, no chão, numa parede ou numa porta fechada
    }

    // Manda a bola para o inimigo mais próximo, maior e mais forte
    void Return(int stacks)
    {
        returned = true;
        damage += stacks;
        transform.localScale *= 1f + 0.25f * stacks;

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        Vector2 velocity = -rb.linearVelocity;
        float best = float.MaxValue;

        foreach (GameObject e in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            Vector2 to = e.GetComponent<Collider2D>().bounds.center - transform.position;
            if (to.magnitude >= best) continue;
            best = to.magnitude;
            velocity = to.normalized * rb.linearVelocity.magnitude * 1.5f;
        }

        rb.gravityScale = 0f;
        rb.linearVelocity = velocity;
    }

    // Desenha uma bola amarela com uma estrela vermelha no centro
    static Sprite Fallback()
    {
        if (fallback != null) return fallback;

        int n = 32;
        Texture2D tex = new Texture2D(n, n);
        tex.filterMode = FilterMode.Point;

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = x - n / 2f + 0.5f;
                float dy = y - n / 2f + 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                Color c = new Color(0f, 0f, 0f, 0f);
                if (r < 15.5f) c = new Color(0.1f, 0.05f, 0.02f);          // contorno
                if (r < 13.5f) c = new Color(1f, 0.8f, 0.1f);              // amarelo
                if (r < 6f) c = new Color(0.85f, 0.1f, 0.1f);              // vermelho no centro
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();

        fallback = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);   // 1 unidade de largura
        return fallback;
    }
}
