using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    public int damage = 1;
    public float range = 1.2f;          // alcance do ataque à frente do jogador
    public float attackHeight = 2f;     // altura do ataque acima dos pés
    public float radius = 0.8f;         // tamanho da zona de ataque
    public float cooldown = 0.4f;       // tempo mínimo entre ataques
    public Movement movement;           // para não atacar durante popups

    // Stats já com o Gift aplicado
    public int FinalDamage { get { return Mathf.RoundToInt(damage * GuffawGifts.Current.damageMult) + GuffawGifts.Current.damageBonus; } }
    public float FinalRange { get { return range * GuffawGifts.Current.reachMult; } }
    public float FinalRadius { get { return radius * GuffawGifts.Current.reachMult; } }
    public float FinalCooldown { get { return cooldown * GuffawGifts.Current.cooldownMult; } }

    private float nextAttack;
    private float facing = 1f;          // 1 = direita, -1 = esquerda

    private Animator anim;
    void Start()
    {
        anim = GetComponent<Animator>();
    }
    void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb == null || mouse == null) return;
        if (!movement.canMove) return;

        // Guarda para que lado o jogador está virado (A/D)
        if (kb.aKey.isPressed) facing = -1f;
        if (kb.dKey.isPressed) facing = 1f;

        if (mouse.leftButton.wasPressedThisFrame && !movement.canMove)
            Debug.Log("[JOGADOR] Clique ignorado: o movimento está bloqueado (popup aberto?).");

        if (mouse.leftButton.wasPressedThisFrame && Time.time >= nextAttack)
        {
            nextAttack = Time.time + FinalCooldown;
            Attack();
        }
    }

    void Attack()
    {
        anim.SetTrigger("Attack");
        Sons.Tocar("soco");
        // Zona à frente do jogador, para o lado em que está virado
        Vector2 point = (Vector2)transform.position + new Vector2(facing * FinalRange, attackHeight);
        Debug.Log("[JOGADOR] Atacou. Zona em " + point + " com raio " + FinalRadius);

        // Dado Viciado (12 lados): 1-4 = dano x4 (1 em 3), 5-7 = azar (1 em 4), 8-12 = normal
        int roll = GuffawGifts.Current.dado ? Random.Range(1, 13) : 0;
        int dano = (roll >= 1 && roll <= 4) ? FinalDamage * 4 : FinalDamage;

        bool acertou = false;

        foreach (var hit in Physics2D.OverlapCircleAll(point, FinalRadius))
        {

            if (hit.CompareTag("Enemy"))
            {
                Health h = hit.GetComponent<Health>();
                if (h == null)
                {
                    Debug.LogWarning("[JOGADOR] " + hit.name + " tem a tag Enemy mas NÃO tem o script Health!");
                    continue;
                }

                h.TakeDamage(dano);
                Debug.Log("[JOGADOR] Deu " + dano + " de dano a " + hit.name);
                acertou = true;
            }
        }

        if (acertou) Sons.Tocar("acerto");
        if (!acertou) Debug.Log("[JOGADOR] O ataque não acertou em nenhum inimigo.");

        // O azar do dado só conta se acertaste, e nunca te mata
        if (acertou && roll >= 5 && roll <= 7)
        {
            Health eu = GetComponent<Health>();
            if (eu.Current > 1) eu.TakeDamage(1, "Dado Viciado");
        }

    }

    // Mostra a zona de ataque na vista de Scene (para ajustar o alcance)
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + new Vector3(facing * FinalRange, attackHeight, 0f), FinalRadius);
    }
}