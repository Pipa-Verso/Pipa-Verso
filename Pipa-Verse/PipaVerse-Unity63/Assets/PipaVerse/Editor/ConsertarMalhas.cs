using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Conserto (30/09/2026): a restauração de FachadasBlocos religou malhas pelo nome errado e apagou as cópias.
    /// Aqui cada MeshFilter/MeshCollider da cena volta para a malha do modelo de origem, achada pelo caminho do
    /// objeto dentro do modelo importado (prefab do glTF/FBX de onde a instância veio) ou, sem prefab, pelo nome do
    /// objeto no glTF da cidade. Vasos voltam ao prefab.
    /// </summary>
    public static class ConsertarMalhas
    {
        [MenuItem("Pipa Verse/Fachadas/Consertar malhas da cidade (medir)")]
        public static void Medir() => Rodar(false);

        [MenuItem("Pipa Verse/Fachadas/Consertar malhas da cidade (aplicar)")]
        public static void Aplicar() => Rodar(true);

        public static void Rodar(bool aplicar)
        {
            var sb = new StringBuilder($"CONSERTAR_MALHAS aplicar={aplicar}\n");
            // malhas de todos os modelos importados da cidade, por nome de objeto
            var porObjeto = new Dictionary<string, Mesh>();
            var ambiguos = new HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/PipaVerse/Mundo" }))
            {
                var caminho = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(caminho); if (go == null) continue;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    if (porObjeto.TryGetValue(mf.name, out var m0) && m0 != mf.sharedMesh) ambiguos.Add(mf.name);
                    else porObjeto[mf.name] = mf.sharedMesh;
                }
                sb.AppendLine("modelo " + caminho);
            }
            int nulas = 0, erradas = 0, consertadas = 0, semOrigem = 0, vasos = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var atual = mf.sharedMesh;
                bool ruim = atual == null || atual.name.Contains("_sem_blocos") || (porObjeto.TryGetValue(mf.name, out var certa) && certa != atual && atual.name == certa.name);
                if (atual == null) nulas++;
                if (!ruim && !(porObjeto.TryGetValue(mf.name, out var c2) && c2 != atual)) continue;
                if (!ruim) continue;
                erradas++;
                // instância de prefab (vasos, escadas...): volta o que o prefab diz
                var fonte = PrefabUtility.GetCorrespondingObjectFromSource(mf);
                Mesh alvo = fonte != null ? fonte.sharedMesh : (porObjeto.TryGetValue(mf.name, out var pm) ? pm : null);
                if (alvo == null) { semOrigem++; if (semOrigem < 30) sb.AppendLine($"  sem origem: {Caminho(mf.transform)} (malha {(atual != null ? atual.name : "nula")})"); continue; }
                if (fonte != null) vasos++;
                if (aplicar) { mf.sharedMesh = alvo; var mc = mf.GetComponent<MeshCollider>(); if (mc != null) mc.sharedMesh = alvo; }
                consertadas++;
            }
            int colErradas = 0, colOk = 0;
            foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mc.GetComponent<MeshFilter>() != null) continue;
                var atual = mc.sharedMesh;
                if (atual != null && !atual.name.Contains("_sem_blocos")) continue;
                colErradas++;
                var nome = mc.name.StartsWith("cam_") ? mc.name.Substring(4) : mc.name;
                if (porObjeto.TryGetValue(nome, out var alvo)) { if (aplicar) mc.sharedMesh = alvo; colOk++; }
                else sb.AppendLine($"  colisão sem origem: {Caminho(mc.transform)}");
            }
            sb.AppendLine($"filtros nulos={nulas} errados={erradas} consertados={consertadas} (de prefab {vasos}) sem_origem={semOrigem}; colisões erradas={colErradas} consertadas={colOk}; nomes ambíguos={ambiguos.Count}");
            if (aplicar)
            {
                var cena = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
            }
            Debug.Log(sb.ToString());
        }

        static string Caminho(Transform t) => t.parent == null ? t.name : Caminho(t.parent) + "/" + t.name;
    }
}
