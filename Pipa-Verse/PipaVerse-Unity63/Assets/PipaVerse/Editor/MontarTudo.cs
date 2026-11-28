using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Monta a cena inteira do zero, na ordem certa: mundo (malha, materiais,
    /// colisores, pontos, luz), céu, panorama, carros e árvores, moradores,
    /// projeto, objeto Jogo (com modelos jogáveis e cachorro) e a malha de
    /// navegação. Tudo reproduzível: rodar de novo recria igual.
    /// </summary>
    public static class MontarTudo
    {
        const string Raiz = "Assets/PipaVerse";

        [MenuItem("Pipa Verse/Montar cena completa")]
        public static void Montar()
        {
            ConfigurarProjeto.Configurar();
            CriarMateriaisBase.Criar();
            TexturasGltf.Configurar();
            ImportadorReeloCity.Importar();
            ConfigurarAmbiente.Configurar();
            Panorama();
            ImportadorCenario.Colocar();
            ImportadorVasos.Colocar(); // vasos de planta da referência visual
            ImportadorEscadasPredios.Colocar();
            ImportadorMoradores.Colocar();
            ConfigurarProjeto.ConfigurarCena();
            ModelosJogaveis();
            AssarNavMesh();
            ColisaoCamera();
            ConstruirInteriores.Construir();
            QualidadeVisual.Aplicar();
            OtimizarCena.Otimizar(); // último: sombras, corte por distância, salas desligadas
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("CENA_MONTADA");
        }

        static void Panorama()
        {
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (mr.sharedMaterial == null || mr.bounds.size.x < 500f || mr.bounds.size.y < 20f) continue;
                if (!mr.sharedMaterial.name.StartsWith("sem_luz")) continue;
                var go = mr.gameObject;
                GameObjectUtility.SetStaticEditorFlags(go, 0);
                if (go.GetComponent<PipaVerse.Panorama>() == null) go.AddComponent<PipaVerse.Panorama>();
                go.name = "Panorama";
                go.layer = Tri.CamadaPanorama;
            }
        }

        /// <summary>Modelos da criação de personagem (e dos empinadores da praça) e o cachorro.</summary>
        static void ModelosJogaveis()
        {
            var jogo = Object.FindFirstObjectByType<Jogo>();
            var nomes = new Dictionary<string, string>
            {
                { "jogador_menino_2", "Estilo 1 · cabelo curto" },
                { "jogador_menina_2", "Estilo 2 · tranças" },
                { "jogador_menino_4", "Estilo 3 · moletom" },
                { "jogador_menina_3", "Estilo 4 · cachos" },
                { "jogador_menino_1", "Estilo 5 · boné virado" },
                { "jogador_menina_1", "Estilo 6 · rabo de cavalo" },
            };
            var lista = new List<ModeloJogavel>();
            foreach (var kv in nomes)
            {
                var path = $"{Raiz}/Personagens/Jogaveis/{kv.Key}/{kv.Key}.gltf";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) { Debug.LogWarning($"Modelo jogável não encontrado: {path}"); continue; }
                var clips = new List<AnimationClip>();
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path)) if (a is AnimationClip c) clips.Add(c);
                lista.Add(new ModeloJogavel
                {
                    nome = kv.Value,
                    prefab = prefab,
                    // + animações humanoides assadas (pegar do chão, espera alternativa), sem trocar as existentes
                    clipes = AssarAnimacoesHumanoides.Somar(clips.ToArray(), kv.Key),
                    meta = AssetDatabase.LoadAssetAtPath<TextAsset>(Path.ChangeExtension(path, ".json")),
                });
            }
            jogo.jogaveis = lista.ToArray();
            {
                // cachorro com esqueleto e animações (idle, andar, correr, latir)
                var path = $"{Raiz}/Personagens/cachorro_animado/cachorro_animado.gltf";
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var clips = new List<AnimationClip>();
                if (pf != null) foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path)) if (a is AnimationClip c) clips.Add(c);
                jogo.cachorro = pf != null ? new ModeloJogavel { nome = "cachorro", prefab = pf, clipes = clips.ToArray() } : null;
                if (pf == null) Debug.LogWarning("Cachorro animado não encontrado: " + path);
            }
            jogo.prefabCarretel = AssetDatabase.LoadAssetAtPath<GameObject>($"{Raiz}/Acessorios/carretel/carretel.gltf");
            // acessórios: giro medido em cada modelo (frente para +Z)
            (string id, string tipo, float giro, float escala)[] aces =
            {
                ("bone_iranam", "cabeca", 0f, 1f), ("bone_ny", "cabeca", 0f, 1f), ("bone_snapback", "cabeca", 180f, 1f), ("chapeu_bucket", "cabeca", 0f, 1f),
                ("mochila_azul_laranja", "costas", 0f, 1f), ("mochila_montblank", "costas", 0f, 1f), ("mochila_converse", "costas", 0f, 1f),
                ("mochila_kawaii", "costas", 0f, 0.9f), ("mochila_liderpapel", "costas", -90f, 1f), ("mochila_bat", "costas", 0f, 0.8f),
            };
            var lista2 = new List<Demo.AcessorioDef>();
            foreach (var (id, tipo, giro, escala) in aces)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{Raiz}/Acessorios/{id}/{id}.gltf");
                if (pf == null) { Debug.LogWarning("Acessório não encontrado: " + id); continue; }
                lista2.Add(new Demo.AcessorioDef { id = id, nome = id, tipo = tipo, prefab = pf, giro = giro, escala = escala });
            }
            jogo.acessorios = lista2.ToArray();
            ConstruirInteriores.RegistrarRoupasGenies(jogo);
            EditorUtility.SetDirty(jogo);
            Debug.Log($"Modelos jogáveis: {lista.Count}");
        }

        /// <summary>
        /// Malha visível da cidade como colisão só da câmera (camada que não colide com
        /// nada): a câmera em terceira pessoa nunca fica atrás de parede, telhado ou
        /// janela, mesmo onde a caixa de colisão do jogo é menor que o desenho.
        /// </summary>
        public static void ColisaoCamera()
        {
            var antigo = GameObject.Find("ColisaoCamera");
            if (antigo != null) Object.DestroyImmediate(antigo);
            var raiz = new GameObject("ColisaoCamera") { layer = Tri.CamadaSoCamera };
            int n = 0;
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!mr.name.StartsWith("inst")) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var go = new GameObject("cam_" + mr.name) { layer = Tri.CamadaSoCamera };
                go.transform.SetParent(raiz.transform, false);
                go.transform.SetPositionAndRotation(mr.transform.position, mr.transform.rotation);
                go.transform.localScale = mr.transform.lossyScale;
                go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                go.isStatic = true;
                n++;
            }
            Debug.Log($"Colisão da câmera: {n} malhas");
        }

        /// <summary>
        /// Malha de navegação a partir dos colisores do cenário (os mesmos da
        /// física do jogo original): ruas, escadarias (degraus maciços medidos na malha visível), praças, lajes.
        /// </summary>
        [MenuItem("Pipa Verse/Assar navegação")]
        public static void AssarNavMesh()
        {
            var go = GameObject.Find("Navegacao");
            if (go == null) go = new GameObject("Navegacao");
            var surf = go.GetComponent<NavMeshSurface>() ?? go.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.All;
            surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surf.layerMask = Tri.MascaraCenario;
            surf.agentTypeID = 0;
            surf.overrideVoxelSize = true;
            surf.voxelSize = 0.12f;
            // altura exata nos degraus (sem isso a navegação vê a escada como rampa: até 22 cm de erro)
            surf.buildHeightMesh = true;
            surf.overrideTileSize = true;
            surf.tileSize = 256;
            // tipo de agente padrão com as medidas de uma criança/adolescente
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
            var settings = so.FindProperty("m_Settings");
            if (settings != null && settings.arraySize > 0)
            {
                var s0 = settings.GetArrayElementAtIndex(0);
                s0.FindPropertyRelative("agentRadius").floatValue = 0.35f;
                s0.FindPropertyRelative("agentHeight").floatValue = 1.8f;
                s0.FindPropertyRelative("agentClimb").floatValue = 0.45f;
                s0.FindPropertyRelative("agentSlope").floatValue = 50f;
                so.ApplyModifiedProperties();
            }
            // personagens e objetos soltos não entram na malha
            var desligados = new List<GameObject>();
            foreach (var nome in new[] { "Moradores", "ModelosCenario", "Jogo" })
            {
                var o = GameObject.Find(nome);
                if (o != null && nome == "Moradores") { o.SetActive(false); desligados.Add(o); }
            }
            surf.BuildNavMesh();
            foreach (var o in desligados) o.SetActive(true);
            var tri = NavMesh.CalculateTriangulation();
            Debug.Log($"NavMesh: {tri.indices.Length / 3} triângulos");
        }
    }
}
