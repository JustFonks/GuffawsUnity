using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public string gameScene = "Testing";

    public void Play()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameScene);
    }

    public void Quit()
    {
        Application.Quit();   // só funciona numa build, não no Editor
    }

    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    // Para o botão Settings do menu de PAUSA: abre por cima sem perder a run
    public void AbrirSettings()
    {
        SceneManager.LoadScene("Settings_Menu", LoadSceneMode.Additive);
    }
}
