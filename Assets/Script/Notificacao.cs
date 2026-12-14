using UnityEngine;
using TMPro;

public class Notificacao : MonoBehaviour
{
    public static Notificacao Instance;

    public float tempoVisivel = 1f;   // segundos com o texto bem visível
    public float tempoFade = 2f;      // segundos a desaparecer

    private TextMeshProUGUI texto;
    private float timer = 999f;       // começa "já terminado"

    void Awake()
    {
        Instance = this;
        texto = GetComponent<TextMeshProUGUI>();
        texto.alpha = 0f;
    }

    public void Mostrar(string mensagem, Color cor)
    {
        texto.text = mensagem;
        texto.color = cor;
        timer = 0f;
    }

    void Update()
    {
        timer += Time.deltaTime;

        if (timer < tempoVisivel)
            texto.alpha = 1f;
        else
            texto.alpha = Mathf.Clamp01(1f - (timer - tempoVisivel) / tempoFade);
    }
}