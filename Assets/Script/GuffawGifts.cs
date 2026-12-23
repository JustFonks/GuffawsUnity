using UnityEngine;

// Um Gift: os multiplicadores começam "neutros" (não mudam nada)
public class Gift
{
    public string nome, bom, mau;
    public Color cor;

    public float damageMult = 1f;
    public int damageBonus = 0;
    public float speedMult = 1f;
    public float jumpMult = 1f;
    public float cooldownMult = 1f;     // menor que 1 = ataca mais depressa
    public float reachMult = 1f;        // alcance e tamanho do ataque
    public int damageTakenMult = 1;     // dano que TU levas
    public int vidaFixa = 0;           // maior que 0 = vida máxima presa neste valor
    public int maxHealthBonus = 0;
    public int healOnKill = 0;
    public bool dado = false;           // efeito aleatório em cada golpe
}

// Guarda os Gifts que existem e o que o jogador tem.
// Os stats base nunca mudam: o Gift é aplicado por cima, por isso trocar de Gift não estraga nada.
public static class GuffawGifts
{
    public static readonly Gift None = new Gift();
    public static Gift Current = None;

    public static readonly Gift[] All =
    {
        new Gift { nome = "Coração de Vidro", cor = new Color(0.6f, 0.9f, 1f),
            bom = "Dano x3", mau = "Só tens 1 de vida",
            damageMult = 3f, vidaFixa = 1 },

        new Gift { nome = "Sapatos de Palhaço", cor = new Color(1f, 0.25f, 0.25f),
            bom = "+50% velocidade\n+30% salto", mau = "-40% alcance",
            speedMult = 1.5f, jumpMult = 1.3f, reachMult = 0.6f },

        new Gift { nome = "Marreta do Riso", cor = new Color(0.65f, 0.45f, 0.25f),
            bom = "+2 dano\n+60% alcance", mau = "Atacas 2x mais devagar",
            damageBonus = 2, reachMult = 1.6f, cooldownMult = 2f },

        new Gift { nome = "Dentes de Vampiro", cor = new Color(0.6f, 0f, 0.15f),
            bom = "Cada abate cura 1", mau = "-2 vida máxima",
            healOnKill = 1, maxHealthBonus = -2 },

        new Gift { nome = "Café do Bobo", cor = new Color(1f, 0.85f, 0.2f),
            bom = "Atacas 2x mais depressa\n+20% velocidade", mau = "Levas o dobro do dano",
            cooldownMult = 0.5f, speedMult = 1.2f, damageTakenMult = 2 },

        new Gift { nome = "Dado Viciado", cor = new Color(0.75f, 0.35f, 1f),
            bom = "1 em 3 golpes: dano x4", mau = "1 em 4 golpes: perdes 1 vida\n(nunca mata)",
            dado = true },
    };
}
