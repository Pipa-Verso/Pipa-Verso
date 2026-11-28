using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Coloca os carros e as árvores (GLBs de "Elementos Cenario") nas mesmas
    /// posições do jogo Three.js — mesma lógica de jogo-pipa/src/world/Scenery.ts:
    /// o modelo é medido pela caixa envolvente e ajustado ao tamanho real
    /// (carros pelo comprimento, árvores pela altura), apoiado no chão e centrado.
    /// </summary>
    public static class ImportadorCenario
    {
        const string Raiz = "Assets/PipaVerse";
        const string Manifesto = Raiz + "/Mundo/reelo_city.json";
        const string PastaCenario = Raiz + "/Cenario";

        /// <summary>Comprimento real (m) de cada veículo.</summary>
        static readonly Dictionary<string, float> Comprimento = new Dictionary<string, float>
        {
            { "fusca", 4.05f }, { "voyage", 4.2f }, { "chevette", 4.15f },
            { "suv", 4.5f }, { "onibus", 12.2f }, { "caminhao", 6.4f },
        };

        /// <summary>Modelos que ficam de frente para −X depois de normalizados (giro de 180°).</summary>
        static readonly HashSet<string> Flip = new HashSet<string> { "fusca", "voyage", "suv", "onibus", "caminhao" };

        [MenuItem("Pipa Verse/Colocar carros e árvores")]
        public static void Colocar()
        {
            var manifesto = JObject.Parse(File.ReadAllText(Manifesto));
            var antigo = GameObject.Find("ModelosCenario");
            if (antigo != null) Object.DestroyImmediate(antigo);
            var raiz = new GameObject("ModelosCenario");

            int n = 0;
            foreach (JObject c in (JArray)manifesto["carros"])
            {
                var modelo = (string)c["model"];
                var node = Normalizado(modelo, comprimento: Comprimento[modelo]);
                if (node == null) continue;
                var pivot = new GameObject($"carro_{modelo}");
                pivot.transform.SetParent(raiz.transform, false);
                pivot.transform.position = ImportadorReeloCity.Pos(new JArray(c["x"], c["y"], c["z"]));
                var heading = (float)c["heading"] + (Flip.Contains(modelo) ? Mathf.PI : 0f);
                pivot.transform.rotation = Quaternion.Euler(0, ImportadorReeloCity.Yaw(heading), 0);
                node.transform.SetParent(pivot.transform, false);
                n++;
            }
            foreach (JObject t in (JArray)manifesto["arvores"])
            {
                var modelo = (string)t["model"];
                var node = Normalizado(modelo, altura: (float)t["height"]);
                if (node == null) continue;
                node.name = $"arvore_{modelo}";
                node.transform.SetParent(raiz.transform, false);
                node.transform.position = ImportadorReeloCity.Pos(new JArray(t["x"], t["y"], t["z"]));
                node.transform.rotation = Quaternion.Euler(0, ImportadorReeloCity.Yaw((float)t["rot"]), 0);
                n++;
            }
            foreach (var tr in raiz.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(tr.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI);
            EditorSceneManager.MarkSceneDirty(raiz.scene);
            Debug.Log($"Carros e árvores colocados: {n}");
        }

        /// <summary>
        /// Mede o modelo e devolve um nó com escala/posição corrigidas (base no
        /// chão, centrado). Carros: o eixo mais longo no plano do chão vira o
        /// comprimento, alinhado a +X (do Three.js). Árvores: altura.
        /// </summary>
        static GameObject Normalizado(string modelo, float comprimento = 0, float altura = 0)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PastaCenario}/{modelo}/{modelo}.gltf");
            if (prefab == null)
            {
                Debug.LogWarning($"Modelo não importado: {modelo}");
                return null;
            }
            var inner = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            // mantém o giro/escala da raiz do glTF (o nó "Sketchfab_model" vem com −90° em X)
            inner.transform.position = Vector3.zero;
            inner.transform.rotation = prefab.transform.localRotation;
            inner.transform.localScale = prefab.transform.localScale;
            PrefabUtility.UnpackPrefabInstance(inner, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            // nós que não são o veículo (câmera exportada junto no SUV)
            foreach (var t in inner.GetComponentsInChildren<Transform>(true))
                if (t != null && t != inner.transform && t.name == "Camera") Object.DestroyImmediate(t.gameObject);

            var bounds = new Bounds();
            bool primeiro = true;
            foreach (var r in inner.GetComponentsInChildren<Renderer>(true))
            {
                if (primeiro) { bounds = r.bounds; primeiro = false; }
                else bounds.Encapsulate(r.bounds);
            }
            var size = bounds.size;
            float s = 1f;
            float giro = 0f; // rad, no sentido do Three.js
            if (comprimento > 0)
            {
                bool aoLongoDeZ = size.z > size.x;
                s = comprimento / Mathf.Max(size.x, size.z);
                if (aoLongoDeZ) giro = Mathf.PI / 2;
            }
            else if (altura > 0)
            {
                s = altura / size.y;
            }
            var centro = bounds.center;
            inner.transform.localPosition = new Vector3(-centro.x, -bounds.min.y, -centro.z);

            var turn = new GameObject("giro");
            turn.transform.rotation = Quaternion.Euler(0, ImportadorReeloCity.Yaw(giro), 0);
            inner.transform.SetParent(turn.transform, false); // herda o giro
            var holder = new GameObject(modelo);
            turn.transform.SetParent(holder.transform, false);
            holder.transform.localScale = Vector3.one * s;
            return holder;
        }
    }
}
