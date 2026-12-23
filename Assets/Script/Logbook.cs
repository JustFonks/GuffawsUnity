using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ecrã do Logbook (criado por código). Põe este componente num objeto vazio na scene "Logbook".
public class Logbook : MonoBehaviour
{
    public class Entrada
    {
        public string titulo;
        public int loops = 1;       // loops necessários (numa só run)
        public string texto;
    }

    // As folhas estão aqui para o jogo e o Logbook usarem a mesma lista
    public static readonly Entrada[] Todas =
    {
        new Entrada { titulo = "O Primeiro Riso", loops = 1, texto = "Voltei à mesma porta. Jurava que a tinha deixado para trás." },
        new Entrada { titulo = "Cartaz Rasgado", loops = 2, texto = "GUFFAW'S: entrada grátis. A saída paga-se depois." },
        new Entrada { titulo = "Presentes", loops = 3, texto = "Ele oferece sempre qualquer coisa. Nunca de graça." },
        new Entrada { titulo = "O Boneco de Cartão", loops = 5, texto = "O Cornea só se mexe quando não olho. Acho eu." },
        new Entrada { titulo = "Camarim", loops = 7, texto = "Há um fato pendurado com o meu tamanho." },
        new Entrada { titulo = "Bilhete Antigo", loops = 10, texto = "A data do bilhete é de amanhã." },
        new Entrada { titulo = "Atrás do Pano", loops = 12, texto = "Ouvi aplausos. A tenda estava vazia." },
        new Entrada { titulo = "A Última Gargalhada", loops = 15, texto = "Agora sou eu que espero junto à porta." },
    };

    public string menuScene = "Main_Menu";

    [Header("Sprites (opcionais)")]
    public Sprite folha;                         // papel por trás do texto
    public Sprite cadeado;
    public Sprite[] icones;                      // pela mesma ordem da lista

    [Header("Testes")]
    public int loopsDeTeste = -1;                // -1 = usa o progresso real

    // Botão direito no nome do componente para apagar o progresso
    [ContextMenu("Apagar recorde de loops")]
    void ApagarProgresso()
    {
        PlayerPrefs.DeleteKey("best_loop");
        PlayerPrefs.Save();
    }

    private readonly Vector2 centro = new Vector2(0.5f, 0.5f);
    private GameObject vistaBloqueada, vistaFolha;
    private TextMeshProUGUI condicao, tituloTxt, corpoTxt;

    private int Progresso
    {
        get { return loopsDeTeste >= 0 ? loopsDeTeste : RunStats.BestLoop; }
    }

    void Start()
    {
        Time.timeScale = 1f;

        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        Canvas canvas = UIKit.MakeCanvas("LogbookCanvas", 10, transform, true);

        Image fundo = UIKit.Img("Fundo", canvas.transform, new Color(0.07f, 0.04f, 0.09f));
        UIKit.Stretch(fundo.rectTransform, 0f);

        CriarBotaoVoltar(canvas.transform);
        CriarLista(canvas.transform);
        CriarPainelDireito(canvas.transform);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Voltar();
    }

    void Voltar()
    {
        SceneManager.LoadScene(menuScene);
    }

    void CriarBotaoVoltar(Transform parent)
    {
        Image img = UIKit.Img("Voltar", parent, new Color(0.2f, 0.15f, 0.25f));
        Vector2 tl = new Vector2(0f, 1f);
        UIKit.Place(img.rectTransform, tl, tl, new Vector2(40f, -30f), new Vector2(120f, 70f));
        img.raycastTarget = true;

        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(Voltar);

        TextMeshProUGUI t = UIKit.Label(img.transform, "<-", 48f, Color.white, TextAlignmentOptions.Center, true);
        UIKit.Stretch(t.rectTransform, 0f);
    }

    // ---------- lista com scroll (esquerda) ----------

    void CriarLista(Transform parent)
    {
        Image moldura = UIKit.Img("Lista", parent, new Color(0.13f, 0.09f, 0.16f));
        UIKit.Place(moldura.rectTransform, centro, centro, new Vector2(-460f, -50f), new Vector2(800f, 880f));
        moldura.raycastTarget = true;
        ScrollRect scroll = moldura.gameObject.AddComponent<ScrollRect>();

        RectTransform janela = UIKit.Rect("Janela", moldura.transform);
        UIKit.Stretch(janela, 20f);
        janela.offsetMax = new Vector2(-50f, -20f);       // espaço para a barra
        janela.gameObject.AddComponent<RectMask2D>();

        RectTransform conteudo = UIKit.Rect("Conteudo", janela);
        conteudo.anchorMin = new Vector2(0f, 1f);
        conteudo.anchorMax = new Vector2(1f, 1f);
        conteudo.pivot = new Vector2(0.5f, 1f);
        conteudo.offsetMin = conteudo.offsetMax = Vector2.zero;

        GridLayoutGroup grelha = conteudo.gameObject.AddComponent<GridLayoutGroup>();
        grelha.cellSize = new Vector2(220f, 220f);
        grelha.spacing = new Vector2(25f, 25f);
        grelha.padding = new RectOffset(10, 10, 10, 10);
        grelha.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grelha.constraintCount = 3;
        conteudo.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // barra de scroll
        Image barra = UIKit.Img("Barra", moldura.transform, new Color(0.05f, 0.03f, 0.07f));
        barra.rectTransform.anchorMin = new Vector2(1f, 0f);
        barra.rectTransform.anchorMax = new Vector2(1f, 1f);
        barra.rectTransform.offsetMin = new Vector2(-34f, 20f);
        barra.rectTransform.offsetMax = new Vector2(-16f, -20f);
        barra.raycastTarget = true;

        Image pega = UIKit.Img("Pega", barra.transform, new Color(0.7f, 0.45f, 1f));
        pega.raycastTarget = true;
        pega.rectTransform.offsetMin = pega.rectTransform.offsetMax = Vector2.zero;

        Scrollbar sb = barra.gameObject.AddComponent<Scrollbar>();
        sb.handleRect = pega.rectTransform;
        sb.targetGraphic = pega;
        sb.direction = Scrollbar.Direction.BottomToTop;

        scroll.viewport = janela;
        scroll.content = conteudo;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        scroll.verticalScrollbar = sb;

        for (int i = 0; i < Todas.Length; i++)
        {
            Sprite sprite = (icones != null && i < icones.Length) ? icones[i] : null;
            CriarIcone(conteudo, Todas[i], sprite);
        }
    }

    void CriarIcone(Transform parent, Entrada e, Sprite sprite)
    {
        bool aberto = Progresso >= e.loops;

        Image slot = UIKit.Img("Slot", parent, new Color(0.35f, 0.28f, 0.42f));
        slot.raycastTarget = true;

        // bloqueado = silhueta preta
        Image icone = UIKit.Img("Icone", slot.transform, Color.black);
        icone.sprite = sprite;
        icone.preserveAspect = true;
        UIKit.Stretch(icone.rectTransform, 35f);
        if (aberto) icone.color = sprite != null ? Color.white : new Color(0.9f, 0.85f, 0.65f);

        Button b = slot.gameObject.AddComponent<Button>();
        b.targetGraphic = slot;
        b.onClick.AddListener(() => Mostrar(e));

        // mostrar ao passar o rato
        slot.gameObject.AddComponent<Hover>().acao = () => Mostrar(e);
    }

    // Só trata do "rato por cima" (um EventTrigger bloquearia a roda do scroll)
    private class Hover : MonoBehaviour, IPointerEnterHandler
    {
        public Action acao;
        public void OnPointerEnter(PointerEventData data) { acao(); }
    }

    // ---------- lado direito ----------

    void CriarPainelDireito(Transform parent)
    {
        RectTransform painel = UIKit.Rect("Direita", parent);
        UIKit.Place(painel, centro, centro, new Vector2(430f, -50f), new Vector2(760f, 880f));

        // cadeado + "BLOQUEADO"
        RectTransform bloq = UIKit.Rect("Bloqueado", painel);
        UIKit.Stretch(bloq, 0f);
        vistaBloqueada = bloq.gameObject;

        if (cadeado != null)
        {
            Image img = Caixa(bloq, Color.white, new Vector2(0f, 130f), new Vector2(400f, 450f));
            img.sprite = cadeado;
            img.preserveAspect = true;
        }
        else
        {
            Color metal = new Color(0.75f, 0.7f, 0.8f);
            Color escuro = new Color(0.07f, 0.04f, 0.09f);
            Caixa(bloq, metal, new Vector2(-90f, 250f), new Vector2(45f, 190f));   // argola
            Caixa(bloq, metal, new Vector2(90f, 250f), new Vector2(45f, 190f));
            Caixa(bloq, metal, new Vector2(0f, 345f), new Vector2(225f, 45f));
            Caixa(bloq, metal, new Vector2(0f, 50f), new Vector2(360f, 270f));     // corpo
            Caixa(bloq, escuro, new Vector2(0f, 75f), new Vector2(70f, 70f));      // fechadura
            Caixa(bloq, escuro, new Vector2(0f, 10f), new Vector2(30f, 80f));
        }

        Texto(bloq, "BLOQUEADO", 52f, Color.white, new Vector2(0f, -190f), new Vector2(700f, 70f));
        condicao = Texto(bloq, "", 34f, new Color(0.75f, 0.7f, 0.8f), new Vector2(0f, -265f), new Vector2(700f, 60f));

        // folha com o texto
        RectTransform pagina = UIKit.Rect("Folha", painel);
        UIKit.Stretch(pagina, 0f);
        vistaFolha = pagina.gameObject;

        Image papel = Caixa(pagina, folha != null ? Color.white : new Color(0.87f, 0.8f, 0.64f), Vector2.zero, new Vector2(680f, 860f));
        papel.sprite = folha;

        Color tinta = new Color(0.15f, 0.08f, 0.05f);
        tituloTxt = Texto(pagina, "", 46f, tinta, new Vector2(0f, 320f), new Vector2(560f, 110f));
        corpoTxt = Texto(pagina, "", 36f, tinta, new Vector2(0f, -70f), new Vector2(540f, 620f));
        corpoTxt.fontStyle = FontStyles.Normal;
        corpoTxt.alignment = TextAlignmentOptions.Top;
        corpoTxt.enableAutoSizing = true;     // textos longos encolhem para caber
        corpoTxt.fontSizeMin = 20f;
        corpoTxt.fontSizeMax = 36f;

        vistaBloqueada.SetActive(false);
        vistaFolha.SetActive(false);
    }

    void Mostrar(Entrada e)
    {
        bool aberto = Progresso >= e.loops;
        vistaBloqueada.SetActive(!aberto);
        vistaFolha.SetActive(aberto);

        if (aberto)
        {
            tituloTxt.text = e.titulo;
            corpoTxt.text = e.texto;
        }
        else
        {
            condicao.text = "Encontra ao completar " + e.loops + (e.loops == 1 ? " Loop" : " Loops");
        }
    }

    Image Caixa(Transform parent, Color cor, Vector2 pos, Vector2 tamanho)
    {
        Image img = UIKit.Img("Caixa", parent, cor);
        UIKit.Place(img.rectTransform, centro, centro, pos, tamanho);
        return img;
    }

    TextMeshProUGUI Texto(Transform parent, string texto, float tamanho, Color cor, Vector2 pos, Vector2 area)
    {
        TextMeshProUGUI t = UIKit.Label(parent, texto, tamanho, cor, TextAlignmentOptions.Center, true);
        UIKit.Place(t.rectTransform, centro, centro, pos, area);
        return t;
    }
}
