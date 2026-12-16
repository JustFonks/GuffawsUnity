using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    public int damage = 1;
    public float range = 1.2f;          // alcance do ataque à frente do jogador
    public float radius = 0.8f;         // tamanho da zona de ataque
    public float cooldown = 0.4f;       // tempo mínimo entre ataques
    public Movement movement;           // para não atacar durante popups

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
            nextAttack = Time.time + cooldown;
            Attack();
        }
    }

    void Attack()
    {
        anim.SetTrigger("Attack");
        // Zona à volta do jogador (acerta nos dois lados)
        Vector2 point = transform.position;
        Debug.Log("[JOGADOR] Atacou. Zona em " + point + " com raio " + radius);

        bool acertou = false;

        foreach (var hit in Physics2D.OverlapCircleAll(point, radius))
        {
            // Mostra tudo o que o círculo apanhou, para perceber o que está dentro da zona
            Debug.Log("[JOGADOR] Zona apanhou: " + hit.name + " (tag: " + hit.tag + ")");

            if (hit.CompareTag("Enemy"))
            {
                Health h = hit.GetComponent<Health>();
                if (h == null)
                {
                    Debug.LogWarning("[JOGADOR] " + hit.name + " tem a tag Enemy mas NÃO tem o script Health!");
                    continue;
                }

                h.TakeDamage(damage);
                Debug.Log("[JOGADOR] Deu " + damage + " de dano a " + hit.name);
                acertou = true;
            }
        }

        if (!acertou) Debug.Log("[JOGADOR] O ataque não acertou em nenhum inimigo.");

    }

    // Mostra a zona de ataque na vista de Scene (para ajustar o alcance)
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.right * facing * range, radius);
    }
}