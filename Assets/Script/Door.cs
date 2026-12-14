using UnityEngine;

public class Door : MonoBehaviour
{
    public Transform player;          // arrastem o Player para aqui
    public float margin = 1.5f;       // distância além da porta a partir da qual ela fecha

    // Opcionais: mudar a câmara para a sala seguinte quando a porta fecha
    public CameraFollows cam;
    public Collider2D nextRoomBounds;

    private bool isOpen;
    private bool sealedForever;
    private float entrySide;          // lado da porta de onde o jogador veio (-1 ou 1)

    private Color originalColor;

    void Awake()
    {
        originalColor = GetComponent<SpriteRenderer>().color;  
    }

    public void Open()
    {
        if (sealedForever) return;

        isOpen = true;
        // Guarda de que lado da porta o jogador está agora (o lado da sala que acabou de resolver)
        entrySide = Mathf.Sign(player.position.x - transform.position.x);

        GetComponent<Collider2D>().enabled = false;           // deixa o jogador passar
        GetComponent<SpriteRenderer>().color = Color.green;   // feedback visual
    }

    void Update()
    {
        if (!isOpen || sealedForever) return;

        // Distância do jogador à porta, com sinal (positivo = lado de entrada)
        float side = (player.position.x - transform.position.x) * entrySide;

        // Passou para o outro lado e já está afastado da porta: fecha para sempre
        if (side < -margin)
        {
            sealedForever = true;
            isOpen = false;
            GetComponent<Collider2D>().enabled = true;             // volta a bloquear
            GetComponent<SpriteRenderer>().color = originalColor;

            // Se já houver sala seguinte, a câmara passa a mostrá-la
            if (cam != null && nextRoomBounds != null)
                cam.roomBounds = nextRoomBounds;
        }
    }
}