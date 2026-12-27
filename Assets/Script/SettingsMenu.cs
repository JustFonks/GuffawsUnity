using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Valores das definições, guardados entre sessões (0 a 1)
public static class GameSettings
{
    public static float Musica
    {
        get { return PlayerPrefs.GetFloat("vol_musica", 1f); }
        set { PlayerPrefs.SetFloat("vol_musica", value); }
    }

    public static float Efeitos
    {
        get { return PlayerPrefs.GetFloat("vol_efeitos", 1f); }
        set { PlayerPrefs.SetFloat("vol_efeitos", value); }
    }
}

// Vai no MenuManager da scene Settings_Menu
public class SettingsMenu : MonoBehaviour
{
    public Slider sliderMusica;
    public Slider sliderEfeitos;

    [Header("Botões")]
    public GameObject botaoResume;     // só aparece quando vens da pausa
    public GameObject botaoLogbook;    // só aparece no menu principal

    private bool daPausa;              // aberto por cima do jogo?

    void Awake()
    {
        daPausa = PauseManager.Instance != null;
        if (botaoResume != null) botaoResume.SetActive(daPausa);
        if (botaoLogbook != null) botaoLogbook.SetActive(!daPausa);
        if (!daPausa) return;

        // por cima da pausa: sem segunda câmara/EventSystem, e à frente de tudo
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            if (root.GetComponent<Camera>() != null || root.GetComponent<EventSystem>() != null)
                root.SetActive(false);
            foreach (Canvas c in root.GetComponentsInChildren<Canvas>()) c.sortingOrder = 200;
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Voltar();
    }

    // EXIT: volta ao menu de onde vieste
    public void Voltar()
    {
        if (daPausa) SceneManager.UnloadSceneAsync(gameObject.scene);
        else SceneManager.LoadScene("Main_Menu");
    }

    // RESUME: volta diretamente ao jogo
    public void Continuar()
    {
        if (daPausa) PauseManager.Instance.Resume();
        Voltar();
    }

    void Start()
    {
        Ligar(sliderMusica, GameSettings.Musica, v => GameSettings.Musica = v);
        Ligar(sliderEfeitos, GameSettings.Efeitos, v => GameSettings.Efeitos = v);
    }

    // Põe o slider no valor guardado e guarda sempre que mexe
    void Ligar(Slider slider, float valor, System.Action<float> guardar)
    {
        if (slider == null) return;
        slider.value = Mathf.Lerp(slider.minValue, slider.maxValue, valor);
        slider.onValueChanged.AddListener(v => guardar(Mathf.InverseLerp(slider.minValue, slider.maxValue, v)));
    }

    void OnDisable()
    {
        PlayerPrefs.Save();
    }
}
