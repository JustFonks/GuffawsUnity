using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Vai em Assets/Editor. Menu: Tools > Atualizar Lista de Sons.
// Junta à ListaSons os sons que estão em Resources/Sons, sem mexer nos volumes.
public static class AtualizarListaSons
{
    [MenuItem("Tools/Atualizar Lista de Sons")]
    static void Atualizar()
    {
        ListaSons lista = Resources.Load<ListaSons>("ListaSons");
        if (lista == null)
        {
            Debug.LogError("[SONS] Não encontrei Resources/ListaSons.asset");
            return;
        }

        // a pasta Sons está ao lado do ListaSons.asset
        string raiz = Path.GetDirectoryName(AssetDatabase.GetAssetPath(lista)).Replace('\\', '/') + "/Sons";
        List<ListaSons.Som> sons = new List<ListaSons.Som>(lista.sons ?? new ListaSons.Som[0]);

        Undo.RecordObject(lista, "Atualizar Lista de Sons");

        foreach (string pasta in AssetDatabase.GetSubFolders(raiz))
        {
            string nome = Path.GetFileName(pasta);
            ListaSons.Som som = sons.Find(s => s.nome == nome);
            if (som == null)
            {
                som = new ListaSons.Som { nome = nome, volume = 1f };
                sons.Add(som);
            }

            IEnumerable<AudioClip> daPasta = AssetDatabase.FindAssets("t:AudioClip", new[] { pasta })
                .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)));

            // mantém os que já lá estavam (menos os apagados) e junta os novos
            som.clips = (som.clips ?? new AudioClip[0])
                .Where(c => c != null)
                .Union(daPasta)
                .ToArray();
        }

        lista.sons = sons.ToArray();
        EditorUtility.SetDirty(lista);
        AssetDatabase.SaveAssets();
        Selection.activeObject = lista;
        Debug.Log("[SONS] Lista atualizada: " + sons.Count + " sons.");
    }
}
