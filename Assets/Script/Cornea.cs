using System.Collections;
using UnityEngine;

// Cornea: uma jester de cartão. Enquanto olhas para ela é só um boneco (parada e imune).
// Quando viras as costas, aproxima-se. Só lhe podes bater quando ela "acorda".
public class Cornea : Enemy
{
    [Header("Cornea")]
    public float patience = 3f;       // segundos a olhar para ela até perder a paciência
    public float awakeTime = 1.5f;    // tempo que fica acordada depois disso
    public float recoveryTime = 0.8f; // depois de atacar fica vulnerável
    public float stunTime = 2f;       // atordoada se fizeres parry
    public Color stunColor = new Color(0.5f, 0.7f, 1f);

    private Health health;
    private SpriteRenderer playerSr;
    private float watched;            // há quanto tempo estás a olhar
    private float awakeUntil;
    private float proximoSom;

    // Valores iniciais quando adicionas o componente no editor
    void Reset()
    {
        chaseSpeed = 4.5f;
        detectRange = 14f;
        attackRange = 2f;
        lungeDistance = 2f;
        windupTime = 0.6f;
        attackCooldown = 1f;
    }

    protected override void Start()
    {
        base.Start();
        health = GetComponent<Health>();
        playerSr = player.GetComponent<SpriteRenderer>();
    }

    // Verdadeiro se o jogador está virado para a Cornea
    bool PlayerIsLooking()
    {
        float facing = playerSr.flipX ? -1f : 1f;
        return (transform.position.x - player.position.x) * facing > 0f;
    }

    protected override void Update()
    {
        if (attacking) return;

        float distance = Mathf.Abs(player.position.x - transform.position.x);
        bool awake = Time.time < awakeUntil;
        bool frozen = !awake && (distance > detectRange || PlayerIsLooking());

        health.invulnerable = frozen;

        if (frozen)
        {
            SetState("CARTÃO", distance);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            if (distance <= detectRange) watched += Time.deltaTime;
            if (watched >= patience)
            {
                watched = 0f;
                awakeUntil = Time.time + awakeTime;
            }
            return;
        }

        watched = 0f;
        float toPlayer = DirectionToPlayer();
        Face(toPlayer);

        if (distance > attackRange || !SameHeight())
        {
            SetState("APROXIMAR", distance);
            if (Time.time >= proximoSom) { Sons.Tocar("cornea_mexe"); proximoSom = Time.time + 0.3f; }
            rb.linearVelocity = new Vector2(toPlayer * chaseSpeed, rb.linearVelocity.y);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (Time.time >= nextAttack) StartCoroutine(Strike());
        }
    }

    IEnumerator Strike()
    {
        attacking = true;
        health.invulnerable = false;   // a partir daqui já não se pode esconder

        // 1. Aviso
        float t = 0f;
        while (t < windupTime)
        {
            Face(DirectionToPlayer());
            sr.color = (Mathf.FloorToInt(t / 0.1f) % 2 == 0) ? attackColor : baseColor;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            t += Time.deltaTime;
            yield return null;
        }
        sr.color = baseColor;

        // 2. Golpe
        Sons.Tocar("cornea_ataque");
        float d = DirectionToPlayer();
        rb.linearVelocity = new Vector2(d * lungeDistance / lungeTime, rb.linearVelocity.y);

        bool parried = false;
        if (Mathf.Abs(player.position.x - transform.position.x) <= attackRange * 1.3f && SameHeight())
        {
            Health target = player.GetComponent<Health>();
            target.TakeDamage(damage, name);
            parried = target.Parried;
        }

        yield return new WaitForSeconds(lungeTime);
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        // 3. Vulnerável (mais tempo e azul se levou parry)
        float wait = parried ? stunTime : recoveryTime;
        for (float s = 0f; s < wait; s += Time.deltaTime)
        {
            if (parried) sr.color = stunColor;
            yield return null;
        }

        sr.color = baseColor;
        nextAttack = Time.time + attackCooldown;
        attacking = false;
    }
}
