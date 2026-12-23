using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ecrã de escolha dos Guffaw's Gifts (criado por código).
public class GiftScreen : MonoBehaviour
{
    // Para pôr os teus sprites: mesma ordem da lista GuffawGifts.All. Vazio = quadrado de cor.
    public Sprite[] icons = new Sprite[6];

    private int escolha;    // -1 = ainda não escolheu, 0..2 = carta, 3 = manter

    public void SetIcon(Image img, Gift g)
    {
        int i = System.Array.IndexOf(GuffawGifts.All, g);
        Sprite s = (i >= 0 && i < icons.Length) ? icons[i] : null;
        img.sprite = s;
        img.color = s != null ? Color.white : g.cor;
    }

    // Mostra o ecrã e espera até o jogador escolher
    public IEnumerator Choose()
    {
        // Sorteia 3 Gifts diferentes (sem o que já tens)
        List<Gift> pool = new List<Gift>(GuffawGifts.All);
        pool.Remove(GuffawGifts.Current);
        List<Gift> options = new List<Gift>();
        for (int i = 0; i < 3; i++)
        {
            int r = Random.Range(0, pool.Count);
            options.Add(pool[r]);
            pool.RemoveAt(r);
        }

        bool temGift = GuffawGifts.Current != GuffawGifts.None;
        escolha = -1;

        Canvas canvas = UIKit.MakeCanvas("GiftScreen", 80, transform, true);
        Image bg = UIKit.Img("Fundo", canvas.transform, new Color(0.05f, 0f, 0.1f, 0.95f));
        UIKit.Stretch(bg.rectTransform, 0f);
        bg.raycastTarget = true;

        Text(canvas.transform, "GUFFAW'S GIFTS", 80f, new Color(0.78f, 0.42f, 1f), 390f, 1400f, 100f);
        Text(canvas.transform, "Escolhe um presente... todos têm um preço.", 32f, Color.white, 310f, 1400f, 50f);

        for (int i = 0; i < 3; i++)
            Card(canvas.transform, options[i], i, (i - 1) * 470f);

        if (temGift)
        {
            Image keep = Box(canvas.transform, new Color(0.2f, 0.2f, 0.25f), new Vector2(0f, -390f), new Vector2(760f, 80f), 3);
            Text(keep.transform, "[4] Manter " + GuffawGifts.Current.nome, 32f, Color.white, 0f, 740f, 70f);
        }

        while (escolha < 0)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) escolha = 0;
                if (kb.digit2Key.wasPressedThisFrame) escolha = 1;
                if (kb.digit3Key.wasPressedThisFrame) escolha = 2;
                if (temGift && kb.digit4Key.wasPressedThisFrame) escolha = 3;
            }
            yield return null;
        }

        if (escolha < 3) GuffawGifts.Current = options[escolha];
        Destroy(canvas.gameObject);
    }

    void Card(Transform parent, Gift g, int index, float x)
    {
        Image card = Box(parent, new Color(0.14f, 0.1f, 0.2f), new Vector2(x, -40f), new Vector2(430f, 560f), index);
        Transform t = card.transform;

        Image icon = UIKit.Img("Icone", t, g.cor);
        Vector2 c = new Vector2(0.5f, 0.5f);
        UIKit.Place(icon.rectTransform, c, c, new Vector2(0f, 170f), new Vector2(150f, 150f));
        SetIcon(icon, g);

        Text(t, g.nome, 38f, Color.white, 50f, 400f, 60f);
        Text(t, g.bom, 28f, new Color(0.4f, 1f, 0.45f), -50f, 400f, 100f);
        Text(t, g.mau, 28f, new Color(1f, 0.4f, 0.4f), -160f, 400f, 100f);
        Text(t, "[" + (index + 1) + "]", 30f, Color.gray, -245f, 400f, 40f);
    }

    Image Box(Transform parent, Color color, Vector2 pos, Vector2 size, int value)
    {
        Image img = UIKit.Img("Botao", parent, color);
        Vector2 c = new Vector2(0.5f, 0.5f);
        UIKit.Place(img.rectTransform, c, c, pos, size);
        img.raycastTarget = true;

        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => escolha = value);
        return img;
    }

    void Text(Transform parent, string text, float size, Color color, float y, float w, float h)
    {
        TextMeshProUGUI t = UIKit.Label(parent, text, size, color, TextAlignmentOptions.Center, true);
        Vector2 c = new Vector2(0.5f, 0.5f);
        UIKit.Place(t.rectTransform, c, c, new Vector2(0f, y), new Vector2(w, h));
    }
}
