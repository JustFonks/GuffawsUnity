using UnityEngine;
using UnityEngine.InputSystem;

public class ControlsPanel : MonoBehaviour
{
    public GameObject panel;  // painel dos comandos
    public Movement player;     // para o jogador não se mexer enquanto o painel está aberto

    // static = lembra-se entre reinícios da cena, por isso o painel não volta a aparecer
    // sempre que o jogador morre (só abre no início do jogo ou com F1)
    private static bool alreadyShown;

    void Start()
    {
        if (!alreadyShown) Open();
        else panel.SetActive(false);
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (panel.activeSelf && kb.enterKey.wasPressedThisFrame) Close();   // Enter fecha
        else if (kb.f1Key.wasPressedThisFrame) { if (panel.activeSelf) Close(); else Open(); }  // F1 alterna
    }

    public void Open()
    {
        panel.SetActive(true);
        Time.timeScale = 0f;         // pausa o jogo (inimigos e física)
        player.canMove = false;
    }

    // Ligado ao botão "Começar" (On Click)
    public void Close()
    {
        alreadyShown = true;
        panel.SetActive(false);
        Time.timeScale = 1f;         // retoma o jogo
        player.canMove = true;
    }
}