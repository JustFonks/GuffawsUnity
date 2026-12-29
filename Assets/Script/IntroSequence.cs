using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Intro: uma imagem, uma faixa de áudio e várias falas.
[System.Serializable]
public class IntroShot
{
    public Sprite image;
    public AudioClip audio;                 // uma faixa por imagem (pode ficar vazio)
    [TextArea(2, 4)] public string[] lines; // as falas, por ordem
    public bool slowZoom = true;            // aproximação lenta da imagem
}

// A cena "Intro" (antes do menu principal). Toca sempre ao abrir o jogo.
// Avançar fala: Espaço, Enter ou clique. Saltar tudo: manter Esc.
public class IntroSequence : MonoBehaviour
{
    public IntroShot[] shots;
    public string nextScene = "Main_Menu";

    [Header("Tempos")]
    public float crossfade = 0.8f;          // transição entre imagens
    public float charsPerSecond = 35f;      // velocidade da escrita
    public float lineHold = 1.5f;           // pausa depois de cada fala (+ um pouco por letra)
    public float skipHoldTime = 0.8f;       // tempo a manter Esc para saltar

    [Header("Aspeto")]
    [Range(0f, 1f)] public float volume = 1f;
    public float zoomAmount = 0.06f;        // quanto a imagem se aproxima (6%)
    public float zoomSeconds = 20f;         // em quanto tempo
    public float audioFadeOut = 1.5f;       // fade out no fim de cada faixa quando ela acaba sozinha

    [Header("Caixa de diálogo")]
    public Sprite boxSprite;            // vazio = caixa preta de sempre
    public float boxHeight = 200f;
    public float textPadding = 30f;

    private Image[] layers = new Image[2];
    private int front;
    private Image blackOverlay;
    private GameObject dialogueBox;
    private TextMeshProUGUI dialogueText;
    private TextMeshProUGUI nextHint;
    private TextMeshProUGUI skipLabel;
    private Image skipBar;

    private AudioSource[] sources = new AudioSource[2];
    private int frontSource;

    private float shotTime;
    private bool zooming;
    private float skipHeld;
    private bool finishing;
    private bool advanceReady;

    void Awake()
    {
        Time.timeScale = 1f;
    }

    void Start()
    {
        volume *= GameSettings.Musica;
        Build();
        StartCoroutine(Play());
    }

    // ---------- Interface (tudo criado por código) ----------

    void Build()
    {
        Canvas canvas = UIKit.MakeCanvas("IntroCanvas", 200, null, false);
        Transform root = canvas.transform;

        Image bg = UIKit.Img("Fundo", root, Color.black);
        UIKit.Stretch(bg.rectTransform, 0f);

        for (int i = 0; i < 2; i++)
        {
            Image im = UIKit.Img("Imagem" + i, root, new Color(1f, 1f, 1f, 0f));
            UIKit.Stretch(im.rectTransform, 0f);
            im.preserveAspect = true;
            layers[i] = im;
        }

        // caixa de diálogo
        Image box = UIKit.Img("Dialogo", root, new Color(0f, 0f, 0f, 0.7f));
        RectTransform br = box.rectTransform;
        br.anchorMin = new Vector2(0.08f, 0f);
        br.anchorMax = new Vector2(0.92f, 0f);
        br.pivot = new Vector2(0.5f, 0f);
        br.anchoredPosition = new Vector2(0f, 40f);
        br.sizeDelta = new Vector2(0f, boxHeight);
        dialogueBox = box.gameObject;

        if (boxSprite != null)
        {
            box.sprite = boxSprite;
            box.color = Color.white;
            box.type = Image.Type.Sliced;
        }

        dialogueText = UIKit.Label(box.transform, "", 38f, Color.white, TextAlignmentOptions.TopLeft, false);
        UIKit.Stretch(dialogueText.rectTransform, textPadding);
        dialogueText.textWrappingMode = TextWrappingModes.Normal;

        nextHint = UIKit.Label(box.transform, ">>", 34f, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.BottomRight, true);
        UIKit.Stretch(nextHint.rectTransform, 20f);
        nextHint.gameObject.SetActive(false);
        dialogueBox.SetActive(false);

        // dica de saltar (canto superior direito)
        Vector2 tr = new Vector2(1f, 1f);
        skipLabel = UIKit.Label(root, "ESC (manter) para saltar", 26f, new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.TopRight, false);
        UIKit.Place(skipLabel.rectTransform, tr, tr, new Vector2(-30f, -24f), new Vector2(500f, 40f));

        Image barBack = UIKit.Img("SaltarFundo", root, new Color(1f, 1f, 1f, 0.15f));
        UIKit.Place(barBack.rectTransform, tr, tr, new Vector2(-30f, -66f), new Vector2(220f, 6f));
        skipBar = UIKit.Img("SaltarBarra", barBack.transform, new Color(1f, 1f, 1f, 0.9f));
        SetSkipBar(0f);

        // preto por cima de tudo (para os fades de entrada e saída)
        blackOverlay = UIKit.Img("Preto", root, Color.black);
        UIKit.Stretch(blackOverlay.rectTransform, 0f);
        blackOverlay.raycastTarget = false;

        for (int i = 0; i < 2; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
            sources[i].loop = false;
        }
    }

    void SetSkipBar(float ratio)
    {
        RectTransform rt = skipBar.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // ---------- Entrada ----------

    bool Advance()
    {
        bool key = Keyboard.current != null &&
                   (Keyboard.current.spaceKey.wasPressedThisFrame ||
                    Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.numpadEnterKey.wasPressedThisFrame);
        bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        return key || click;
    }

    void Update()
    {
        shotTime += Time.unscaledDeltaTime;

        // aproximação lenta da imagem da frente
        if (zooming)
        {
            float k = Mathf.Clamp01(shotTime / zoomSeconds);
            layers[front].rectTransform.localScale = Vector3.one * (1f + zoomAmount * k);
        }

        // manter Esc para saltar tudo
        if (!finishing && Keyboard.current != null && Keyboard.current.escapeKey.isPressed)
        {
            skipHeld += Time.unscaledDeltaTime;
            SetSkipBar(skipHeld / skipHoldTime);
            if (skipHeld >= skipHoldTime)
            {
                StopAllCoroutines();
                StartCoroutine(Finish());
            }
        }
        else
        {
            skipHeld = 0f;
            SetSkipBar(0f);
        }
    }

    // ---------- Sequência ----------

    IEnumerator Play()
    {
        yield return StartCoroutine(Fade(blackOverlay, 1f, 0f, 1f));

        if (shots != null)
        {
            foreach (IntroShot shot in shots)
                yield return StartCoroutine(PlayShot(shot));
        }

        yield return StartCoroutine(Finish());
    }

    IEnumerator PlayShot(IntroShot shot)
    {
        dialogueBox.SetActive(false);

        // imagem nova por cima da antiga (fade cruzado)
        Image cur = layers[front];
        Image next = layers[1 - front];
        next.sprite = shot.image;
        next.rectTransform.localScale = Vector3.one;
        cur.transform.SetSiblingIndex(1);    // as duas imagens ficam nas posições 1 e 2,
        next.transform.SetSiblingIndex(2);   // a nova por cima da antiga e sempre abaixo da caixa de diálogo
        front = 1 - front;
        shotTime = 0f;
        zooming = shot.slowZoom;

        PlayAudio(shot.audio);
        StartCoroutine(Fade(next, 0f, 1f, crossfade));
        yield return StartCoroutine(Fade(cur, 1f, 0f, crossfade));
        yield return new WaitForSecondsRealtime(0.3f);

        yield return StartCoroutine(PlayLines(shot));

        yield return new WaitForSecondsRealtime(0.8f);
    }

    IEnumerator PlayLines(IntroShot shot)
    {
        if (shot.lines == null || shot.lines.Length == 0)
        {
            yield return new WaitForSecondsRealtime(2.5f);
            yield break;
        }

        dialogueBox.SetActive(true);

        foreach (string line in shot.lines)
        {
            dialogueText.text = line;
            dialogueText.maxVisibleCharacters = 0;
            nextHint.gameObject.SetActive(false);

            // escreve letra a letra (clicar completa a fala)
            float shown = 0f;
            while (shown < line.Length)
            {
                shown += charsPerSecond * Time.unscaledDeltaTime;
                if (Advance()) shown = line.Length;
                dialogueText.maxVisibleCharacters = Mathf.Min(line.Length, Mathf.FloorToInt(shown));
                yield return null;
            }
            dialogueText.maxVisibleCharacters = 9999;
            nextHint.gameObject.SetActive(true);

            // espera para a ler (ou avança ao clicar)
            float wait = lineHold + line.Length * 0.02f;

            for (float t = 0f; t < wait && !Advance(); t += Time.unscaledDeltaTime)
                yield return null;
        }

        dialogueBox.SetActive(false);
    }

    IEnumerator Finish()
    {
        if (finishing) yield break;
        finishing = true;
        dialogueBox.SetActive(false);

        StartCoroutine(FadeAudio(sources[0], 0.6f));
        StartCoroutine(FadeAudio(sources[1], 0.6f));
        yield return StartCoroutine(Fade(blackOverlay, 0f, 1f, 0.7f));
        SceneManager.LoadScene(nextScene);
    }

    // ---------- Ajudas ----------

    IEnumerator Fade(Image img, float from, float to, float time)
    {
        Color c = img.color;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            c.a = Mathf.Lerp(from, to, t / time);
            img.color = c;
            yield return null;
        }
        c.a = to;
        img.color = c;
    }

    // Faixa nova entra enquanto a anterior desce
    void PlayAudio(AudioClip clip)
    {
        AudioSource old = sources[frontSource];
        frontSource = 1 - frontSource;
        StartCoroutine(FadeAudio(old, crossfade));

        if (clip == null) return;
        AudioSource s = sources[frontSource];
        s.clip = clip;
        s.volume = 0f;
        s.Play();
        StartCoroutine(FadeAudioIn(s, crossfade));
        StartCoroutine(FadeAtEnd(s, clip));
    }

    IEnumerator FadeAudioIn(AudioSource s, float time)
    {
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            s.volume = Mathf.Lerp(0f, volume, t / time);
            yield return null;
        }
        s.volume = volume;
    }

    // Quando a faixa chega ao fim, o volume desce suavemente em vez de cortar de repente
    IEnumerator FadeAtEnd(AudioSource s, AudioClip clip)
    {
        float fade = Mathf.Min(audioFadeOut, clip.length * 0.5f);
        while (s.isPlaying && s.clip == clip && sources[frontSource] == s)
        {
            float remaining = clip.length - s.time;
            if (remaining <= fade) s.volume = Mathf.Min(s.volume, volume * Mathf.Clamp01(remaining / fade));
            yield return null;
        }
    }

    IEnumerator FadeAudio(AudioSource s, float time)
    {
        float start = s.volume;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            s.volume = Mathf.Lerp(start, 0f, t / time);
            yield return null;
        }
        s.volume = 0f;
        s.Stop();
    }
}
