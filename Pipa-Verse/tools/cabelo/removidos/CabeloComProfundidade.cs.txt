using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Cabelo dos avatares Genies sem mechas de trás aparecendo por cima das da frente (09/10/2026; Eduardo: "ainda tá bugado quando
    /// mexe a câmera, quando sobe a escada e quando sobe na bike… todas as animações").
    /// CAUSA: o shader do cabelo do Genies (MegaHair_P) é transparente e não grava profundidade; a ordem de desenho dos cartões de
    /// mecha muda com o ângulo da câmera → buracos, mechas cortadas, couro aparecendo.
    /// CORREÇÃO (técnica padrão de cabelo de cartões): para cada avatar, uma cópia INVISÍVEL só com os triângulos do cabelo, presa
    /// aos MESMOS ossos (acompanha animação e física igualzinho), desenhada logo antes do cabelo com o shader
    /// PipaVerse/CabeloProfundidade: grava só a profundidade das partes sólidas das mechas (recorte pela transparência da própria
    /// textura). Depois o cabelo transparente do Genies só aparece na mecha da frente. Nada do Genies é alterado.
    /// </summary>
    public class CabeloComProfundidade : MonoBehaviour
    {
        class Par { public SkinnedMeshRenderer origem, copia; public Material mat; public Texture tex; public int sub; public Mesh fonte; }

        static Shader shader;
        static readonly Dictionary<(Mesh, int), Mesh> malhas = new Dictionary<(Mesh, int), Mesh>();
        readonly List<Par> pares = new List<Par>();
        readonly HashSet<SkinnedMeshRenderer> vistos = new HashSet<SkinnedMeshRenderer>();
        float proximaBusca;
        public static int Ativos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            shader = Resources.Load<Shader>("Cabelo/CabeloProfundidade");
            if (shader == null) { Debug.LogWarning("CabeloProfundidade: shader não encontrado"); return; }
            DontDestroyOnLoad(new GameObject("CabeloComProfundidade").AddComponent<CabeloComProfundidade>().gameObject);
        }

        static int SubDeCabelo(Material[] ms)
        {
            for (int i = 0; i < ms.Length; i++)
                if (ms[i] != null && ms[i].shader != null && ms[i].shader.name.Contains("MegaHair")) return i;
            return -1;
        }

        /// <summary>Malha só com os triângulos do cabelo (vértices, UV, pesos e bindposes copiados da original).</summary>
        static Mesh SoCabelo(Mesh m, int sub)
        {
            if (malhas.TryGetValue((m, sub), out var pronta) && pronta != null) return pronta;
            if (!m.isReadable) return null;
            var tri = m.GetTriangles(sub);
            var mapa = new Dictionary<int, int>(); var usados = new List<int>();
            for (int i = 0; i < tri.Length; i++) if (!mapa.ContainsKey(tri[i])) { mapa[tri[i]] = usados.Count; usados.Add(tri[i]); }
            var vs = m.vertices; var uv = m.uv;
            var bpv = m.GetBonesPerVertex(); var pesos = m.GetAllBoneWeights();
            var inicio = new int[bpv.Length]; int acc = 0; for (int i = 0; i < bpv.Length; i++) { inicio[i] = acc; acc += bpv[i]; }
            var nv = new Vector3[usados.Count]; var nuv = new Vector2[usados.Count];
            var nbpv = new Unity.Collections.NativeArray<byte>(usados.Count, Unity.Collections.Allocator.Temp);
            var lista = new List<BoneWeight1>();
            for (int k = 0; k < usados.Count; k++)
            {
                int o = usados[k]; nv[k] = vs[o]; if (uv != null && uv.Length > o) nuv[k] = uv[o];
                nbpv[k] = bpv[o]; for (int j = 0; j < bpv[o]; j++) lista.Add(pesos[inicio[o] + j]);
            }
            var nt = new int[tri.Length]; for (int i = 0; i < tri.Length; i++) nt[i] = mapa[tri[i]];
            var r = new Mesh { name = m.name + "_cabelo_prof", indexFormat = usados.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            r.vertices = nv; r.uv = nuv; r.triangles = nt;
            var npesos = new Unity.Collections.NativeArray<BoneWeight1>(lista.ToArray(), Unity.Collections.Allocator.Temp);
            r.SetBoneWeights(nbpv, npesos); npesos.Dispose(); nbpv.Dispose();
            r.bindposes = m.bindposes; r.RecalculateBounds(); r.UploadMeshData(true);
            malhas[(m, sub)] = r;
            return r;
        }

        void Buscar()
        {
            foreach (var smr in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                if (smr == null || vistos.Contains(smr) || smr.sharedMesh == null || smr.name == "CabeloProfundidade") continue;
                var ms = smr.sharedMaterials; int sub = SubDeCabelo(ms);
                if (sub < 0) continue;
                var tex = ms[sub].HasProperty("_AlbedoTransparency") ? ms[sub].GetTexture("_AlbedoTransparency") : null;
                var malha = SoCabelo(smr.sharedMesh, sub);
                if (malha == null || tex == null) continue;
                vistos.Add(smr);
                var go = new GameObject("CabeloProfundidade"); go.layer = smr.gameObject.layer;
                go.transform.SetParent(smr.transform.parent, false);
                go.transform.localPosition = smr.transform.localPosition; go.transform.localRotation = smr.transform.localRotation; go.transform.localScale = smr.transform.localScale;
                var c = go.AddComponent<SkinnedMeshRenderer>();
                c.sharedMesh = malha; c.bones = smr.bones; c.rootBone = smr.rootBone; c.localBounds = smr.localBounds; c.updateWhenOffscreen = smr.updateWhenOffscreen;
                c.shadowCastingMode = ShadowCastingMode.Off; c.receiveShadows = false; c.lightProbeUsage = LightProbeUsage.Off; c.reflectionProbeUsage = ReflectionProbeUsage.Off;
                c.skinnedMotionVectors = false; c.quality = smr.quality;
                var mat = new Material(shader) { name = "cabelo_prof_" + tex.name, renderQueue = 2999 };
                mat.SetTexture("_AlbedoTransparency", tex);
                c.sharedMaterial = mat;
                pares.Add(new Par { origem = smr, copia = c, mat = mat, tex = tex, sub = sub, fonte = smr.sharedMesh });
            }
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= proximaBusca) { proximaBusca = Time.unscaledTime + 1.5f; Buscar(); }
            int ativos = 0;
            for (int i = pares.Count - 1; i >= 0; i--)
            {
                var p = pares[i];
                if (p.origem == null) { if (p.copia != null) Destroy(p.copia.gameObject); if (p.mat != null) Destroy(p.mat); pares.RemoveAt(i); continue; }
                if (p.copia == null) { pares.RemoveAt(i); vistos.Remove(p.origem); continue; }
                // acompanha a original: visível/escondida (casa, LOD), textura (troca de cabelo na barbearia)
                bool ver = p.origem.enabled && p.origem.gameObject.activeInHierarchy;
                if (p.copia.enabled != ver) p.copia.enabled = ver;
                var ms = p.origem.sharedMaterials;
                if (p.sub < ms.Length && ms[p.sub] != null && ms[p.sub].HasProperty("_AlbedoTransparency"))
                {
                    var t = ms[p.sub].GetTexture("_AlbedoTransparency");
                    if (t != null && t != p.tex) { p.tex = t; p.mat.SetTexture("_AlbedoTransparency", t); }
                }
                if (p.origem.sharedMesh != p.fonte || SubDeCabelo(ms) != p.sub) { Destroy(p.copia.gameObject); vistos.Remove(p.origem); pares.RemoveAt(i); continue; }   // cabelo trocado
                if (ver) ativos++;
            }
            Ativos = ativos;
        }
    }
}
