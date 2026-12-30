using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Safe : MonoBehaviour
{
    public static Safe Current;    // o cofre da sala atual (o botão Confirmar usa este)

    public PuzzleRoom room;        // se ficar vazio, procura na própria sala
    public TMP_InputField input;   // se ficarem vazios, vêm do GameRefs
    public TMP_Text feedback;

    [Header("Aspeto")]
    public Image background;         // painel do cofre (se ficar vazio, procura sozinho)
    public Sprite backgroundSprite;  // imagem de fundo
    public TMP_FontAsset font;       // tipo de letra

    private bool solved;

    void Start()
    {
        Current = this;

        RoomInfo info = GetComponentInParent<RoomInfo>();
        if (room == null && info != null) room = info.GetComponentInChildren<PuzzleRoom>();

        if (input == null && GameRefs.Instance != null) input = GameRefs.Instance.safeInput;
        if (feedback == null && GameRefs.Instance != null) feedback = GameRefs.Instance.safeFeedback;
        if (background == null && input != null) background = input.transform.parent.GetComponentInParent<Image>();

        ApplyStyle();

        if (input != null)
        {
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            if (room != null) input.characterLimit = room.codeLength;
            input.text = "";

            input.onValueChanged.RemoveListener(SomTecla);
            input.onValueChanged.AddListener(SomTecla);
        }

        if (feedback != null)
        {
            feedback.color = Color.white;
            feedback.text = "Introduz o Código";
        }
    }
    static void SomTecla(string texto)
    {
        if (texto != "") Sons.Tocar("teclado");
    }

    void ApplyStyle()
    {
        if (background != null && backgroundSprite != null)
        {
            background.sprite = backgroundSprite;
            background.color = Color.white;  // para a imagem não ficar escurecida
        }

        if (font == null) return;

        if (background != null)
        {
            foreach (TMP_Text text in background.GetComponentsInChildren<TMP_Text>(true))
                text.font = font;
        }

        if (input != null) input.fontAsset = font;
        if (feedback != null) feedback.font = font;
    }

    // Chamado pelo GameRefs.ConfirmSafe (botão "Confirmar")
    public void Check()
    {
        if (solved || room == null || input == null) return;

        if (input.text == room.Code)
        {
            solved = true;
            if (feedback != null)
            {
                feedback.color = new Color(0.45f, 1f, 0.55f);
                feedback.text = "A porta abriu! ([E] Fechar)";
            }
            room.Solve();
        }
        else
        {
            Sons.Tocar("puzzle_errado");

            if (feedback != null)
            {
                feedback.color = new Color(1f, 0.35f, 0.35f);
                feedback.text = "Código errado";
            }
            CameraFollows.Shake(0.12f, 0.15f);
            input.text = "";
            input.Select();
            input.ActivateInputField();
        }
    }
}