// 01/12/2026 (bug 8, APROVADO: "caí pelo mapa na Pracinha da Vila"). Sem cena editada: conserto em runtime, uma vez por carga.
// Medido nas malhas (.asset decodificados em Python, tools da investigação de 01/12):
//  • Cenario/ReeloCity/Malhas/Vila_Patamares_pedra (o sólido dos patamares da Vila: degraus em y = 0, 3, 6, 9 e 13, fundo em
//    y ≈ −0,09) tem 14 triângulos de TOPO virados para BAIXO sem nenhuma face de cima no mesmo lugar: 2,2 m² em y = 6 a ~8 m a
//    leste da Pracinha (x −19,9..−14,4, z −26,3..−21,2), mais 2,7 m² em y = 6 (x 31..42) e 0,2 m² em y = 9. A cápsula do
//    CharacterController ignora triângulo de costas: pisando ali o jogador entra no sólido e cai (o fundo também é virado p/ baixo).
//  • O pipeline da Web piorou: o colisor de inst24_1_tri_pedra_fff4e0_1_1_n passou a ser WebGerado/ColisorSo/0099032707a9…_col
//    (4.461 triângulos, decimada: só 45 triângulos de parede contra 555, furos maiores) e o desenho a Lod/…_q60 (4.790), ambas
//    sem Read/Write (não dá para consertar a malha que está no objeto).
// Conserto: a malha EXATA (cópia legível em Resources/Mundo/Vila_Patamares_pedra_exata, idêntica à do Cenario) volta ao objeto:
//  • COLISOR: todo triângulo com normal.y < −0,9 vira para CIMA (os furos do topo e também o fundo: quem já estiver dentro do
//    sólido para no fundo em vez de cair no vazio); só posições e índices.
//  • DESENHO (LOD0): os furos do topo (normal.y < −0,9, centro > 1 m acima do fundo, sem face de cima no mesmo ponto) viram para
//    cima com vértices próprios (normal para cima, tangente com o sinal trocado); o resto é a malha original.
// Reconhece o objeto pela caixa da malha (centro (0; 6,455; −30,83), meia-caixa (85; 6,545; 79,17)) E pelo nome (malha
// "Vila_Patamares_pedra…", a cópia ColisorSo "0099032707a9…" ou o objeto inst24_1_tri_pedra_fff4e0_1_1_n). Chave da prova:
// CorrecaoPracaVila.Ligar(false) devolve as malhas de antes.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>Furos do chão dos patamares da Vila (Pracinha) tampados em runtime com a malha exata e os triângulos desvirados.</summary>
    public static class CorrecaoPracaVila
    {
        const string Recurso = "Mundo/Vila_Patamares_pedra_exata";
        const string Objeto = "inst24_1_tri_pedra_fff4e0_1_1_n";
        const string ColisorWeb = "0099032707a90d446acb6a13aff74301";   // WebGerado/ColisorSo/0099032707a9…_4300000_col (build de 01/12)
        static readonly Vector3 Centro = new Vector3(0f, 6.455f, -30.83f), Meia = new Vector3(85f, 6.545f, 79.17f);
        const float Tolerancia = 0.3f;

        static Mesh exata, colisor, desenho; static bool tentou;
        static readonly List<(MeshCollider mc, Mesh antes)> colisores = new List<(MeshCollider, Mesh)>();
        static readonly List<(MeshFilter mf, Mesh antes)> filtros = new List<(MeshFilter, Mesh)>();

        /// <summary>true = malhas corrigidas; false = exatamente as de antes.</summary>
        public static bool Ligado { get; private set; } = true;
        /// <summary>Contagens para o log: triângulos virados no colisor e no desenho, objetos trocados.</summary>
        public static int ViradosColisor, ViradosDesenho, Colisores, Desenhos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            for (int i = 0; i < SceneManager.sceneCount; i++) Processar(SceneManager.GetSceneAt(i));
        }

        static void AoCarregar(Scene s, LoadSceneMode m) => Processar(s);

        /// <summary>A caixa da malha é a dos patamares da Vila (vale para a original, a decimada e a cópia só de colisão).</summary>
        static bool Caixa(Mesh m)
        {
            var b = m.bounds;
            return Mathf.Abs(b.center.x - Centro.x) < Tolerancia && Mathf.Abs(b.center.y - Centro.y) < Tolerancia && Mathf.Abs(b.center.z - Centro.z) < Tolerancia
                && Mathf.Abs(b.extents.x - Meia.x) < Tolerancia && Mathf.Abs(b.extents.y - Meia.y) < Tolerancia && Mathf.Abs(b.extents.z - Meia.z) < Tolerancia;
        }

        static bool EhNossa(Mesh m) => m == colisor || m == desenho;

        /// <summary>Troca colisor e desenho dos patamares numa cena carregada (idempotente; cenas do anel médio/longe só têm cópias de LOD).</summary>
        public static void Processar(Scene s)
        {
            if (!s.isLoaded || s.name.StartsWith("Medio_") || s.name.StartsWith("Longe_")) return;
            foreach (var raiz in s.GetRootGameObjects())
            {
                foreach (var mc in raiz.GetComponentsInChildren<MeshCollider>(true))
                {
                    var m = mc.sharedMesh;
                    if (m == null || EhNossa(m) || !Caixa(m)) continue;   // a caixa primeiro: sem alocar o nome das outras malhas
                    if (!(m.name.Contains("Vila_Patamares_pedra") || m.name.StartsWith(ColisorWeb) || mc.gameObject.name.StartsWith(Objeto))) continue;
                    if (!Preparar()) return;
                    colisores.Add((mc, m)); Colisores++;
                    if (Ligado) mc.sharedMesh = colisor;
                }
                foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = mf.sharedMesh;
                    if (m == null || EhNossa(m) || !Caixa(m)) continue;
                    // só o LOD0 (o objeto ou a malha de nome original/_q60); _LOD1/_LOD2 e cópias _medio ficam (somem de longe)
                    if (!(mf.gameObject.name == Objeto || m.name.Contains("Vila_Patamares_pedra"))) continue;
                    if (!Preparar()) return;
                    filtros.Add((mf, m)); Desenhos++;
                    if (Ligado) mf.sharedMesh = desenho;
                }
            }
        }

        /// <summary>Monta (uma vez) as duas malhas corrigidas a partir da cópia exata em Resources.</summary>
        static bool Preparar()
        {
            if (colisor != null && desenho != null) return true;
            if (tentou) return false;
            tentou = true;
            exata = Resources.Load<Mesh>(Recurso);
            if (exata == null || !exata.isReadable) { Debug.LogWarning("[CorrecaoPracaVila] malha exata ausente ou sem Read/Write: " + Recurso); return false; }
            float t0 = Time.realtimeSinceStartup;
            var v = exata.vertices;
            float fundo = exata.bounds.min.y;

            // ---- colisor: só posições; toda face virada para baixo (topo furado e fundo) passa a olhar para cima
            colisor = new Mesh { name = "Vila_Patamares_pedra_colisor_corrigido" };
            colisor.indexFormat = v.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            colisor.SetVertices(v);
            var todos = new List<int>();
            for (int s = 0; s < exata.subMeshCount; s++)
            {
                var t = exata.GetTriangles(s);
                for (int k = 0; k + 2 < t.Length; k += 3)
                {
                    int a = t[k], b = t[k + 1], c = t[k + 2];
                    var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                    if (n.sqrMagnitude < 1e-12f) continue;   // degenerado (área zero): o PhysX descartaria
                    if (n.normalized.y < -0.9f) { todos.Add(a); todos.Add(c); todos.Add(b); ViradosColisor++; }
                    else { todos.Add(a); todos.Add(b); todos.Add(c); }
                }
            }
            colisor.SetTriangles(todos, 0, true);
            colisor.RecalculateBounds();

            // ---- desenho: a malha original; só os furos do topo viram, com vértices novos (normal para cima)
            desenho = Object.Instantiate(exata); desenho.name = "Vila_Patamares_pedra_corrigida";
            var nor = new List<Vector3>(); exata.GetNormals(nor);
            var tan = new List<Vector4>(); exata.GetTangents(tan);
            var uv = new List<Vector2>(); exata.GetUVs(0, uv);
            var pos = new List<Vector3>(v);
            bool temN = nor.Count == v.Length, temT = tan.Count == v.Length, temUv = uv.Count == v.Length;
            // faces de cima (para saber se um triângulo de baixo é furo ou só uma face dupla com outra de cima no mesmo lugar)
            var cima = new List<int>();
            for (int s = 0; s < exata.subMeshCount; s++)
            {
                var t = exata.GetTriangles(s);
                for (int k = 0; k + 2 < t.Length; k += 3)
                {
                    var n = Vector3.Cross(v[t[k + 1]] - v[t[k]], v[t[k + 2]] - v[t[k]]);
                    if (n.sqrMagnitude > 1e-12f && n.normalized.y > 0.9f) { cima.Add(t[k]); cima.Add(t[k + 1]); cima.Add(t[k + 2]); }
                }
            }
            var subs = new List<int>[exata.subMeshCount];
            for (int s = 0; s < exata.subMeshCount; s++)
            {
                var t = exata.GetTriangles(s); var l = new List<int>(t.Length);
                for (int k = 0; k + 2 < t.Length; k += 3)
                {
                    int a = t[k], b = t[k + 1], c = t[k + 2];
                    var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                    float cy = (v[a].y + v[b].y + v[c].y) / 3f;
                    bool furo = n.sqrMagnitude > 1e-6f && n.normalized.y < -0.9f && cy > fundo + 1f && !Coberto(v, cima, (v[a] + v[b] + v[c]) / 3f);
                    if (!furo) { l.Add(a); l.Add(b); l.Add(c); continue; }
                    // vértices próprios na ordem a, c, b (virado): normal para cima, tangente com a mão trocada, mesmo UV
                    foreach (int i in new[] { a, c, b })
                    {
                        l.Add(pos.Count); pos.Add(v[i]);
                        if (temN) nor.Add(-nor[i]);
                        if (temT) { var tg = tan[i]; tan.Add(new Vector4(tg.x, tg.y, tg.z, -tg.w)); }
                        if (temUv) uv.Add(uv[i]);
                    }
                    ViradosDesenho++;
                }
                subs[s] = l;
            }
            if (pos.Count > 65535) desenho.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            desenho.SetVertices(pos);
            if (temN) desenho.SetNormals(nor);
            if (temT) desenho.SetTangents(tan);
            if (temUv) desenho.SetUVs(0, uv);
            for (int s = 0; s < subs.Length; s++) desenho.SetTriangles(subs[s], s, false);
            desenho.bounds = exata.bounds;
            desenho.UploadMeshData(true);   // a placa fica com ela; a cópia da CPU sai (ninguém lê o desenho)
            Resources.UnloadAsset(exata); exata = null;   // as duas cópias já estão prontas
            Debug.Log($"[CorrecaoPracaVila] colisor exato com {ViradosColisor} faces desviradas; desenho com {ViradosDesenho} furos tampados ({(Time.realtimeSinceStartup - t0) * 1000f:F0} ms)");
            return true;
        }

        /// <summary>Há face de cima na mesma altura (±5 cm) cobrindo o ponto p (no plano XZ)?</summary>
        static bool Coberto(Vector3[] v, List<int> cima, Vector3 p)
        {
            for (int k = 0; k + 2 < cima.Count; k += 3)
            {
                Vector3 a = v[cima[k]], b = v[cima[k + 1]], c = v[cima[k + 2]];
                if (Mathf.Abs((a.y + b.y + c.y) / 3f - p.y) > 0.05f) continue;
                float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(d) < 1e-9f) continue;
                float l1 = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d;
                float l2 = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d;
                if (l1 > -1e-4f && l2 > -1e-4f && 1f - l1 - l2 > -1e-4f) return true;
            }
            return false;
        }

        /// <summary>Chave da prova: true = malhas corrigidas; false = exatamente as de antes.</summary>
        public static void Ligar(bool ligar)
        {
            Ligado = ligar;
            colisores.RemoveAll(x => x.mc == null); filtros.RemoveAll(x => x.mf == null);
            foreach (var (mc, antes) in colisores) mc.sharedMesh = ligar ? colisor : antes;
            foreach (var (mf, antes) in filtros) mf.sharedMesh = ligar ? desenho : antes;
        }
    }
}
