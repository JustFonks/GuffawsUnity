using UnityEngine;
using UnityEngine.InputSystem;

public class Movement : MonoBehaviour
{
    public float speed = 6f;
    public float intervaloPasso = 0.60f;   // segundos entre passos

    public float jumpSpeed = 8f;

    public float gravity = 3f;       // gravidade a subir
    public float fallGravity = 5f;   // gravidade a cair (mais forte)

    public LayerMask groundLayer;
    public bool canMove = true;
    private bool pousado = true;

    // Stats já com o Gift aplicado
    public float FinalSpeed { get { return speed * GuffawGifts.Current.speedMult; } }
    public float FinalJump { get { return jumpSpeed * GuffawGifts.Current.jumpMult; } }

    private Rigidbody2D rb;
    private Collider2D col;

    private Animator anim;
    private SpriteRenderer sr;
    private float proximoPasso;
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        anim.SetBool("Grounded", col.IsTouchingLayers(groundLayer));
        anim.SetFloat("VelY", rb.linearVelocity.y);

        bool noChao = col.IsTouchingLayers(groundLayer) && rb.linearVelocity.y <= 0.1f;
        if (noChao && !pousado) Sons.Tocar(Sons.relva ? "queda_relva" : "queda_madeira");
        pousado = noChao;

        if (!canMove)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.SetFloat("Speed", 0f);
            return;
        }

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        float x = 0f;
        if (kb.aKey.isPressed) x -= 1f;
        if (kb.dKey.isPressed) x += 1f;

        float y = rb.linearVelocity.y;
        if (kb.spaceKey.wasPressedThisFrame && col.IsTouchingLayers(groundLayer) && rb.linearVelocity.y <= 0.1f)
            y = jumpSpeed * GuffawGifts.Current.jumpMult;
        if (kb.spaceKey.wasPressedThisFrame && y > rb.linearVelocity.y) Sons.Tocar(Sons.relva ? "salto_relva" : "salto_madeira");
        if (kb.spaceKey.wasReleasedThisFrame && y > 0f) y *= 0.5f;
        rb.gravityScale = (y < 0f) ? fallGravity : gravity;

        rb.linearVelocity = new Vector2(x * FinalSpeed, y);

        anim.SetFloat("Speed", Mathf.Abs(x));
        if (x != 0) sr.flipX = x < 0;
        if (x != 0 && col.IsTouchingLayers(groundLayer) && Time.time >= proximoPasso) { Sons.Passo(); proximoPasso = Time.time + intervaloPasso; }
    }
}