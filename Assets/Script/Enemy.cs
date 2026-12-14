using UnityEngine;

public class Enemy : MonoBehaviour
{
    public float patrolSpeed = 1.5f;
    public float chaseSpeed = 3f;
    public float patrolDistance = 3f;    // quanto anda para cada lado a partir do ponto inicial
    public float detectRange = 5f;       // distância a que vê o jogador
    public float attackRange = 1f;       // distância a que ataca
    public int damage = 1;
    public float attackCooldown = 1f;

    private Rigidbody2D rb;
    private Transform player;
    private Vector2 startPos;
    private float dir = 1f;              // direção da patrulha
    private float nextAttack;
    private string lastState = "";       // só para o debug: evita escrever a mesma mensagem em todos os frames

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        startPos = transform.position;
        player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Update()
    {
        float distance = Mathf.Abs(player.position.x - transform.position.x);

        if (distance <= attackRange)
        {
            SetState("ATACAR", distance);

            // Perto: pára e ataca
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                Debug.Log("[INIMIGO] " + name + " atacou o jogador.");
                player.GetComponent<Health>()?.TakeDamage(damage);
            }
        }
        else if (distance <= detectRange)
        {
            SetState("PERSEGUIR", distance);

            // Viu o jogador: persegue
            float d = Mathf.Sign(player.position.x - transform.position.x);
            rb.linearVelocity = new Vector2(d * chaseSpeed, rb.linearVelocity.y);
        }
        else
        {
            SetState("PATRULHAR", distance);

            // Não vê ninguém: patrulha à volta do ponto inicial
            if (transform.position.x > startPos.x + patrolDistance) dir = -1f;
            if (transform.position.x < startPos.x - patrolDistance) dir = 1f;
            rb.linearVelocity = new Vector2(dir * patrolSpeed, rb.linearVelocity.y);
        }
    }

    // Só escreve na Console quando o estado muda (patrulhar -> perseguir -> atacar)
    void SetState(string state, float distance)
    {
        if (state == lastState) return;
        lastState = state;
        Debug.Log("[INIMIGO] " + name + " passou a " + state + " (distância: " + distance.ToString("F1") + ")");
    }
}