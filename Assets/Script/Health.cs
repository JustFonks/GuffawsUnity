using System.Collections;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class Health : MonoBehaviour
{
    public int maxHealth = 3;
    public bool isPlayer;              // ligar só no Player: ao morrer, reinicia a cena
    public TMP_Text healthText;        // só para o Player: texto da vida no ecrã (nos inimigos fica vazio)
    public Color flashColor = Color.white;   // cor do piscar ao levar dano
    public float flashTime = 0.1f;

    public Slider healthBar;
    public GameObject dropPrefab;

    [HideInInspector] public bool invulnerable;   // Cornea em modo cartão

    public string displayName;         // opcional: nome mostrado nas estatísticas (se vazio usa o nome do objeto)
    public bool isBoss;                // opcional: liga no boss (também deteta "boss" no nome do objeto)

    public float invincibleTime = 0.8f;   // só no Player: tempo sem levar dano depois de um golpe
    private float safeUntil;

    public bool Parried { get; private set; }   // o último golpe foi bloqueado com parry?

    public int Current { get { return current; } }
    public int Max
    {
        get
        {
            if (!isPlayer) return maxHealth;   // os Gifts só afetam o jogador
            Gift g = GuffawGifts.Current;
            if (g.vidaFixa > 0) return g.vidaFixa;
            return Mathf.Max(1, maxHealth + g.maxHealthBonus);
        }
    }

    // Chamado depois de trocar de Gift: a vida atual não pode passar do novo máximo
    public void RefreshGift()
    {
        current = Mathf.Min(current, Max);
        UpdateText();
    }

    private int current;
    private SpriteRenderer sr;
    private Color originalColor;
    private bool dead;
    private string lastSource = "";

    void Awake()
    {
        current = maxHealth;
        sr = GetComponent<SpriteRenderer>();
        originalColor = sr.color;      // guarda a cor do editor (azul no jogador, vermelho no inimigo)
        UpdateText();
    }

    // source = quem causou o dano (aparece no ecrã de morte)
    public void TakeDamage(int amount, string source = null)
    {
        Parried = false;
        if (dead) return;

        if (invulnerable)
        {
            if (Notificacao.Instance != null) Notificacao.Instance.Mostrar("É SÓ CARTÃO...", Color.gray);
            return;
        }

        // Parry
        if (isPlayer && source != "Dado Viciado")
        {
            PlayerParry parry = GetComponent<PlayerParry>();
            if (parry != null && parry.TryBlock())
            {
                Parried = true;
                return;
            }
            if (Time.time < safeUntil) return;   // ainda está invencível
        }

        if (isPlayer) amount *= GuffawGifts.Current.damageTakenMult;

        int real = Mathf.Min(amount, Mathf.Max(current, 0));
        if (isPlayer) RunStats.damageTaken += real;
        else RunStats.damageDealt += real;
        if (!string.IsNullOrEmpty(source)) lastSource = source;

        current -= amount;
        Debug.Log(name + " vida: " + current);

        UpdateText();
        if (isPlayer) Sons.Tocar("dano");
        StartCoroutine(Flash());

        if (current <= 0) Die();
        else if (isPlayer && source != "Dado Viciado")
        {
            safeUntil = Time.time + invincibleTime;
            StartCoroutine(Blink());
        }
    }

    // Usado pelo RoomInfo: nos loops os inimigos ficam com mais vida
    public void ScaleMaxHealth(float mult)
    {
        maxHealth = Mathf.CeilToInt(maxHealth * mult);
        current = maxHealth;
        UpdateText();
    }

    // Upgrade de vida: aumenta a vida máxima (mais uma secção na barra) e cura essa secção
    public void AddMaxHealth(int amount)
    {
        maxHealth += amount;
        current = Mathf.Min(current + amount, Max);
        UpdateText();
    }

    public void Heal(int amout)
    {
        current = Mathf.Min(current + amout, Max); // não deixa passar de maxHealth
        UpdateText(); // atualiza a barra
    }

    // O jogador pisca enquanto está invencível
    IEnumerator Blink()
    {
        while (Time.time < safeUntil)
        {
            sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(0.1f);
        }
        sr.enabled = true;
    }

    // Pisca com outra cor durante uma fração de segundo
    IEnumerator Flash()
    {
        sr.color = flashColor;
        yield return new WaitForSeconds(flashTime);
        if (sr != null) sr.color = originalColor;   // verifica se o objeto ainda existe
    }

    void UpdateText()
    {
        if (healthText != null)
            healthText.text = "Vida: " + Mathf.Max(current, 0) + " / " + Max;

        if (healthBar != null)
        {
            healthBar.maxValue = Max;            // a barra acompanha a vida máxima
            healthBar.value = Mathf.Max(current, 0);   // e enche-se conforme a vida atual
        }
    }

    void Die()
    {
        if (dead) return;
        dead = true;

        if (isPlayer)
        {
            // Em vez de reiniciar a cena, mostra o ecrã de morte (o RunManager trata do resto)
            if (RunManager.Instance != null) RunManager.Instance.PlayerDied(RunStats.CleanName(lastSource));
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        string type = string.IsNullOrEmpty(displayName) ? name : displayName;
        bool boss = isBoss || name.ToLower().Contains("boss");
        if (!boss) Sons.Tocar("inimigo_morre");
        RunStats.AddKill(type, boss);

        // Dentes de Vampiro
        if (GuffawGifts.Current.healOnKill > 0 && GameRefs.Instance != null)
            GameRefs.Instance.player.GetComponent<Health>().Heal(GuffawGifts.Current.healOnKill);

        if (dropPrefab != null)
            Instantiate(dropPrefab, transform.position, Quaternion.identity, transform.parent);   // larga o item onde morreu
        Boss bossScript = GetComponent<Boss>();
        if (bossScript != null) { bossScript.BeginDeath(); return; }   // o boss morre com animação
        Destroy(gameObject);
    }
}
