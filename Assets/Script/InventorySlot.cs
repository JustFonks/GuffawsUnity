using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventorySlot : MonoBehaviour
{
    public Image icon;
    public TMP_Text valor;
    public TMP_Text nome;

    public void Set(InventoryEntry e)
    {
        bool tem = e.quantidade > 0;
        icon.color = tem ? e.cor : new Color(0.3f, 0.3f, 0.3f);
        nome.text = e.nome;
        valor.text = "x" + e.quantidade;
    }
}