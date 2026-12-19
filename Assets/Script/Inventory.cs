using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class InventoryEntry
{
    public string id;
    public string nome;
    public Color cor;
    public int quantidade;   // 0 = ainda não tens
}

public class Inventory : MonoBehaviour
{
    public static Inventory Instance;
    public List<InventoryEntry> entries = new List<InventoryEntry>();

    void Awake()
    {
        Instance = this;

        // Os 5 slots. Quando souberes os nomes dos 3 últimos, muda-os aqui.
        Criar("dano", "Dano", new Color(1f, 0.5f, 0f));
        Criar("vida", "Vida", Color.green);
        Criar("upgrade3", "Upgrade 3", new Color(0f, 0.7f, 0.9f));
        Criar("upgrade4", "Upgrade 4", new Color(0.7f, 0.3f, 1f));
        Criar("upgrade5", "Upgrade 5", new Color(1f, 0.9f, 0.2f));
    }

    void Criar(string id, string nome, Color cor)
    {
        entries.Add(new InventoryEntry { id = id, nome = nome, cor = cor });
    }

    public void AddUpgrade(string id, string nome, Color cor)
    {
        foreach (InventoryEntry e in entries)
        {
            if (e.id == id) { e.quantidade++; return; }
        }
        entries.Add(new InventoryEntry { id = id, nome = nome, cor = cor, quantidade = 1 });
    }
}