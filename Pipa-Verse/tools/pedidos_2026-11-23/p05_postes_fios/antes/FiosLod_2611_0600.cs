// P05 POSTES_FIOS_LOD (26/11) — vai para Assets/PipaVerse/Scripts/FiosLod.cs só na vaga (Unity fechado).
// Defeito: fio = tubo Ø14 mm (tools/energia/cidade/gerar_rede_blender.py:278) fica < 1 px além de ~13 m e vira traços soltos no céu.
// O shader de espessura mínima resolveu, mas foi reprovado pelo fps (Poste_33 20,2 → 17,2 na vaga de 05:05). Por ordem do coordenador:
// cabo mais grosso por LOD de MALHA. Cada cabo (material Cabo_* ou CF_Fio*) ganha um LODGroup: LOD0 = a malha de hoje (perto, igual);
// LOD1 = a MESMA malha com o tubo empurrado pela normal (raio 7 mm → ~2 cm, Ø ≈ 1,3 px a 30 m em 1080 linhas), a partir de ~25 m.
// As normais do tubo são radiais (cos 1,000 medido nas malhas _P05I): o eixo não se mexe, as pontas ficam no isolador (0,00 mm).
// Fios de fachada já dentro do LODGroup da casa (LOD1_CF_Fio, LOD2_…): troca só a malha dos níveis ≥ 1 (só aparecem de longe).
// Sem cena editada: monta ao carregar cada cena. Chave para a prova: FiosLod.Ligar(false) força o LOD0 (= como antes).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>Fios elétricos e de fachada mais grossos de longe por LOD de malha (P05, 26/11).</summary>
    public static class FiosLod
    {
        /// <summary>Raio do tubo no LOD de longe (m).</summary>
        public const float RaioLonge = 0.02f;
        /// <summary>Raio real do tubo de hoje (m), do gerador da rede.</summary>
        public const float RaioReal = 0.007f;
        /// <summary>Distância (m) do centro do cabo em que o LOD1 entra.</summary>
        public const float DistTroca = 25f;

        static readonly Dictionary<Mesh, Mesh> grossas = new Dictionary<Mesh, Mesh>();
        static readonly List<LODGroup> grupos = new List<LODGroup>();
        static readonly List<(MeshFilter mf, Mesh fina, Mesh grossa)> trocadas = new List<(MeshFilter, Mesh, Mesh)>();

        /// <summary>true = LOD de longe ativo; false = sempre a malha de hoje (para comparar no mesmo Play).</summary>
        public static bool Ligado { get; private set; } = true;
        /// <summary>Contagens para o log da vaga.</summary>
        public static int Cabos, Fachada, Pulados, Malhas; static float ms;
        /// <summary>Resumo de uma linha para o log.</summary>
        public static string Relatorio => $"FiosLod: cabos com LODGroup {Cabos}, fios de fachada trocados {Fachada}, malhas grossas {Malhas}, pulados {Pulados} (malha combinada/ilegível/sem normal), {ms:F1} ms ao todo, ligado {Ligado}";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            for (int i = 0; i < SceneManager.sceneCount; i++) Processar(SceneManager.GetSceneAt(i));
        }

        static void AoCarregar(Scene s, LoadSceneMode m) => Processar(s);

        static bool EhFio(Material m) => m != null && (m.name.StartsWith("Cabo_") || m.name.StartsWith("CF_Fio"));

        /// <summary>Monta os LODs dos fios de uma cena carregada (idempotente).</summary>
        public static void Processar(Scene s)
        {
            if (!s.isLoaded) return;
            float t0 = Time.realtimeSinceStartup;
            float tanMeio = Mathf.Tan(0.5f * Mathf.Deg2Rad * (Camera.main ? Camera.main.fieldOfView : 60f));
            float bias = Mathf.Max(QualitySettings.lodBias, 0.01f);
            foreach (var raiz in s.GetRootGameObjects())
                foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!EhFio(mr.sharedMaterial) || mr.name.EndsWith("_longe")) continue;
                    var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                    var pai = mr.GetComponentInParent<LODGroup>();
                    if (pai != null)
                    {   // fio de fachada dentro do LOD da casa: só os níveis de longe (LOD1_, LOD2_…) ganham a malha grossa
                        if (pai.gameObject == mr.gameObject) continue;   // já montado
                        if (!(mr.name.StartsWith("LOD") && mr.name.Length > 3 && char.IsDigit(mr.name[3]) && mr.name[3] != '0')) continue;
                        if (trocadas.Exists(x => x.mf == mf)) continue;
                        var gf = Grossa(mf.sharedMesh); if (gf == null) { Pulados++; continue; }
                        trocadas.Add((mf, mf.sharedMesh, gf)); if (Ligado) mf.sharedMesh = gf; Fachada++; continue;
                    }
                    var g = Grossa(mf.sharedMesh); if (g == null) { Pulados++; continue; }
                    var go = new GameObject(mr.name + "_longe"); go.transform.SetParent(mr.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = g;
                    var r2 = go.AddComponent<MeshRenderer>(); r2.sharedMaterials = mr.sharedMaterials;
                    r2.shadowCastingMode = ShadowCastingMode.Off; r2.receiveShadows = false;   // a sombra continua a do tubo real (LOD0)
                    var lg = mr.gameObject.AddComponent<LODGroup>();
                    lg.SetLODs(new[] { new LOD(0.5f, new Renderer[] { mr }), new LOD(0f, new Renderer[] { r2 }) });
                    lg.RecalculateBounds();
                    // troca quando o centro do cabo passa de DistTroca: altura relativa = size / (2·d·tan(fov/2)), corrigida pelo lodBias
                    float t = Mathf.Clamp(lg.size / (2f * DistTroca * tanMeio) / bias, 0.002f, 0.98f);
                    lg.SetLODs(new[] { new LOD(t, new Renderer[] { mr }), new LOD(0f, new Renderer[] { r2 }) });
                    lg.fadeMode = LODFadeMode.None;
                    if (!Ligado) lg.ForceLOD(0);
                    grupos.Add(lg); Cabos++;
                }
            ms += (Time.realtimeSinceStartup - t0) * 1000f;
        }

        /// <summary>Mesma malha com o tubo empurrado pela normal até RaioLonge; null se a malha não puder ser lida.</summary>
        static Mesh Grossa(Mesh m)
        {
            if (grossas.TryGetValue(m, out var g)) return g;
            g = null;
            if (m.isReadable && !m.name.StartsWith("Combined Mesh"))
            {
                var v = m.vertices; var n = m.normals;
                if (n != null && n.Length == v.Length && v.Length > 0)
                {
                    float d = RaioLonge - RaioReal;
                    for (int i = 0; i < v.Length; i++) v[i] += n[i] * d;
                    g = Object.Instantiate(m); g.name = m.name + "_grossa"; g.vertices = v; g.RecalculateBounds(); g.UploadMeshData(true); Malhas++;
                }
            }
            grossas[m] = g; return g;
        }

        /// <summary>Chave da prova: true = LOD de longe; false = sempre a malha de hoje.</summary>
        public static void Ligar(bool ligar)
        {
            Ligado = ligar;
            grupos.RemoveAll(x => x == null);
            foreach (var lg in grupos) lg.ForceLOD(ligar ? -1 : 0);
            trocadas.RemoveAll(x => x.mf == null);
            foreach (var (mf, fina, grossa) in trocadas) mf.sharedMesh = ligar ? grossa : fina;
        }
    }
}
