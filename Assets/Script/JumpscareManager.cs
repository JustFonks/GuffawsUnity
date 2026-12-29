using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Sustos aleatórios a meio da run: escolhe uma imagem (e um som) randomly e mostra-a de repente.
public class JumpscareManager : MonoBehaviour
{
    [Header("Conteúdo")]
    public Sprite[] images;             // as imagens possíveis (Texture Type = Sprite (2D and UI))
    public AudioClip[] sounds;          // um som sorteado por susto
    [Range(0f, 1f)] public float volume = 1f;

    [Header("Quando aparece")]
    public float minDelay = 45f;        // espera mínima (segundos de jogo) entre sustos
    public float maxDelay = 150f;       // espera máxima
    [Range(0f, 1f)] public float chance = 0.7f;   // quando chega a hora, probabilidade de realmente aparecer
    public int minRoomsCleared = 1;     // só depois de concluir X salas (não assusta logo no início)
    public bool skipBoss = true;        // não assusta na sala do boss

    [Header("Como aparece")]
    public float showTime = 0.7f;       // quanto tempo fica totalmente visível
    public float fadeTime = 0.25f;      // quanto demora a desaparecer
    public float shake = 10f;           // tremor da imagem (pixéis)
    public float soundFadeTime = 0.6f;  // fade out do som, começa quando a imagem começa a desaparecer

    [Header("Susto")]
    public float startZoom = 0.8f;      // tamanho no primeiro instante
    public float punchZoom = 1.35f;     // salta para este tamanho (parece que vem contra ti)
    public float punchTime = 0.1f;      // duração desse salto
    public float creepZoom = 0.15f;     // continua a aproximar-se devagar
    public float tilt = 6f;             // inclinação máxima (graus)

    [Header("Testes")]
    public bool testWithF9 = true;      // F9 dispara um susto (só no Editor)

    private Canvas canvas;
    private Image backdrop;
    private Image picture;
    private AudioSource audioSrc;
    private float soundFade = 1f;       // 1 = volume normal, 0 = silêncio
    private Coroutine soundRoutine;
    private float timer;
    private int lastIndex = -1;
    private bool playing;

    void Start()
    {
        canvas = UIKit.MakeCanvas("Jumpscare", 90, transform, false);   // por cima do HUD, por baixo do ecrã final (100)

        backdrop = UIKit.Img("Backdrop", canvas.transform, Color.black);
        UIKit.Stretch(backdrop.rectTransform, 0f);

        picture = UIKit.Img("Picture", canvas.transform, Color.white);
        UIKit.Stretch(picture.rectTransform, 0f);
        picture.preserveAspect = true;

        canvas.gameObject.SetActive(false);

        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        audioSrc.spatialBlend = 0f;   // som 2D

        ResetTimer();
    }

    void ResetTimer()
    {
        timer = Random.Range(minDelay, maxDelay);
    }

    void Update()
    {
#if UNITY_EDITOR
        Keyboard kb = Keyboard.current;
        if (testWithF9 && kb != null && kb.f9Key.wasPressedThisFrame) Trigger();
#endif

        // segue o slider SFX das Settings, mesmo que mude a meio do som
        audioSrc.volume = volume * GameSettings.Efeitos * soundFade;

        if (playing) return;

        timer -= Time.deltaTime;          // tempo de jogo: a pausa não conta
        if (timer > 0f) return;
        if (!CanScare()) return;          // continua à espera do momento certo

        if (Random.value <= chance) Trigger();
        ResetTimer();
    }

    // Só assusta quando o jogador está a jogar normalmente
    bool CanScare()
    {
        RunManager rm = RunManager.Instance;
        if (rm == null || !rm.CanInteract) return false;   // transição, popup, inventário, pausa ou fim de run
        if (RunStats.roomsCleared < minRoomsCleared) return false;
        if (skipBoss && rm.RoomLabel == "BOSS") return false;
        return true;
    }

    public void Trigger()
    {
        if (playing || images == null || images.Length == 0) return;
        StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        playing = true;

        // escolhe uma imagem diferente da última
        int i;
        do { i = Random.Range(0, images.Length); }
        while (images.Length > 1 && i == lastIndex);
        lastIndex = i;

        picture.sprite = images[i];
        SetAlpha(1f);
        canvas.gameObject.SetActive(true);

        if (sounds != null && sounds.Length > 0)
        {
            AudioClip clip = sounds[Random.Range(0, sounds.Length)];
            if (clip != null)
            {
                if (soundRoutine != null) StopCoroutine(soundRoutine);   // cancela o fade do susto anterior
                soundFade = 1f;
                audioSrc.clip = clip;
                audioSrc.volume = volume * GameSettings.Efeitos;
                audioSrc.Play();
            }
        }

        // aparece de repente e treme
        RectTransform rt = picture.rectTransform;
        rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-tilt, tilt));

        float t = 0f;
        while (t < showTime)
        {
            float zoom = (t < punchTime)
                ? Mathf.Lerp(startZoom, punchZoom, t / punchTime)
                : punchZoom + creepZoom * ((t - punchTime) / showTime);
            rt.localScale = Vector3.one * zoom;
            rt.anchoredPosition = Random.insideUnitCircle * shake;
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        picture.rectTransform.anchoredPosition = Vector2.zero;

        // o som faz fade out à parte, para poder durar mais do que a imagem
        soundRoutine = StartCoroutine(FadeOutSound());

        // desaparece
        t = 0f;
        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(1f - Mathf.Clamp01(t / fadeTime));
            yield return null;
        }

        canvas.gameObject.SetActive(false);
        playing = false;
    }

    IEnumerator FadeOutSound()
    {
        float t = 0f;
        while (t < soundFadeTime)
        {
            t += Time.unscaledDeltaTime;
            soundFade = 1f - Mathf.Clamp01(t / soundFadeTime);
            yield return null;
        }
        soundFade = 0f;
        audioSrc.Stop();
    }

    void SetAlpha(float a)
    {
        Color c = picture.color;
        c.a = a;
        picture.color = c;

        c = backdrop.color;
        c.a = a;
        backdrop.color = c;
    }
}