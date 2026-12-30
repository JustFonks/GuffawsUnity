using System.Collections;
using UnityEngine;

// Inimigo de longe: mantém distância e atira bolas. Herda tudo do Enemy (vida, patrulha, direção),
// por isso as salas de combate e os loops tratam dele como qualquer outro inimigo.
public class Sacker : Enemy
{
    [Header("Sacker")]
    public Sprite ballSprite;                 // desenho da bola (vazio = usa uma bola amarela simples)
    public float ballScale = 0.5f;            // tamanho da bola
    public float ballSpeed = 9f;              // velocidade da bola (mais baixo = mais fácil de desviar)
    public float ballGravity = 0f;            // 0 = linha reta; 0.5 = faz uma pequena curva
    public float throwRange = 10f;            // a partir desta distância começa a atirar
    public float keepDistance = 6f;           // distância a que gosta de ficar do jogador
    public float throwCooldown = 2f;          // pausa entre lançamentos
    public float throwWindup = 0.5f;          // aviso (pisca) antes de atirar
    public Vector2 handOffset = new Vector2(0.6f, 1.2f);   // de onde sai a bola, relativo ao inimigo
    public float aimHeight = 0.5f;            // aponta um pouco acima dos pés do jogador

    protected override void Update()
    {
        if (attacking) return;   // durante o lançamento, quem manda é a corrotina

        float distance = Mathf.Abs(player.position.x - transform.position.x);
        float toPlayer = DirectionToPlayer();

        if (distance <= throwRange)
        {
            SetState("ATIRAR", distance);
            Face(toPlayer);

            // Fica à distância certa: recua se estás perto, aproxima-se se estás longe
            float move = 0f;
            if (distance < keepDistance - 1f) move = -toPlayer;
            else if (distance > keepDistance + 1f) move = toPlayer;
            rb.linearVelocity = new Vector2(move * chaseSpeed, rb.linearVelocity.y);

            if (Time.time >= nextAttack) StartCoroutine(Throw());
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

    IEnumerator Throw()
    {
        attacking = true;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        // 1. Aviso: pisca e continua a olhar para o jogador
        float t = 0f;
        while (t < throwWindup)
        {
            Face(DirectionToPlayer());
            sr.color = (Mathf.FloorToInt(t / 0.1f) % 2 == 0) ? attackColor : baseColor;
            t += Time.deltaTime;
            yield return null;
        }
        sr.color = baseColor;

        // 2. Lançamento: a bola sai da mão e voa na direção onde o jogador está agora
        float d = DirectionToPlayer();
        Face(d);

        Vector3 origin = HandPosition(d);
        Vector3 target = player.position + Vector3.up * aimHeight;
        Vector2 velocity = ((Vector2)(target - origin)).normalized * ballSpeed;

        Sons.Tocar("sacker_bola");
        Projectile.Spawn(ballSprite, sr.sharedMaterial, origin, velocity, damage, name, ballScale, ballGravity, transform.parent);

        // 3. Recuperação
        yield return new WaitForSeconds(0.3f);
        nextAttack = Time.time + throwCooldown;
        attacking = false;
    }

    Vector3 HandPosition(float d)
    {
        Vector3 s = transform.lossyScale;
        return transform.position + new Vector3(d * handOffset.x * Mathf.Abs(s.x), handOffset.y * Mathf.Abs(s.y), 0f);
    }

    // Na vista de Scene mostra de onde sai a bola (para ajustares o Hand Offset)
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(HandPosition(1f), 0.2f);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, throwRange);
    }
}
