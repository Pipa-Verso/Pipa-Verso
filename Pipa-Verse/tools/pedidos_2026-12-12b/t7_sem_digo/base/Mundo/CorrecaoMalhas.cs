// 01/12/2026 (bug 5 "meio-fio sem lateral, tudo aberto" e toldos sem espessura, APROVADOS). Sem cena editada: as malhas de
// calçada/canteiro/quadra (CorrecaoCalcadas) e as lonas dos toldos (CorrecaoToldos) são consertadas em RUNTIME, uma vez por
// malha compartilhada, quando a cena (inclusive as cenas de setor Perto_/Medio_) carrega. Este arquivo é o motor comum:
//  • acha os MeshFilter de cada tipo na cena carregada (pelo nome do objeto ou da malha) e põe numa fila;
//  • a fila anda no máximo OrcamentoMs por quadro (CorrecaoMalhasExecutor) — a carga do setor não ganha um quadro longo;
//  • cache por malha original: o pedaço do Perto e a cópia _medio usam a MESMA malha → uma correção só; a malha corrigida é
//    solta (Destroy) quando nenhum objeto vivo usa mais (o setor descarregou) — nada vaza com o streaming. O cache guarda só o
//    instanceID da original (referência C# seguraria a malha do bundle na memória);
//  • malha sem Read/Write não pode ser lida na build: fica como está e conta em semLeitura (aviso no log, poucas vezes).
//    Em 01/12 o m_IsReadable foi LIGADO (lista em _X_backup/antes_correcoes_2026-12-01/legiveis_bug5.txt) nos pedaços atuais
//    de WebGerado/PisosCelula (Calcadas_t18 #26, Canteiros #27, Ilhas #28, Lotes #31, Quadras #32, Praças #33) e nas malhas
//    Toldo_lona* (Vila_Casas.asset) e Toldos* (Quadra_*.asset). ATENÇÃO: WebSetoresCenas.RecortarPisos (grava os pedaços com
//    m_IsReadable = false) e WebMalhasLegiveis.Aplicar (desliga o Read/Write do resto) desfazem isso na próxima divisão
//    completa (WebOtimizar.Windows/WindowsSoSetores) — lá estas malhas têm de entrar como exceção (leitura em runtime).
// Chave da prova: CorrecaoMalhas.Ligar(false) devolve exatamente as malhas de antes; Ligar(true) põe as corrigidas de novo.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>Motor das correções de malha em runtime (calçadas e toldos): fila com orçamento por quadro e cache por malha.</summary>
    public static class CorrecaoMalhas
    {
        /// <summary>Um tipo de correção: quem serve (MeshFilter) e como corrigir (malha nova, ou null = nada a fazer).</summary>
        public sealed class Tipo
        {
            public string nome;
            public System.Func<MeshFilter, bool> serve;
            public System.Func<Mesh, Mesh> corrigir;
            /// <summary>Contagens para o log: malhas corrigidas, objetos trocados, malhas sem Read/Write, malhas sem nada a fazer.</summary>
            public int malhas, objetos, semLeitura, nada; public float ms;
        }

        /// <summary>Tempo de trabalho por quadro (ms); o resto espera o quadro seguinte.</summary>
        public const float OrcamentoMs = 4f;

        static Tipo[] tipos;
        static Tipo[] Tipos => tipos ??= new[] { CorrecaoCalcadas.Tipo, CorrecaoToldos.Tipo };

        /// <summary>Malha corrigida + a original (só enquanto algum objeto usa a corrigida) + quem usa.</summary>
        class Entrada { public Mesh original, corrigida; public readonly List<MeshFilter> usos = new List<MeshFilter>(); }
        static readonly Dictionary<int, Entrada> cache = new Dictionary<int, Entrada>();   // instanceID da original
        static readonly HashSet<int> semNada = new HashSet<int>();                            // originais sem nada a fazer / sem leitura
        static readonly HashSet<int> corrigidas = new HashSet<int>();                         // instanceID das malhas que nós criamos
        static readonly Queue<(MeshFilter mf, Tipo tipo)> fila = new Queue<(MeshFilter, Tipo)>();
        static readonly HashSet<MeshFilter> naFila = new HashSet<MeshFilter>();
        static int avisos;

        /// <summary>true = malhas corrigidas; false = exatamente as de antes.</summary>
        public static bool Ligado { get; private set; } = true;
        /// <summary>Itens esperando na fila.</summary>
        public static int Pendentes => fila.Count;

        /// <summary>Resumo de uma linha para o log.</summary>
        public static string Relatorio
        {
            get
            {
                var sb = new System.Text.StringBuilder($"CorrecaoMalhas: ligado {Ligado}, na fila {fila.Count}, corrigidas vivas {cache.Count}");
                foreach (var t in Tipos) sb.Append($" | {t.nome}: {t.malhas} malhas corrigidas, {t.objetos} objetos, {t.nada} sem nada a fazer, {t.semLeitura} sem Read/Write, {t.ms:F0} ms");
                sb.Append(" | ").Append(CorrecaoCalcadas.Relatorio).Append(" | ").Append(CorrecaoToldos.Relatorio);
                return sb.ToString();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { cache.Clear(); semNada.Clear(); corrigidas.Clear(); fila.Clear(); naFila.Clear(); avisos = 0; Ligado = true; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            SceneManager.sceneUnloaded -= AoDescarregar; SceneManager.sceneUnloaded += AoDescarregar;
            for (int i = 0; i < SceneManager.sceneCount; i++) Procurar(SceneManager.GetSceneAt(i));
        }

        static void AoCarregar(Scene s, LoadSceneMode m) => Procurar(s);
        static void AoDescarregar(Scene s) => Limpar();

        /// <summary>Põe na fila os MeshFilter da cena que algum tipo atende (idempotente).</summary>
        public static void Procurar(Scene s)
        {
            if (!s.isLoaded) return;
            var tps = Tipos;
            foreach (var raiz in s.GetRootGameObjects())
                foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf == null) continue;
                    var m = mf.sharedMesh; if (m == null) continue;
                    foreach (var t in tps)
                    {
                        if (!t.serve(mf)) continue;
                        int id = m.GetInstanceID();
                        if (!naFila.Contains(mf) && !corrigidas.Contains(id) && !semNada.Contains(id)) { fila.Enqueue((mf, t)); naFila.Add(mf); }
                        break;
                    }
                }
            if (fila.Count > 0) CorrecaoMalhasExecutor.Garantir();
        }

        /// <summary>Anda a fila até o orçamento do quadro (chamado pelo CorrecaoMalhasExecutor).</summary>
        internal static void Andar()
        {
            float t0 = Time.realtimeSinceStartup;
            while (fila.Count > 0 && (Time.realtimeSinceStartup - t0) * 1000f < OrcamentoMs)
            {
                var (mf, tipo) = fila.Dequeue(); naFila.Remove(mf);
                if (mf == null) continue;
                var orig = mf.sharedMesh; if (orig == null) continue;
                int id = orig.GetInstanceID();
                if (semNada.Contains(id) || corrigidas.Contains(id)) continue;
                if (!cache.TryGetValue(id, out var e))
                {
                    float t1 = Time.realtimeSinceStartup; Mesh nova = null;
                    if (!orig.isReadable)
                    {
                        tipo.semLeitura++;
                        if (avisos++ < 8) Debug.LogWarning($"[CorrecaoMalhas] {tipo.nome}: malha sem Read/Write na build, fica sem correção: {orig.name} ({mf.name})");
                    }
                    else
                    {
                        try { nova = tipo.corrigir(orig); }
                        catch (System.Exception ex) { Debug.LogWarning($"[CorrecaoMalhas] {tipo.nome}: falhou em {orig.name}: {ex.Message}"); nova = null; }
                        if (nova != null) tipo.malhas++; else tipo.nada++;
                    }
                    tipo.ms += (Time.realtimeSinceStartup - t1) * 1000f;
                    if (nova == null)
                    {
                        if (semNada.Count > 8192) semNada.Clear();   // só instanceID; recomeça se crescer demais com o streaming
                        semNada.Add(id); continue;
                    }
                    e = new Entrada { original = orig, corrigida = nova };
                    cache[id] = e; corrigidas.Add(nova.GetInstanceID());
                }
                if (!e.usos.Contains(mf)) { e.usos.Add(mf); tipo.objetos++; }
                if (Ligado) mf.sharedMesh = e.corrigida;
            }
        }

        /// <summary>Solta as malhas corrigidas que nenhum objeto vivo usa mais (setor descarregado).</summary>
        static void Limpar()
        {
            List<int> sai = null;
            foreach (var kv in cache)
            {
                kv.Value.usos.RemoveAll(x => x == null);
                if (kv.Value.usos.Count == 0 || kv.Value.original == null) (sai ??= new List<int>()).Add(kv.Key);
            }
            if (sai == null) return;
            foreach (var k in sai)
            {
                var e = cache[k]; cache.Remove(k);
                if (e.corrigida != null) { corrigidas.Remove(e.corrigida.GetInstanceID()); Object.Destroy(e.corrigida); }
            }
        }

        /// <summary>Chave da prova: true = malhas corrigidas; false = exatamente as de antes.</summary>
        public static void Ligar(bool ligar)
        {
            Ligado = ligar;
            foreach (var e in cache.Values)
            {
                if (e.corrigida == null || e.original == null) continue;
                e.usos.RemoveAll(x => x == null);
                foreach (var mf in e.usos) mf.sharedMesh = ligar ? e.corrigida : e.original;
            }
        }

        /// <summary>
        /// Cópia editável de uma malha legível: vértices com todos os canais (normal, tangente, cor, UV0–7 com a dimensão original)
        /// e os índices de cada submalha. Vértice novo copia os canais de um vértice de origem (cor/UV) e recebe posição e normal
        /// próprias. <see cref="Montar"/> devolve a malha nova (sem Read/Write: a cópia da CPU é solta).
        /// </summary>
        public sealed class Buffer
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Vector4> T = new List<Vector4>();
            public readonly List<Color32> C = new List<Color32>();
            public readonly List<Vector4>[] U = new List<Vector4>[8];
            readonly int[] dimU = new int[8];
            public readonly bool temN, temT, temC;
            public readonly List<int>[] tri; public readonly MeshTopology[] topo;
            public readonly int nOrig;

            public Buffer(Mesh m)
            {
                m.GetVertices(V); nOrig = V.Count;
                temN = m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal); if (temN) m.GetNormals(N);
                if (N.Count != nOrig) { temN = false; N.Clear(); for (int i = 0; i < nOrig; i++) N.Add(Vector3.up); }
                temT = m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent); if (temT) { m.GetTangents(T); temT = T.Count == nOrig; }
                temC = m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color); if (temC) { m.GetColors(C); temC = C.Count == nOrig; }
                for (int c = 0; c < 8; c++)
                {
                    var at = UnityEngine.Rendering.VertexAttribute.TexCoord0 + c;
                    if (!m.HasVertexAttribute(at)) continue;
                    dimU[c] = m.GetVertexAttributeDimension(at); U[c] = new List<Vector4>(nOrig); m.GetUVs(c, U[c]);
                    if (U[c].Count != nOrig) U[c] = null;
                }
                int ns = m.subMeshCount; tri = new List<int>[ns]; topo = new MeshTopology[ns];
                for (int s = 0; s < ns; s++) { topo[s] = m.GetTopology(s); tri[s] = new List<int>(); m.GetIndices(tri[s], s); }
            }

            /// <summary>Vértice novo: posição e normal dadas, tangente dada (se a malha tem), cor/UV copiadas do vértice de origem.</summary>
            public int Novo(Vector3 p, Vector3 n, Vector4 t, int origem)
            {
                V.Add(p); N.Add(n);
                if (temT) T.Add(t);
                if (temC) C.Add(C[origem]);
                for (int c = 0; c < 8; c++) if (U[c] != null) U[c].Add(U[c][origem]);
                return V.Count - 1;
            }

            /// <summary>Cópia exata do vértice i (todos os canais).</summary>
            public int Copiar(int i) => Novo(V[i], N[i], temT ? T[i] : Vector4.zero, i);

            /// <summary>Troca o UV0 de um vértice (se a malha tem UV0).</summary>
            public void Uv0(int i, Vector2 uv) { if (U[0] != null) U[0][i] = new Vector4(uv.x, uv.y, 0f, 0f); }

            public Mesh Montar(string nome)
            {
                var g = new Mesh { name = nome };
                g.indexFormat = V.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                g.SetVertices(V);
                g.SetNormals(N);
                if (temT) g.SetTangents(T);
                if (temC) g.SetColors(C);
                for (int c = 0; c < 8; c++)
                {
                    var u = U[c]; if (u == null) continue;
                    if (dimU[c] == 2) { var l = new List<Vector2>(u.Count); foreach (var x in u) l.Add(x); g.SetUVs(c, l); }
                    else if (dimU[c] == 3) { var l = new List<Vector3>(u.Count); foreach (var x in u) l.Add(x); g.SetUVs(c, l); }
                    else g.SetUVs(c, u);
                }
                g.subMeshCount = tri.Length;
                for (int s = 0; s < tri.Length; s++) g.SetIndices(tri[s], topo[s], s, false);
                g.RecalculateBounds();
                if (!temN) g.RecalculateNormals();
                g.UploadMeshData(true);
                return g;
            }
        }
    }
}
