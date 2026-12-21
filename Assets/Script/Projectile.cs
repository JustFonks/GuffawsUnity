using UnityEngine;

// A bola que o Sacker atira. É criada por código (não precisas de prefab).
public class Projectile : MonoBehaviour
{
    private int damage;
    private string source;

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
        if (other.CompareTag("Enemy")) return;     // não bate nos outros inimigos

        if (other.CompareTag("Player"))
        {
            Health h = other.GetComponent<Health>();
            if (h != null) h.TakeDamage(damage, source);
        }

        Destroy(gameObject);   // bateu no jogador, no chão, numa parede ou numa porta fechada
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
