using UnityEngine;

public class CameraFollows : MonoBehaviour
{
    public Transform target; // o jogador
    public Collider2D roomBounds; // a caixa que cobre a sala

    private Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    // LateUpdate corre depois do movimento do jogador, por isso a câmara não treme
    void LateUpdate()
    {
        if (target == null || roomBounds == null) return;

        Bounds b = roomBounds.bounds;
        float halfH = cam.orthographicSize;     // metade da altura visível
        float halfW = halfH * cam.aspect;       // metade da largura visível

        // Segue o jogador, mas sem deixar a câmara sair da sala
        float x = Mathf.Clamp(target.position.x, b.min.x + halfW, b.max.x - halfW);
        float y = Mathf.Clamp(target.position.y, b.min.y + halfH, b.max.y - halfH);

        // Se a sala for mais pequena que o ecrã, centra a câmara na sala
        if (b.size.x < halfW * 2f) x = b.center.x;
        if (b.size.y < halfH * 2f) y = b.center.y;

        transform.position = new Vector3(x, y, transform.position.z);
    }
}