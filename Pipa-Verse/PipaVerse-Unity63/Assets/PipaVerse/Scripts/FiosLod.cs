// P05 POSTES_FIOS_PICOTADOS_LOD (26/11) — vai para Assets/PipaVerse/Scripts/FiosLod.cs só na vaga (Unity fechado).
// Defeito: fio = tubo Ø14 mm (tools/energia/cidade/gerar_rede_blender.py:278); na vista do jogador da LN_025 entram 444 cabos
// (Fios_RE_*, Ramal_RE_*, Fios_LN_*), 434 deles com < 0,5 px (os que picotam no céu estão a 100–420 m: 0,03 px).
// Largura em tela = 2r·f/d, f = 788 px (1004 linhas, P[1,1] 1,570) → para ≥ 1,2 px: r ≥ 0,00076·d.
// LOD de MALHA por cabo, dentro do LODGroup que o cabo JÁ TEM (O12): LOD0 = malha de hoje até 25 m (perto, igual);
// LOD1 4 cm até 50 m; LOD2 8 cm até 100 m; LOD3 15 cm até 200 m; além de 200 m o cabo some (Ø14 mm a 200 m = 0,24 arcmin,
// abaixo do que o olho resolve). Engrossar = empurrar pela normal (radial, cos 1,000 medido): o eixo e as pontas não mudam (0,00 mm).
// Vaga de 05:58: o limiar era DIVIDIDO pelo lodBias (troca a ~100 m) e o raio único de 2 cm só vale até ~26 m → nada mudou nas fotos.
// Agora o limiar é MULTIPLICADO pelo lodBias (o Unity compara size·lodBias / (2·d·tan(fov/2)) com o limiar).
// Fios de fachada já dentro do LODGroup da casa (LOD1_CF_Fio, LOD2_…): troca a malha desses níveis pela de 4 cm.
// T02 (26/11, pontos pretos parados no céu): filhos _1/_2 do glTF (BT/telecom) fora do LOD do pai passam a ter LOD próprio (NoGrupo).
// L08 (02/12/2026, item 8 "fiação bugada"): o cabo NUNCA vive mais que o poste nem que o anel MÉDIO. O fim deixa de ser 200 m fixos:
// FimEfetivo = min(200; 0,95·D_poste; Medio − 20), D_poste = 9,3·lodBias/(2·0,04·tan(fov/2)) (poste RE com o fuste no LOD, T30 corrigido)
// e Medio = StreamingSetores.Medio (110/150/170 m; −20 m = meio vão máximo: a célula do poste da ponta está carregada). Recalcula quando
// o lodBias, o fov ou o anel mudam (na próxima cena carregada ou no Ligar). Antes: fio de 60 a 200 m sem poste (PcFraco) = riscos no céu.
// Sem cena editada. Chave da prova: FiosLod.Ligar(false) devolve EXATAMENTE os níveis de antes e esconde as malhas grossas.
// 01/12/2026 (bug 6, "pontinhos no meio dos fios"), medido nas cenas de setor e nos .asset da build de 01/12:
//  • as malhas dos cabos estão SEM Read/Write (P05/*_P05I, I08/*, WebGerado/Lod/*_q50/_q20: m_IsReadable 0) → Grossa() devolve
//    null e o cabo era "pulado" com o corte de antes: 0,0001 no cabo solto (T02) e o 0,006 do WebLod nas cópias _LOD2_medio do anel
//    médio = fio de 1–4 cm visível a quilômetros, sub-pixel = pontos no céu. Agora o pulado some a 200 m como os outros (FimVisivel).
//  • com malha legível, o SetLODs(novos) tirava do grupo os filhos _LOD1/_LOD2 do WebLod (mesma malha, não decimada) — renderizador
//    fora de todo nível do LODGroup desenha SEMPRE, e logo depois o ramo T02 ainda dava a ele um LODGroup próprio. Agora esses
//    renderizadores aposentados ficam desligados (Ligar(false) religa).
//  • ramais (Ramal_*) saíram do jogo (Mundo.SemRamais): não ganham malha grossa.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>Fios elétricos e de fachada com ≥ ~1,2 px de longe por LOD de malha em faixas de distância (P05, 26/11).</summary>
    public static class FiosLod
    {
        /// <summary>Raio real do tubo de hoje (m), do gerador da rede.</summary>
        public const float RaioReal = 0.007f;
        /// <summary>Início de cada faixa (m): LOD1, LOD2, LOD3; FimVisivel = onde o cabo some.</summary>
        public static readonly float[] Faixa = { 11f, 25f, 50f, 100f };   // 26/11: 1 px em d = 2r·f = 2·0,007·788 = 11 m (o fino picotava de 11 a 25 m)
        /// <summary>Raio do tubo em cada faixa (m): ≥ 0,00076·(fim da faixa).</summary>
        public static readonly float[] Raio = { 0.02f, 0.04f, 0.08f, 0.15f };   // r ≥ 0,00076·d no fim de cada faixa (≥ 1,2 px)
        /// <summary>Distância (m) além da qual o cabo some, no máximo (o fim de verdade é <see cref="FimEfetivo"/>).</summary>
        public const float FimVisivel = 200f;
        /// <summary>L08 (02/12): altura (m) do poste RE inteiro (fuste 0–9,3 m) = tamanho do LODGroup do poste com o T30 corrigido.</summary>
        public const float PosteTamanho = 9.3f;
        /// <summary>L08 (02/12): altura relativa de tela em que o poste RE some (último LOD do t07q_aplicar.cs).</summary>
        public const float PosteCorte = 0.04f;
        /// <summary>L08 (02/12): folga (m) antes do fim do anel MÉDIO = meio vão máximo (40 m): a célula do poste da ponta está carregada.</summary>
        public const float FolgaAnel = 20f;
        /// <summary>L08 (02/12): fração da distância de corte do poste até onde o cabo aparece (o cabo some antes do poste).</summary>
        public const float FracaoPoste = 0.95f;

        /// <summary>L08 (02/12): onde o cabo some (m) = min(200; 0,95·D_poste; Medio − 20). Nunca fio sem o poste ou fora do anel.</summary>
        public static float FimEfetivo(float tanMeio, float bias)
        {
            float dPoste = PosteTamanho * bias / (2f * PosteCorte * tanMeio);
            return Mathf.Min(FimVisivel, FracaoPoste * dPoste, PipaVerse.Mundo.StreamingSetores.Medio - FolgaAnel);
        }

        /// <summary>L08 (02/12): início da faixa i (m), sempre antes do fim efetivo (as faixas só encolhem se o fim ficar abaixo de ~120 m).</summary>
        static float InicioFaixa(int i, float fim) => Mathf.Min(Faixa[i], fim * (0.5f + 0.1f * i));
        static float fimUsado = -1f, biasUsado = -1f, tanUsado = -1f;
        /// <summary>L08: último fim efetivo aplicado (m), para o log.</summary>
        public static float FimAtual => fimUsado;

        static readonly Dictionary<(Mesh, int), Mesh> grossas = new Dictionary<(Mesh, int), Mesh>();
        // (grupo, níveis de antes, níveis novos, renderers de longe por faixa)
        static readonly List<(LODGroup lg, LOD[] antes, LOD[] novos, Renderer[] longe)> grupos = new List<(LODGroup, LOD[], LOD[], Renderer[])>();
        // L08: renderizador fino de cada grupo (mesma ordem de grupos), para refazer os limiares quando o lodBias/anel muda
        static readonly List<Renderer> finos = new List<Renderer>();
        static readonly List<(MeshFilter mf, Mesh fina, Mesh grossa)> trocadas = new List<(MeshFilter, Mesh, Mesh)>();
        /// <summary>01/12/2026 (bug 6): renderizadores que saíram do LODGroup no SetLODs(novos) (filhos _LOD1/_LOD2 do WebLod): desligados.</summary>
        static readonly HashSet<Renderer> aposentados = new HashSet<Renderer>();

        /// <summary>true = LOD de longe ativo; false = exatamente como antes.</summary>
        public static bool Ligado { get; private set; } = true;
        /// <summary>Contagens para o log da vaga. Cortados (01/12): pulados (malha sem Read/Write) que agora somem a 200 m.</summary>
        public static int Cabos, Fachada, Pulados, Malhas, Cortados, Aposentados; static float ms;

        /// <summary>Resumo de uma linha para o log, com quantos cabos de cada faixa estão sendo desenhados agora.</summary>
        public static string Relatorio
        {
            get
            {
                int[] vis = new int[Faixa.Length]; int fino = 0;
                foreach (var g in grupos)
                {
                    if (g.lg == null) continue;
                    var r0 = g.antes.Length > 0 && g.antes[0].renderers.Length > 0 ? g.antes[0].renderers[0] : null;
                    if (r0 != null && r0.isVisible) fino++;
                    for (int i = 0; i < g.longe.Length; i++) if (g.longe[i] != null && g.longe[i].isVisible) vis[i]++;
                }
                return $"FiosLod: cabos {Cabos}, fachada {Fachada}, malhas grossas {Malhas}, pulados {Pulados} (cortados no fim {Cortados}), aposentados {Aposentados}, {ms:F0} ms | ligado {Ligado} | fim {fimUsado:F0} m | desenhados agora: fino {fino}, 4 cm {vis[0]}, 8 cm {vis[1]}, 15 cm {vis[2]}";
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            for (int i = 0; i < SceneManager.sceneCount; i++) Processar(SceneManager.GetSceneAt(i));
        }

        static void AoCarregar(Scene s, LoadSceneMode m) => Processar(s);

        static bool EhFio(Material m) => m != null && (m.name.StartsWith("Cabo_") || m.name.StartsWith("CF_Fio"));

        /// <summary>T02 (26/11): o renderizador está em algum nível do LODGroup? (fio de fachada da casa: sim; filho _1/_2 do glTF: não)</summary>
        static bool NoGrupo(LODGroup lg, Renderer r)
        {
            foreach (var l in lg.GetLODs()) foreach (var x in l.renderers) if (x == r) return true;
            return false;
        }

        /// <summary>Altura relativa de tela em que o cabo (tamanho do grupo) fica a d metros, já com o lodBias.</summary>
        static float Altura(float size, float d, float tanMeio, float bias) => size * bias / (2f * d * tanMeio);

        /// <summary>Monta os LODs dos fios de uma cena carregada (idempotente).</summary>
        public static void Processar(Scene s)
        {
            if (!s.isLoaded) return;
            float t0 = Time.realtimeSinceStartup;
            float tanMeio = Mathf.Tan(0.5f * Mathf.Deg2Rad * (Camera.main ? Camera.main.fieldOfView : 60f));
            float bias = Mathf.Max(QualitySettings.lodBias, 0.01f);
            float fim = FimEfetivo(tanMeio, bias);
            // L08: lodBias/fov/anel mudaram desde a última cena → os grupos já montados passam ao fim novo
            if (grupos.Count > 0 && (Mathf.Abs(fim - fimUsado) > 0.5f || Mathf.Abs(bias - biasUsado) > 0.001f || Mathf.Abs(tanMeio - tanUsado) > 0.001f)) Recalcular(tanMeio, bias, fim);
            fimUsado = fim; biasUsado = bias; tanUsado = tanMeio;
            foreach (var raiz in s.GetRootGameObjects())
                foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!EhFio(mr.sharedMaterial) || mr.name.Contains("_longe")) continue;
                    if (aposentados.Contains(mr)) continue;                                        // 01/12: saiu do grupo do pai (desligado)
                    if (Mundo.SemRamais.Ligado && Mundo.SemRamais.EhRamal(mr.name)) continue;     // 01/12: ramal desativado (SemRamais)
                    var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                    var pai = mr.GetComponentInParent<LODGroup>();
                    // T02 (26/11): o glTF parte o cabo de 3 materiais em pai + filhos "_1"/"_2" (BT e telecom, pretos); nas cenas Perto o
                    // LODGroup do pai lista só o renderizador do pai. Filho FORA de todo LOD do pai = cabo solto: ganha LODGroup próprio
                    // (antes caía no ramo "fachada" e era pulado: 1.792 cabos pretos sem malha grossa e sem corte a 200 m = pontos no céu).
                    if (pai != null && pai.gameObject != mr.gameObject && !NoGrupo(pai, mr)) pai = null;
                    if (pai != null && pai.gameObject != mr.gameObject)
                    {   // fio de fachada dentro do LOD da casa: só os níveis de longe (LOD1_, LOD2_…) ganham a malha de 4 cm
                        if (!(mr.name.StartsWith("LOD") && mr.name.Length > 3 && char.IsDigit(mr.name[3]) && mr.name[3] != '0')) continue;
                        if (trocadas.Exists(x => x.mf == mf)) continue;
                        var gf = Grossa(mf.sharedMesh, 0); if (gf == null) { Pulados++; continue; }
                        trocadas.Add((mf, mf.sharedMesh, gf)); if (Ligado) mf.sharedMesh = gf; Fachada++; continue;
                    }
                    var lg = pai != null ? pai : mr.gameObject.AddComponent<LODGroup>();
                    if (grupos.Exists(x => x.lg == lg)) continue;
                    var antes = pai != null ? lg.GetLODs() : new[] { new LOD(0.0001f, new Renderer[] { mr }) };
                    if (pai == null) { lg.SetLODs(antes); lg.RecalculateBounds(); lg.fadeMode = LODFadeMode.None; }
                    float corteAntes = antes.Length > 0 ? antes[antes.Length - 1].screenRelativeTransitionHeight : 0f;
                    var longe = new Renderer[Faixa.Length]; bool ok = true;
                    for (int i = 0; i < Faixa.Length; i++) { var g = Grossa(mf.sharedMesh, i); if (g == null) { ok = false; break; } longe[i] = Longe(mr, g, i); }
                    float size = lg.size;
                    if (!ok)
                    {
                        foreach (var r in longe) if (r != null) Object.Destroy(r.gameObject);
                        // 01/12/2026 (bug 6): malha sem Read/Write não engrossa; os níveis de perto ficam os mesmos, mas o último corte sobe até
                        // a altura de tela dos 200 m (antes: 0,0001 / 0,006 = fino visível a km, pontos no céu)
                        if (antes.Length > 0)
                        {   // L08 (02/12): o corte vai até o fim efetivo (não 200 m fixos), como os cabos engrossados
                            var curto = Curto(antes, size, tanMeio, bias, fim);
                            if (Ligado) lg.SetLODs(curto);
                            grupos.Add((lg, antes, curto, new Renderer[0])); finos.Add(mr); Cortados++;
                        }
                        Pulados++; continue;
                    }
                    // limiares decrescentes: LOD k vale enquanto a altura > t[k]; o último corte não fica abaixo do corte de antes
                    var novos = Niveis(size, mr, longe, tanMeio, bias, fim, corteAntes);
                    if (Ligado) lg.SetLODs(novos); else foreach (var r in longe) r.enabled = false;
                    // 01/12/2026 (bug 6): o que estava nos níveis de antes e não está nos novos (filhos _LOD1/_LOD2 do WebLod) sairia do
                    // controle do grupo e desenharia sempre — fica desligado enquanto o LOD novo estiver ativo
                    foreach (var l in antes)
                        if (l.renderers != null)
                            foreach (var r in l.renderers)
                                if (r != null && r != mr && aposentados.Add(r)) { Aposentados++; if (Ligado) r.enabled = false; }
                    grupos.Add((lg, antes, novos, longe)); finos.Add(mr); Cabos++;
                }
            ms += (Time.realtimeSinceStartup - t0) * 1000f;
        }

        /// <summary>Níveis do cabo: fino até a 1ª faixa, malhas grossas por faixa e some em <paramref name="fim"/>. L08: o corte não fica mais
        /// em 200 m fixos, que deixava o cabo além do poste.</summary>
        static LOD[] Niveis(float size, Renderer mr, Renderer[] longe, float tanMeio, float bias, float fim, float corteAntes)
        {
            var tt = new float[Faixa.Length + 1];
            for (int i = 0; i < Faixa.Length; i++) tt[i] = Altura(size, InicioFaixa(i, fim), tanMeio, bias);
            tt[Faixa.Length] = Mathf.Max(Altura(size, fim, tanMeio, bias), corteAntes);   // o corte de antes, se for mais cedo, continua
            for (int i = 0; i < tt.Length; i++) tt[i] = Mathf.Clamp(tt[i], 0.00002f * (tt.Length - i), 0.98f - 0.01f * i);
            for (int i = 1; i < tt.Length; i++) if (tt[i] >= tt[i - 1]) tt[i] = tt[i - 1] * 0.9f;
            var novos = new LOD[Faixa.Length + 1];
            novos[0] = new LOD(tt[0], new Renderer[] { mr });
            for (int i = 0; i < Faixa.Length; i++) novos[i + 1] = new LOD(tt[i + 1], new Renderer[] { longe[i] });
            return novos;
        }

        /// <summary>Cabo com malha sem Read/Write (bug 6, 01/12): os níveis de antes, com o último corte subido até a altura de tela do
        /// <paramref name="fim"/> (L08: fim efetivo, não 200 m fixos).</summary>
        static LOD[] Curto(LOD[] antes, float size, float tanMeio, float bias, float fim)
        {
            var curto = (LOD[])antes.Clone();
            int u = curto.Length - 1;
            curto[u].screenRelativeTransitionHeight = Mathf.Clamp(Mathf.Max(curto[u].screenRelativeTransitionHeight, Altura(size, fim, tanMeio, bias)), 0.00002f, 0.97f);
            for (int i = u - 1; i >= 0; i--)
                if (curto[i].screenRelativeTransitionHeight <= curto[i + 1].screenRelativeTransitionHeight)
                    curto[i].screenRelativeTransitionHeight = Mathf.Min(0.99f - 0.005f * i, curto[i + 1].screenRelativeTransitionHeight * 1.1f + 0.001f);
            return curto;
        }

        /// <summary>L08 (02/12): refaz os níveis de todos os cabos já montados com o lodBias/fov/anel de agora.</summary>
        static void Recalcular(float tanMeio, float bias, float fim)
        {
            for (int k = 0; k < grupos.Count; k++)
            {
                var (lg, antes, _, longe) = grupos[k];
                if (lg == null || finos[k] == null) continue;
                var novos = longe.Length == 0 ? Curto(antes, lg.size, tanMeio, bias, fim)   // cortado (malha sem Read/Write)
                    : Niveis(lg.size, finos[k], longe, tanMeio, bias, fim, antes.Length > 0 ? antes[antes.Length - 1].screenRelativeTransitionHeight : 0f);
                grupos[k] = (lg, antes, novos, longe);
                if (Ligado) lg.SetLODs(novos);
            }
            fimUsado = fim; biasUsado = bias; tanUsado = tanMeio;
        }

        /// <summary>Filho "_longeN" com a malha grossa da faixa N e os mesmos materiais (sem sombra: a sombra continua a do tubo real).</summary>
        static MeshRenderer Longe(MeshRenderer mr, Mesh g, int faixa)
        {
            var go = new GameObject(mr.name + "_longe" + (faixa + 1)); go.transform.SetParent(mr.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = g;
            var r2 = go.AddComponent<MeshRenderer>(); r2.sharedMaterials = mr.sharedMaterials;
            r2.shadowCastingMode = ShadowCastingMode.Off; r2.receiveShadows = false;
            return r2;
        }

        /// <summary>Mesma malha com o tubo empurrado pela normal até o raio da faixa; null se a malha não puder ser lida.</summary>
        static Mesh Grossa(Mesh m, int faixa)
        {
            if (grossas.TryGetValue((m, faixa), out var g)) return g;
            g = null;
            if (m.isReadable && !m.name.StartsWith("Combined Mesh"))
            {
                var v = m.vertices; var n = m.normals;
                if (n != null && n.Length == v.Length && v.Length > 0)
                {
                    float d = Raio[faixa] - RaioReal;
                    for (int i = 0; i < v.Length; i++) v[i] += n[i] * d;
                    g = Object.Instantiate(m); g.name = m.name + "_grossa" + (faixa + 1); g.vertices = v; g.RecalculateBounds(); g.UploadMeshData(true); Malhas++;
                }
            }
            grossas[(m, faixa)] = g; return g;
        }

        /// <summary>Chave da prova: true = LOD de longe; false = exatamente os níveis de antes.</summary>
        public static void Ligar(bool ligar)
        {
            Ligado = ligar;
            for (int k = grupos.Count - 1; k >= 0; k--) if (grupos[k].lg == null) { grupos.RemoveAt(k); finos.RemoveAt(k); }
            if (ligar && grupos.Count > 0)
            {   // L08: liga sempre com o fim de agora (lodBias/anel podem ter mudado)
                float tanMeio = Mathf.Tan(0.5f * Mathf.Deg2Rad * (Camera.main ? Camera.main.fieldOfView : 60f));
                float bias = Mathf.Max(QualitySettings.lodBias, 0.01f);
                Recalcular(tanMeio, bias, FimEfetivo(tanMeio, bias));
            }
            foreach (var (lg, antes, novos, longe) in grupos) { foreach (var r in longe) if (r != null) r.enabled = ligar; lg.SetLODs(ligar ? novos : antes); }
            trocadas.RemoveAll(x => x.mf == null);
            foreach (var (mf, fina, grossa) in trocadas) mf.sharedMesh = ligar ? grossa : fina;
            aposentados.RemoveWhere(r => r == null);
            foreach (var r in aposentados) r.enabled = !ligar;
        }
    }
}
