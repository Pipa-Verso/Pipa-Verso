using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Coloca os moradores (NPC_SPECS do jogo Three.js), o Digo (NPC) e o
    /// jogador nos mesmos lugares e com as mesmas animações iniciais, usando
    /// os GLBs já prontos (Personagens/). Nenhum modelo é alterado.
    /// </summary>
    public static class ImportadorMoradores
    {
        const string Raiz = "Assets/PipaVerse";
        const string Manifesto = Raiz + "/Mundo/reelo_city.json";
        const string Digo = Raiz + "/Personagens/digo_novo/digo_novo.glb";   // Digo novo (11/10/2026)

        [MenuItem("Pipa Verse/Colocar moradores")]
        public static void Colocar()
        {
            var manifesto = JObject.Parse(File.ReadAllText(Manifesto));
            var antigo = GameObject.Find("Moradores");
            if (antigo != null) Object.DestroyImmediate(antigo);
            var raiz = new GameObject("Moradores");
            int n = 0;

            foreach (JObject spec in (JArray)manifesto["moradores"])
            {
                var kind = (string)spec["kind"];
                var nome = (string)spec["name"];
                var modelo = (string)spec["model"];
                var baseNome = modelo != null ? Path.GetFileNameWithoutExtension(modelo) : null;
                var glb = baseNome != null ? $"{Raiz}/Personagens/Npcs/{baseNome}/{baseNome}.gltf" : Digo;
                JToken pos; float yaw; string anim;
                if (kind == "parado")
                {
                    pos = spec["at"];
                    yaw = (float)spec["yaw"];
                    anim = (string)spec["anim"];
                }
                else
                {
                    var rota = (JArray)spec["route"];
                    pos = rota[0];
                    var a = ImportadorReeloCity.Pos(rota[0]);
                    var b = ImportadorReeloCity.Pos(rota[rota.Count > 1 ? 1 : 0]);
                    var d = b - a;
                    // guinada em coordenadas da Unity (já espelhadas)
                    yaw = float.NaN;
                    anim = (string)spec["wait"];
                    var go0 = Criar(glb, nome, anim, (float?)spec["scale"] ?? 1f, kind);
                    if (go0 == null) continue;
                    go0.transform.SetParent(raiz.transform, false);
                    go0.transform.position = a;
                    if (d.sqrMagnitude > 1e-4f) go0.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.z));
                    var m = go0.AddComponent<MoradorInfo>();
                    m.kind = kind;
                    m.andar = (string)spec["walk"];
                    m.espera = anim;
                    m.velocidade = (float?)spec["speed"] ?? 1f;
                    m.rota = new List<Vector3>();
                    foreach (var p in rota) m.rota.Add(ImportadorReeloCity.Pos(p));
                    n++;
                    continue;
                }
                var go = Criar(glb, nome, anim, (float?)spec["scale"] ?? 1f, kind);
                if (go == null) continue;
                go.transform.SetParent(raiz.transform, false);
                go.transform.position = ImportadorReeloCity.Pos(pos);
                go.transform.rotation = Quaternion.Euler(0, ImportadorReeloCity.Yaw(yaw), 0);
                var info = go.AddComponent<MoradorInfo>();
                info.kind = kind;
                info.espera = anim;
                var props = spec["props"] as JArray;
                if (props != null) foreach (var p in props) info.props.Add((string)p);
                n++;
            }

            // Digo (NPC do primeiro encontro) e o jogador no ponto inicial
            var pontos = (JObject)manifesto["pontos"];
            var digo = Criar(Digo, "Digo", "idle_peso", 1f);
            if (digo != null)
            {
                digo.transform.SetParent(raiz.transform, false);
                digo.transform.position = ImportadorReeloCity.Pos(pontos["digo"]);
                digo.transform.rotation = Quaternion.Euler(0, ImportadorReeloCity.Yaw(0.4f), 0);
            }
            // Rival na Praça do Vento (um dos meninos do bairro): praça + (10, 0, −6) do Three
            var rivalGo = GameObject.Find("Rival");
            if (rivalGo != null) Object.DestroyImmediate(rivalGo);
            rivalGo = Criar(Raiz + "/Personagens/Npcs/menino_6/menino_6.gltf", "Rival", "idle", 1f);
            if (rivalGo != null)
            {
                rivalGo.transform.SetParent(raiz.transform, false);
                rivalGo.transform.position = ImportadorReeloCity.Pos(pontos["praca"]) + new Vector3(-10f, 0f, -6f);
            }
            var jogador = GameObject.Find("Jogador");
            if (jogador != null) Object.DestroyImmediate(jogador);
            jogador = Criar(Digo, "Jogador", "idle_peso", 1f);
            if (jogador != null) jogador.transform.position = ImportadorReeloCity.Pos(pontos["spawn"]);

            EditorSceneManager.MarkSceneDirty(raiz.scene);
            Debug.Log($"Moradores colocados: {n} (+ Digo e jogador)");
        }

        static GameObject Criar(string glb, string nome, string anim, float escala, string kind = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glb);
            if (prefab == null)
            {
                Debug.LogWarning($"Modelo não importado: {glb}");
                return null;
            }
            var raiz = new GameObject(nome);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(raiz.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            raiz.transform.localScale = Vector3.one * escala;

            var clips = new List<AnimationClip>();
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(glb))
                if (a is AnimationClip c) clips.Add(c);
            // animações humanoides assadas para este modelo (Quaternius etc.), sem repetir nome existente
            var nomesClipes = new HashSet<string>();
            foreach (var c in clips) nomesClipes.Add(c.name);
            // só as que este morador usa (o resto nem entra no build)
            var usa = AssarAnimacoesHumanoides.UsadasPorMorador(kind, anim);
            foreach (var c in AssarAnimacoesHumanoides.ClipesAssados(Path.GetFileNameWithoutExtension(glb)))
                if (usa.Contains(c.name) && nomesClipes.Add(c.name)) clips.Add(c);
            var p = raiz.AddComponent<Personagem>();
            p.clipes = clips.ToArray();
            p.animacaoInicial = anim;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true; // na sombra de um prédio o morador escurece junto (antes parecia recortado)
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            }
            return raiz;
        }
    }
}
