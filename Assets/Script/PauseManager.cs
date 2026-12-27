using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance;

    public Movement player;
    public string pauseScene = "Pause_menu";

    private bool paused;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

        // com as Settings abertas, o Esc é delas
        if (SceneManager.GetSceneByName("Settings_Menu").isLoaded) return;

        bool loaded = SceneManager.GetSceneByName(pauseScene).isLoaded;
        if (paused && loaded) Resume();
        else if (!paused && player.canMove) Pause();   // não pausa com popup/painel aberto
    }

    void Pause()
    {
        paused = true;
        Time.timeScale = 0f;
        player.canMove = false;
        SceneManager.LoadSceneAsync(pauseScene, LoadSceneMode.Additive);
    }

    public void Resume()
    {
        paused = false;
        Time.timeScale = 1f;
        player.canMove = true;
        SceneManager.UnloadSceneAsync(pauseScene);
    }
}