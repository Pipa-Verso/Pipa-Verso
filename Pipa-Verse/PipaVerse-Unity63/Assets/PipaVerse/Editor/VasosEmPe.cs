using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Plantas dos vasos em pé (30/09/2026). As malhas de folhagem vinham deitadas (a altura da planta no eixo Z):
    /// a planta nascia no centro do vaso e crescia para o lado, parecendo sair da parede ou flutuar. As FBX foram
    /// refeitas no Blender em pé, com a base no ponto de onde as folhas nascem
    /// (Cenario/blender_revisao/plantas_vaso_em_pe.blend). Aqui as malhas assadas são atualizadas no lugar (os
    /// prefabs continuam apontando para elas) e cada vaso da cena é conferido de novo: planta inteira no giro sem
    /// folha atravessando nada; senão a variante de lado plano virada para a parede; senão a planta menor.
    /// </summary>
    public static class VasosEmPe
    {
        const string Pasta = "Assets/PipaVerse/Cenario/vasos";
        const float TOLERANCIA = 0.01f; // folha pode encostar até 1 cm

        static readonly (string fbx, string malha, string prefab, string plano, string prefabPlano)[] Tipos =
        {
            ("foliage_bush", "malha_folhagem", "vaso_folhagem", "malha_folhagem_plano", "vaso_folhagem_plano"),
            ("foliage_palm", "malha_palma", "vaso_palmeirinha", "malha_palma_plano", "vaso_palmeirinha_plano"),
            ("foliage_shrub", "malha_arbusto", "vaso_arbusto", "malha_arbusto_plano", "vaso_arbusto_plano"),
        };

        [MenuItem("Pipa Verse/Vasos/Plantas em pé (refazer malhas e conferir paredes)")]
        public static void Refazer()
        {
            var sb = new StringBuilder();
            var prefabNormal = new Dictionary<string, GameObject>();
            var prefabPlano = new Dictionary<string, GameObject>();
            foreach (var t in Tipos)
            {
                var m = Assar(t.fbx, t.malha);
                var mp = Assar(t.fbx + "_plano", t.plano);
                sb.AppendLine($"{t.malha}: altura {m.bounds.size.y:F2} m, largura {m.bounds.size.x:F2} × {m.bounds.size.z:F2} m | {t.plano}: altura {mp.bounds.size.y:F2}");
                prefabNormal[t.prefab] = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pasta}/{t.prefab}.prefab");
                prefabPlano[t.prefab] = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pasta}/{t.prefabPlano}.prefab");
            }
            AssetDatabase.SaveAssets();

            var raiz = GameObject.Find("Vasos");
            if (raiz == null) { Debug.LogWarning("VASOS_EM_PE: cena sem 'Vasos'"); return; }
            var vasos = raiz.transform.Cast<Transform>().ToList();
            int inteira = 0, plano = 0, menor = 0, trocouTipo = 0, sem = 0;
            float piorFinal = 0f;
            foreach (var v in vasos)
            {
                string tipo = v.name.Replace("_plano", "").Split(' ')[0];
                if (!prefabNormal.ContainsKey(tipo) || prefabNormal[tipo] == null) { sb.AppendLine("tipo desconhecido " + v.name); continue; }
                var atual = Trocar(v, prefabNormal[tipo]);
                Encolher(atual, 1f);
                var plAtual = atual.Find("planta"); if (plAtual != null) plAtual.gameObject.SetActive(true);
                if (MelhorGiro(atual, out float p) <= TOLERANCIA) { inteira++; continue; }
                if (prefabPlano[tipo] != null)
                {
                    atual = Trocar(atual, prefabPlano[tipo]);
                    if (MelhorGiro(atual, out p) <= TOLERANCIA) { plano++; continue; }
                }
                // ainda encosta: a mesma planta menor (muda mais nova, proporção mantida), de lado plano
                bool ok = false;
                for (float k = 0.9f; k >= 0.6f && !ok; k -= 0.1f)
                {
                    Encolher(atual, k);
                    ok = MelhorGiro(atual, out p) <= TOLERANCIA;
                }
                if (ok) { menor++; continue; }
                // outra planta que caiba (arbusto e folhagem são mais estreitos que a palmeirinha)
                foreach (var outro in new[] { "vaso_arbusto", "vaso_folhagem" })
                {
                    if (outro == tipo || ok) continue;
                    foreach (var pf in new[] { prefabNormal[outro], prefabPlano[outro] })
                    {
                        if (pf == null || ok) continue;
                        atual = Trocar(atual, pf);
                        for (float k = 1f; k >= 0.6f && !ok; k -= 0.1f)
                        {
                            Encolher(atual, k);
                            ok = MelhorGiro(atual, out p) <= TOLERANCIA;
                        }
                    }
                }
                if (ok) { trocouTipo++; sb.AppendLine($"trocada por {atual.name} em {atual.position:F1}"); continue; }
                // nada cabe: fica o vaso só com terra
                var pl = atual.Find("planta");
                if (pl != null) pl.gameObject.SetActive(false);
                sem++;
                piorFinal = Mathf.Max(piorFinal, p);
                sb.AppendLine($"sem planta (não cabe): {atual.name} em {atual.position:F1} ({p * 100f:F1} cm)");
            }
            EditorSceneManager.MarkSceneDirty(raiz.scene);
            EditorSceneManager.SaveScene(raiz.scene);
            sb.Insert(0, $"VASOS_EM_PE vasos={vasos.Count} inteira={inteira} lado_plano={plano} menor={menor} outro_tipo={trocouTipo} sem_planta={sem} (pior {piorFinal * 100f:F1} cm)\n");
            Debug.Log(sb.ToString());
        }

        const string Tex = "Assets/PipaVerse/Cenario/vasos/tex/";

        /// <summary>
        /// Texturas dos vasos (30/09/2026): terracota com queima desigual, grão de argila e salitre; terra fotografada
        /// (Texturas/terra_*, CC0); folhas com nervura e ponta seca (agave e palmeirinha, UV por folha feita no Blender)
        /// e copa do arbusto montada com folhas fotografadas (LeafSet010, CC0). Recria as malhas (UVs novas).
        /// </summary>
        [MenuItem("Pipa Verse/Vasos/Texturas realistas")]
        public static void Texturas()
        {
            foreach (var t in Tipos) { Assar(t.fbx, t.malha); Assar(t.fbx + "_plano", t.plano); }
            Aplicar("terracota", Tex + "terracota_cor.png", Tex + "terracota_normal.png", new Vector2(2f, 1f), 0.12f, 0.8f);
            Aplicar("terra_vaso", "Assets/PipaVerse/Texturas/terra_cor.jpg", "Assets/PipaVerse/Texturas/terra_normal.jpg", new Vector2(0.6f, 0.6f), 0.05f, 1f);
            Aplicar("folhas_galho", Tex + "folha_agave_cor.png", Tex + "folha_agave_normal.png", Vector2.one, 0.35f, 0.7f);
            Aplicar("folhas_palma", Tex + "folha_palma_cor.png", Tex + "folha_palma_normal.png", Vector2.one, 0.3f, 0.7f);
            Aplicar("folhas_copa", Tex + "folha_arbusto_cor.png", Tex + "folha_arbusto_normal.png", new Vector2(1.5f, 1.5f), 0.2f, 1f);
            AssetDatabase.SaveAssets();
            Debug.Log("VASOS_TEXTURAS ok");
        }

        static void Aplicar(string mat, string cor, string normal, Vector2 escala, float brilho, float forcaNormal)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{Pasta}/{mat}.mat");
            if (m == null) { Debug.LogWarning("sem material " + mat); return; }
            var imp = AssetImporter.GetAtPath(normal) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(cor));
            m.SetTextureScale("_BaseMap", escala);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            m.SetFloat("_BumpScale", forcaNormal);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Smoothness", brilho);
            EditorUtility.SetDirty(m);
        }

        /// <summary>FBX do Blender → malha com a base da planta na terra do vaso (y = 0,43), atualizada no lugar.</summary>
        static Mesh Assar(string fbx, string cache)
        {
            var caminho = $"Assets/PipaVerse/Resources/Visuals/{fbx}.fbx";
            AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceSynchronousImport);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(caminho);
            var source = model.GetComponentInChildren<MeshFilter>(true);
            var baked = Object.Instantiate(source.sharedMesh);
            var matrix = model.transform.worldToLocalMatrix * source.transform.localToWorldMatrix;
            var vs = baked.vertices;
            for (int i = 0; i < vs.Length; i++) vs[i] = matrix.MultiplyPoint3x4(vs[i]);
            baked.vertices = vs; baked.RecalculateBounds();
            float lift = 0.43f - baked.bounds.min.y;
            for (int i = 0; i < vs.Length; i++) vs[i].y += lift;
            baked.vertices = vs; baked.RecalculateNormals(); baked.RecalculateBounds();
            baked.name = cache;
            var dst = $"{Pasta}/{cache}.asset";
            var velho = AssetDatabase.LoadAssetAtPath<Mesh>(dst);
            if (velho == null) { AssetDatabase.CreateAsset(baked, dst); return baked; }
            EditorUtility.CopySerialized(baked, velho);   // mantém a referência dos prefabs
            velho.name = cache;
            EditorUtility.SetDirty(velho);
            return velho;
        }

        /// <summary>Planta menor por igual, com a base parada na terra do vaso (y = 0,43).</summary>
        static void Encolher(Transform vaso, float k)
        {
            var pl = vaso.Find("planta");
            if (pl == null) return;
            pl.localScale = Vector3.one * k;
            pl.localPosition = new Vector3(0f, 0.43f * (1f - k), 0f);
            Physics.SyncTransforms();
        }

        static Transform Trocar(Transform velho, GameObject prefab)
        {
            if (PrefabUtility.GetCorrespondingObjectFromSource(velho.gameObject) == prefab) return velho;
            var novo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, velho.parent);
            novo.transform.SetPositionAndRotation(velho.position, velho.rotation);
            novo.transform.localScale = velho.localScale;
            var c0 = velho.GetComponent<CapsuleCollider>();
            var nc = novo.GetComponent<CapsuleCollider>();
            if (nc == null) nc = novo.AddComponent<CapsuleCollider>();
            if (c0 != null) { nc.radius = c0.radius; nc.center = c0.center; nc.height = c0.height; nc.direction = c0.direction; }
            foreach (var t in novo.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            novo.transform.SetSiblingIndex(velho.GetSiblingIndex());
            Object.DestroyImmediate(velho.gameObject);
            Physics.SyncTransforms();
            return novo.transform;
        }

        /// <summary>Gira o vaso em passos de 15° e fica com o giro de menor invasão; devolve essa invasão (m).</summary>
        static float MelhorGiro(Transform v, out float melhor)
        {
            var baseRot = v.rotation;
            melhor = float.MaxValue; var mr = baseRot;
            for (int g = 0; g < 24; g++)
            {
                v.rotation = baseRot * Quaternion.Euler(0f, g * 15f, 0f);
                Physics.SyncTransforms();
                float p = Invasao(v);
                if (p < melhor) { melhor = p; mr = v.rotation; if (p <= 0f) break; }
            }
            v.rotation = mr; Physics.SyncTransforms();
            return melhor;
        }

        /// <summary>Quanto a folha entra em algo (parede, grade, muro): raio do caule até cada vértice.</summary>
        static float Invasao(Transform v)
        {
            float pior = 0f;
            foreach (var mf in v.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name != "planta" || mf.sharedMesh == null) continue;
                var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices;
                for (int i = 0; i < vs.Length; i += 3)
                {
                    var w = M.MultiplyPoint3x4(vs[i]); var o = new Vector3(v.position.x, w.y, v.position.z);
                    if (!Physics.Linecast(o, w, out var h, Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) continue;
                    if (h.collider.transform.root.name == "Vasos" || h.collider.transform.IsChildOf(v)) continue;
                    if (h.normal.y > 0.7f && h.point.y < v.position.y + 0.12f) continue;
                    if (h.collider.transform.root.name == "ChaoIrregular" || h.collider.name == "Cuboid_0") continue;
                    pior = Mathf.Max(pior, Vector3.Distance(h.point, w));
                }
            }
            return pior;
        }
    }
}
