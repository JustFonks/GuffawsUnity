using UnityEngine;

// A lista de sons que se edita no Inspector (Tools > Criar Lista de Sons)
public class ListaSons : ScriptableObject
{
    [System.Serializable]
    public class Som
    {
        public string nome;
        public AudioClip[] clips;                    // com vários, sai um à sorte
        [Range(0f, 2f)] public float volume = 1f;    // 0 = desligado
    }

    public Som[] sons;

    public Som Procurar(string nome)
    {
        foreach (Som s in sons)
            if (s.nome == nome) return s;
        return null;
    }
}
