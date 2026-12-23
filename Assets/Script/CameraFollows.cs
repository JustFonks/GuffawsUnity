using UnityEngine;

public class CameraFollows : MonoBehaviour
{
    public Transform target; // o jogador
    public Collider2D roomBounds; // a caixa que cobre a sala

    private Camera cam;

    // Tremor de câmara: CameraFollows.Shake(força, duração) a partir de qualquer script
    private static float shakeAmount;
    private static float shakeTime;
    private static float shakeLeft;

    public static void Shake(float amount, float time)
    {
        shakeAmount = amount;
        shakeTime = Mathf.Max(time, 0.01f);
        shakeLeft = time;
    }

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

        // Tremor (diminui até parar)
        if (shakeLeft > 0f)
        {
            shakeLeft -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(shakeLeft / shakeTime);
            x += Random.Range(-1f, 1f) * shakeAmount * k;
            y += Random.Range(-1f, 1f) * shakeAmount * k;
        }

        transform.position = new Vector3(x, y, transform.position.z);
    }
}
