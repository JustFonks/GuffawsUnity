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

    private int current;
    private SpriteRenderer sr;
    private Color originalColor;

    void Awake()
    {
        current = maxHealth;
        sr = GetComponent<SpriteRenderer>();
        originalColor = sr.color;      // guarda a cor do editor (azul no jogador, vermelho no inimigo)
        UpdateText();
    }

    public void TakeDamage(int amount)
    {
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
        if (isPlayer)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);   // reinicia a tentativa
        else
        {
            if (dropPrefab != null)
                Instantiate(dropPrefab, transform.position, Quaternion.identity, transform.parent);   // larga o item onde morreu
            Destroy(gameObject);
        }                                         
    }
}