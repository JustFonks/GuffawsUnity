using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Aviso no canto quando o jogador ganha uma folha do Logbook.
public class LogbookAviso : MonoBehaviour
{
    // Chamado pelo RunManager a cada loop
    public static void RegistarLoop(int loop)
    {
        int recorde = RunStats.BestLoop;
        if (loop <= recorde) return;                 // já tinhas estas folhas

        foreach (Logbook.Entrada e in Logbook.Todas)
        {
            if (e.loops > recorde && e.loops <= loop)
                new GameObject("LogbookAviso").AddComponent<LogbookAviso>().titulo = e.titulo;
        }

        PlayerPrefs.SetInt("best_loop", loop);
        PlayerPrefs.Save();
    }

    private string titulo;

    IEnumerator Start()
    {
        Canvas canvas = UIKit.MakeCanvas("Canvas", 90, transform, false);
        Vector2 canto = new Vector2(1f, 0f);

        Image caixa = UIKit.Img("Caixa", canvas.transform, new Color(0.87f, 0.8f, 0.64f));
        RectTransform rt = caixa.rectTransform;
        UIKit.Place(rt, canto, canto, new Vector2(500f, 30f), new Vector2(440f, 110f));

        TextMeshProUGUI texto = UIKit.Label(caixa.transform, "NOVA FOLHA NO LOGBOOK\n" + titulo,
            28f, new Color(0.15f, 0.08f, 0.05f), TextAlignmentOptions.Center, true);
        UIKit.Stretch(texto.rectTransform, 10f);

        // entra (0.3s), fica (3.5s), sai (0.3s). Funciona com o jogo parado.
        for (float t = 0f; t < 4.1f; t += Time.unscaledDeltaTime)
        {
            float visivel = Mathf.Clamp01(Mathf.Min(t / 0.3f, (4.1f - t) / 0.3f));
            rt.anchoredPosition = new Vector2(Mathf.Lerp(500f, -30f, visivel), 30f);
            yield return null;
        }

        Destroy(gameObject);
    }
}
