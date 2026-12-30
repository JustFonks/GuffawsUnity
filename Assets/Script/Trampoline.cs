using UnityEngine;

// Lança o jogador quando aterra em cima, e os inimigos quando passam por lá
public class Trampoline : MonoBehaviour
{
    public float force = 21f;        // força para o jogador
    public float enemyForce = 13f;   // força para os inimigos

    private Transform player;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        if (other.gameObject.CompareTag("Player")) Sons.Tocar("trampolim");
        if (other.gameObject.CompareTag("Player")) Launch(other.rigidbody, force);
    }

    // Os inimigos entram de lado, por isso procura-os numa zona por cima
    void FixedUpdate()
    {
        Vector2 center = (Vector2)transform.position + Vector2.up * 0.4f;
        Vector2 size = new Vector2(transform.lossyScale.x, 1f);

        foreach (Collider2D c in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            if (!c.CompareTag("Enemy")) continue;
            if (c.GetComponent<Health>().invulnerable) continue;   // Cornea em cartão
            if (player.position.y - c.bounds.min.y < 1.5f) continue;   // só se estiveres mais acima

            Rigidbody2D rb = c.GetComponent<Rigidbody2D>();
            if (Mathf.Abs(rb.linearVelocity.y) < 0.1f) Launch(rb, enemyForce);
        }
    }

    void Launch(Rigidbody2D rb, float f)
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, f);
    }
}
