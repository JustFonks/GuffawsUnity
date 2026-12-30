using UnityEngine;
using UnityEngine.InputSystem;

// Parry: clique direito. Se o golpe chegar dentro da janela, não levas dano.
public class PlayerParry : MonoBehaviour
{
    public float window = 0.25f;     // quanto tempo o parry está ativo (segundos)
    public float cooldown = 0.8f;    // tempo mínimo entre parries (evita spam)

    [HideInInspector] public int juggler;   // Reflexao: 0 = não devolves bolas

    private Movement movement;
    private Animator anim;
    private float activeUntil;
    private float nextParry;

    void Start()
    {
        movement = GetComponent<Movement>();
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !movement.canMove) return;

        if (mouse.rightButton.wasPressedThisFrame && Time.time >= nextParry)
        {
            activeUntil = Time.time + window;
            nextParry = Time.time + cooldown;
            anim.SetTrigger("Parry");
            Sons.Tocar("parry_gesto");
        }
    }

    // Chamado pelo Health antes de tirar vida. Verdadeiro = golpe bloqueado.
    public bool TryBlock()
    {
        if (Time.time > activeUntil) return false;

        nextParry = Time.time;   // acertaste no tempo: podes fazer outro parry logo
        Sons.Tocar("parry");
        if (Notificacao.Instance != null) Notificacao.Instance.Mostrar("PARRY!", Color.cyan);
        return true;
    }
}
