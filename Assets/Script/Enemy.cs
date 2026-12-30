using System.Collections;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public float patrolSpeed = 1.5f;
    public float chaseSpeed = 3f;
    public float patrolDistance = 3f;    // quanto anda para cada lado a partir do ponto inicial
    public float detectRange = 5f;       // distância a que vê o jogador
    public float attackRange = 1f;       // distância a que ataca
    public int damage = 1;
    public float attackCooldown = 0.5f;  // pausa depois de cada ataque

    [Header("Ataque")]
    public float windupTime = 0.5f;      // aviso antes de bater
    public float lungeTime = 0.15f;      // duração do avanço
    public float lungeDistance = 3.5f;   // quanto o inimigo avança no golpe (em unidades)
    public Color attackColor = new Color(1f, 0.9f, 0.2f);   // brilho amarelo/dourado (diferente do vermelho do dano)

    [Header("Direção")]
    public bool artFacesRight = true;    // liga se o desenho do inimigo olha para a DIREITA; desliga se olha para a ESQUERDA
    public float faceDeadZone = 0.3f;    // abaixo desta distância em X o inimigo não vira (evita piscar)

    protected Rigidbody2D rb;
    protected SpriteRenderer sr;
    protected Transform player;
    protected Vector2 startPos;
    protected float dir = 1f;              // direção da patrulha
    protected float nextAttack;
    protected bool attacking;
    protected Color baseColor;
    protected string lastState = "";

    protected virtual void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        baseColor = sr.color;
        startPos = transform.position;
        player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    protected virtual void Update()
    {
        if (attacking) return;   // durante o ataque, quem manda é a corrotina

        float distance = Mathf.Abs(player.position.x - transform.position.x);
        float toPlayer = DirectionToPlayer();

        if (distance <= attackRange && SameHeight())
        {
            SetState("ATACAR", distance);
            Face(toPlayer);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (Time.time >= nextAttack) StartCoroutine(Attack(toPlayer));
        }
        else if (distance <= detectRange)
        {
            SetState("PERSEGUIR", distance);
            Face(toPlayer);
            rb.linearVelocity = new Vector2(toPlayer * chaseSpeed, rb.linearVelocity.y);
        }
        else
        {
            SetState("PATRULHAR", distance);
            if (transform.position.x > startPos.x + patrolDistance) dir = -1f;
            if (transform.position.x < startPos.x - patrolDistance) dir = 1f;
            Face(dir);
            rb.linearVelocity = new Vector2(dir * patrolSpeed, rb.linearVelocity.y);
        }
    }

    IEnumerator Attack(float d)
    {
        attacking = true;

        // 1. Aviso: pisca em amarelo/dourado e recua um pouco (continua a seguir o lado do jogador)
        float t = 0f;
        while (t < windupTime)
        {
            d = DirectionToPlayer();   // se o jogador passar para o outro lado, o inimigo acompanha
            Face(d);

            sr.color = (Mathf.FloorToInt(t / 0.1f) % 2 == 0) ? attackColor : baseColor;
            rb.linearVelocity = new Vector2(-d * 0.8f, rb.linearVelocity.y);
            t += Time.deltaTime;
            yield return null;
        }

        // 2. Golpe: a direção fica bloqueada; avança lungeDistance unidades durante lungeTime
        sr.color = attackColor;
        Sons.Tocar("mimed_ataque");
        float lungeSpeed = lungeDistance / lungeTime;
        rb.linearVelocity = new Vector2(d * lungeSpeed, rb.linearVelocity.y);
        float dx = Mathf.Abs(player.position.x - transform.position.x);
        if (dx <= attackRange * 1.3f && SameHeight()) player.GetComponent<Health>()?.TakeDamage(damage, name);
        Debug.Log("[INIMIGO] " + name + " atacou o jogador.");
        yield return new WaitForSeconds(lungeTime);

        // 3. Recuperação: pára e volta à cor normal
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        sr.color = baseColor;
        yield return new WaitForSeconds(0.3f);

        nextAttack = Time.time + attackCooldown;
        attacking = false;
    }

    // Verdadeiro se o jogador está mais ou menos à mesma altura que o inimigo
    protected bool SameHeight()
    {
        float mine = GetComponent<Collider2D>().bounds.min.y;
        float theirs = player.GetComponent<Collider2D>().bounds.min.y;
        return Mathf.Abs(theirs - mine) < 1.5f;
    }

    // Para que lado o inimigo está virado neste momento (1 = direita, -1 = esquerda)
    protected float CurrentFacing()
    {
        bool facingRight = artFacesRight ? !sr.flipX : sr.flipX;
        return facingRight ? 1f : -1f;
    }

    // Direção (-1 ou 1) para o jogador. Se estiver quase na mesma posição em X,
    // mantém a direção atual em vez de alternar a cada frame.
    protected float DirectionToPlayer()
    {
        float dx = player.position.x - transform.position.x;
        if (Mathf.Abs(dx) < faceDeadZone) return CurrentFacing();
        return Mathf.Sign(dx);
    }

    // Vira o sprite para o lado d (1 = direita, -1 = esquerda), tendo em conta para onde o desenho olha
    protected void Face(float d)
    {
        bool wantRight = d > 0f;
        sr.flipX = artFacesRight ? !wantRight : wantRight;
    }

    // Só escreve na Console quando o estado muda (patrulhar -> perseguir -> atacar)
    protected void SetState(string state, float distance)
    {
        if (state == lastState) return;
        lastState = state;
        Debug.Log("[INIMIGO] " + name + " passou a " + state + " (distância: " + distance.ToString("F1") + ")");
    }
}
