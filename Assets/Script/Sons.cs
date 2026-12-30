using System.Collections.Generic;
using UnityEngine;

// Toca um som de Resources/Sons/<nome>. Com vários ficheiros na pasta, escolhe um à sorte.
// Se a pasta não existir não faz nada. Segue o slider de efeitos.
public static class Sons
{
    public static bool relva;    // chão da sala atual (o RoomInfo preenche)

    private static AudioSource fonte, passos;
    private static ListaSons lista;
    private static readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();

    public static void Tocar(string nome, float volume = 1f)
    {
        if (fonte == null) fonte = NovaFonte();
        Disparar(fonte, nome, volume);
    }

    // Os passos têm fonte própria, para variar o tom sem afetar os outros sons
    public static void Passo()
    {
        if (passos == null) passos = NovaFonte();
        passos.pitch = Random.Range(0.92f, 1.08f);
        Disparar(passos, relva ? "passo_relva" : "passo_madeira", 0.5f);
    }

    static void Disparar(AudioSource a, string nome, float volume)
    {
        AudioClip[] clips = null;

        // a lista do Inspector manda; se o som não tiver clips lá, vai à pasta
        if (lista == null) lista = Resources.Load<ListaSons>("ListaSons");
        ListaSons.Som som = lista != null ? lista.Procurar(nome) : null;
        if (som != null)
        {
            clips = som.clips;
            volume *= som.volume;
        }

        if (clips == null || clips.Length == 0)
        {
            if (!cache.TryGetValue(nome, out clips))
                cache[nome] = clips = Resources.LoadAll<AudioClip>("Sons/" + nome);
        }

        if (clips != null && clips.Length > 0)
            a.PlayOneShot(clips[Random.Range(0, clips.Length)], volume * GameSettings.Efeitos);
    }

    static AudioSource NovaFonte()
    {
        GameObject go = new GameObject("Sons");
        Object.DontDestroyOnLoad(go);
        AudioSource a = go.AddComponent<AudioSource>();
        a.playOnAwake = false;
        return a;
    }
}
