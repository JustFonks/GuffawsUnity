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

    public string displayName;         // opcional: nome mostrado nas estatísticas (se vazio usa o nome do objeto)
    public bool isBoss;                // opcional: liga no boss (também deteta "boss" no nome do objeto)

    public int Current { get { return current; } }
    public int Max { get { return maxHealth; } }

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
        if (dead) return;

        int real = Mathf.Min(amount, Mathf.Max(current, 0));
        if (isPlayer) RunStats.damageTaken += real;
        else RunStats.damageDealt += real;
        if (!string.IsNullOrEmpty(source)) lastSource = source;

        current -= amount;
        Debug.Log(name + " vida: " + current);

        UpdateText();
        StartCoroutine(Flash());

        if (current <= 0) Die();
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
        current += amount;
        UpdateText();
    }

    public void Heal(int amout)
    {
        current = Mathf.Min(current + amout, maxHealth); // não deixa passar de maxHealth
        UpdateText(); // atualiza a barra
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
            healthText.text = "Vida: " + Mathf.Max(current, 0) + " / " + maxHealth;

        if (healthBar != null)
        {
            healthBar.maxValue = maxHealth;            // a barra acompanha a vida máxima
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
        RunStats.AddKill(type, boss);

        if (dropPrefab != null)
            Instantiate(dropPrefab, transform.position, Quaternion.identity, transform.parent);   // larga o item onde morreu
        Destroy(gameObject);
    }
}
