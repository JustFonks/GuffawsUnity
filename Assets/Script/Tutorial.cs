using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Tutorial : MonoBehaviour
{
    public Enemy boneco;       // inimigo parado, para treinar o ataque
    public Sacker sacker;      // atira bolas até levar um parry
    public Door porta;         // porta normal: acaba o tutorial

    public float intervalo = 2f;          // segundos entre bolas
    public float velocidadeBola = 6f;
    public float alcance = 9f;            // a que distância o Sacker começa a atirar

    private Transform jogador;
    private Health vida;

    void Awake()
    {
        Parar(boneco);
        Parar(sacker);
        boneco.GetComponent<Health>().dropPrefab = null;

        Health vidaSacker = sacker.GetComponent<Health>();
        vidaSacker.ScaleMaxHealth(1000f);    // os socos nunca chegam para o matar
        if (vidaSacker.healthBar != null) vidaSacker.healthBar.gameObject.SetActive(false);
    }

    // Sem o script Enemy/Sacker ligado não anda nem ataca
    void Parar(Enemy e)
    {
        e.enabled = false;
        e.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        e.GetComponent<SpriteRenderer>().flipX = e.artFacesRight;   // virado para a esquerda
    }

    void Start()
    {
        jogador = GameRefs.Instance.player.transform;
        vida = jogador.GetComponent<Health>();

        porta.Open();
        porta.enabled = false;             // o E desta porta é tratado aqui
        porta.prompt.SetActive(false);

        StartCoroutine(Atirar());
    }

    void Update()
    {
        if (sacker != null && vida.Parried) Destroy(sacker.gameObject);

        if (porta.prompt.activeSelf && Keyboard.current.eKey.wasPressedThisFrame && RunManager.Instance.CanInteract)
            SceneManager.LoadScene("Main_Menu");
    }

    IEnumerator Atirar()
    {
        SpriteRenderer sr = sacker.GetComponent<SpriteRenderer>();

        while (true)
        {
            yield return new WaitForSeconds(intervalo);
            if (sacker == null) yield break;
            if (Mathf.Abs(jogador.position.x - sacker.transform.position.x) > alcance) continue;

            sr.color = sacker.attackColor;     // aviso antes de atirar
            yield return new WaitForSeconds(0.5f);
            if (sacker == null) yield break;
            sr.color = Color.white;

            LancarBola(sr.sharedMaterial);
        }
    }

    void LancarBola(Material material)
    {
        Transform t = sacker.transform;
        float d = Mathf.Sign(jogador.position.x - t.position.x);
        Vector3 origem = t.position + new Vector3(d * sacker.handOffset.x * Mathf.Abs(t.localScale.x),
                                                  sacker.handOffset.y * Mathf.Abs(t.localScale.y), 0f);
        Vector3 alvo = jogador.position + Vector3.up * sacker.aimHeight;
        Vector2 velocidade = ((Vector2)(alvo - origem)).normalized * velocidadeBola;

        // dano 0: o jogador pisca mas não perde vida
        Projectile.Spawn(sacker.ballSprite, material, origem, velocidade, 0, "Sacker", sacker.ballScale, 0f, transform);
    }
}
