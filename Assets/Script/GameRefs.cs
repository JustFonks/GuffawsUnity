using UnityEngine;
using TMPro;

// Guarda as referências a objetos da cena que as salas (prefabs) precisam de usar.
// Um prefab não consegue apontar para objetos da cena, por isso as salas vêm buscá-los aqui.
public class GameRefs : MonoBehaviour
{
    public static GameRefs Instance;

    public Movement player;
    public GameObject cluePopup;      // o CluePopUp (partilhado por todas as pistas)
    public GameObject safePopup;      // o SafePopUp
    public TMP_InputField safeInput;  // a caixa onde se escreve o código
    public TMP_Text safeFeedback;     // o texto "Código certo/errado"

    void Awake()
    {
        Instance = this;
    }

    // Ligado ao botão "Confirmar" do SafePopUp (On Click)
    public void ConfirmSafe()
    {
        if (Safe.Current != null) Safe.Current.Check();
    }
}
