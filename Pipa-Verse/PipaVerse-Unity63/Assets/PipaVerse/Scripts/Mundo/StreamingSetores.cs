using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Cidade por partes — streaming de verdade (04/11/2026 setores; refeito em 06/11/2026 pelo agente QQ, ordem do Eduardo:
    /// "carregar 50 metros da cidade apenas no campo de visão do jogador"; regras do agente SS mantidas).
    /// <para>A build otimizada divide o cenário em células de 50 m (<see cref="SetorCidade"/>) e cada célula em até três cenas
    /// Addressables (<see cref="IndiceCenasSetores"/>), que entram e saem — o bundle sai e a memória volta:</para>
    /// <list type="bullet">
    /// <item>anel 0, PERTO: o detalhe + os colisores. A célula do jogador e as vizinhas (caixa a menos de <see cref="Anel"/> m) e as
    ///   que estão no campo de visão da câmera aberto em <see cref="FOLGA_GRAUS"/>° até <see cref="Visao"/> m;</item>
    /// <item>anel 1, MÉDIO: o LOD mais simples que o próprio modelo já tem (nada simplificado de novo), em volta até
    ///   <see cref="MEDIO_VOLTA"/> m e no campo de visão (folga <see cref="FOLGA_MEDIO"/>°) até <see cref="Medio"/> m;</item>
    /// <item>anel 2, LONGE: a versão distante leve da célula (1 malha, atlas pequeno), em volta até o fim da névoa (<see cref="Alcance"/>).
    ///   Além disso nada da célula está na memória.</item>
    /// </list>
    /// Cada célula mostra só o anel mais detalhado que já chegou (nada some enquanto o próximo carrega). Descarga
    /// <see cref="SEGURA_S"/> s depois de sair da regra. Até <see cref="CenasSetores.MAX_CARGAS"/> cargas ao mesmo tempo, pela ordem:
    /// perto da célula do jogador, perto no campo de visão, médio, longe. Se o jogador está dentro da caixa de uma cena perto com
    /// colisores que ainda não chegou (teleporte, interior, início), ele fica seguro no lugar até ela chegar.
    /// <para>Sem o índice novo (pipeline antigo) as células trocam perto/longe pelo raio, como antes. Sem células (projeto do editor) não faz nada.</para>
    /// </summary>
    public class StreamingSetores : MonoBehaviour
    {
        public const float INTERVALO = 0.2f, ANTECIPA = 2.5f, MARGEM_CARREGA = 80f, MARGEM_DESCARREGA = 160f;
        public const int TROCAS_POR_VEZ = 6;
        /// <summary>05/11/2026 (agente AA): no máximo este tanto de renderizadores trocados por rodada (a 1ª troca sempre passa).</summary>
        public const int RENDERERS_POR_VEZ = 4000;
        /// <summary>Raios do pipeline antigo por nível de qualidade (0 Baixa, 1 Média, 2 Alta): entra no detalhe / volta à versão distante (m).</summary>
        static readonly float[] ENTRA = { 110f, 160f, 210f }, SAI = { 140f, 200f, 260f };
        /// <summary>Anel PERTO no campo de visão (m, da câmera à caixa) por nível.</summary>
        static readonly float[] VISAO = { 50f, 60f, 75f };
        /// <summary>Anel MÉDIO no campo de visão (m) por nível.</summary>
        static readonly float[] MEDIO = { 110f, 150f, 170f };
        /// <summary>
        /// 06/11/2026 (agente QQ; coordenador): na Baixa e no perfil mínimo (OrcamentoVideo.Minimo) NÃO há anel longe e o médio é só no
        /// campo de visão — a névoa (Horizonte Baixa) termina antes do fim do médio. Na Média/Alta o longe continua (o LOD mais simples
        /// de cada modelo, juntado por célula).
        /// </summary>
        public static bool SemLonge => NivelEf == 0;
        /// <summary>Nível que os anéis usam: na máquina fraca e no perfil mínimo é sempre o da Baixa (o Automático pode subir a qualidade).</summary>
        static int NivelEf => PipaVerse.Demo.MenuInicial.MaquinaFraca || OrcamentoVideo.Minimo ? 0 : Mathf.Clamp(Nivel, 0, 2);
        /// <summary>Anel MÉDIO em volta do jogador, em qualquer direção (m).</summary>
        public const float MEDIO_VOLTA = 80f;
        /// <summary>Folga (graus) em volta do campo de visão: girar a câmera encontra a célula já carregada.</summary>
        public const float FOLGA_GRAUS = 25f, FOLGA_MEDIO = 35f;
        /// <summary>Segundos que uma cena fora da regra continua carregada (câmera girando de volta não recarrega).</summary>
        public const float SEGURA_S = 4f;
        /// <summary>Folga (m) em volta da caixa de uma cena perto com colisores dentro da qual o jogador espera a cena chegar.</summary>
        public const float FOLGA_CHAO = 6f;

        /// <summary>Nível de qualidade atual (JogoDemo.Qualidade faz <c>StreamingSetores.Nivel = q</c>).</summary>
        public static int Nivel
        {
            get => nivel;
            set
            {
                int v = Mathf.Clamp(value, 0, 2); if (v == nivel) return;
                nivel = v;
                if (atual != null) foreach (var c in atual.carregados) if (c != null) SombrasPequenas(c, nivel <= 1);
            }
        }
        static int nivel = 1;
        /// <summary>Corte por tamanho dos objetos sem LOD (CortePorTamanho): o pipeline grava este nas cenas; na fraca vira <see cref="CORTE_FRACA"/>.</summary>
        public const float CORTE_NORMAL = 0.006f, CORTE_FRACA = 0.02f;
        static readonly int idLodK = Shader.PropertyToID("_SetorLodK");
        public static float RaioEntra => ENTRA[Mathf.Clamp(Nivel, 0, 2)];
        public static float RaioSai => SAI[Mathf.Clamp(Nivel, 0, 2)];
        public static float Visao => OrcamentoVideo.AndroidLeve ? 25f : VISAO[NivelEf];
        public static float Medio => MEDIO[NivelEf];
        /// <summary>Anel do jogador (m da posição à caixa): a célula dele e as 8 vizinhas.</summary>
        public static float Anel => celulaM;
        // Não alterar a grade de coordenadas. A câmera, a previsão de movimento
        // e os pinos continuam solicitando cenários além deste raio.
        public static float RaioDetalhe => OrcamentoVideo.AndroidLeve ? Mathf.Min(Anel, 25f) : Anel;
        static float Retencao => OrcamentoVideo.AndroidLeve ? 2f : SEGURA_S;
        static float celulaM = 50f;
        /// <summary>Fim do anel LONGE (m): o corte distante da câmera (Horizonte, sobe com a altura) × onde a névoa termina.</summary>
        public static float Alcance
        {
            get
            {
                float c = Horizonte.Corte;
                var cam = Camera.main;
                if (cam != null) c = Mathf.Clamp(cam.farClipPlane, Horizonte.Corte * 0.5f, Horizonte.Corte * Horizonte.MultAltura);
                return Mathf.Max(Medio, c * Horizonte.FRACAO_FIM);
            }
        }

        struct Pino { public Vector3 p; public float raio, ate; public object dono; }
        static readonly List<Pino> pinos = new List<Pino>();
        static StreamingSetores atual;
        static readonly List<SetorConteudo> pendentes = new List<SetorConteudo>();

        /// <summary>Mantém o detalhe num raio em volta de <paramref name="p"/> por <paramref name="segundos"/> (renovar enquanto valer). Um pino por dono.</summary>
        public static void Fixar(object dono, Vector3 p, float raio, float segundos = 1f)
        {
            for (int i = 0; i < pinos.Count; i++) if (pinos[i].dono == dono) { pinos[i] = new Pino { p = p, raio = raio, ate = Time.time + segundos, dono = dono }; return; }
            pinos.Add(new Pino { p = p, raio = raio, ate = Time.time + segundos, dono = dono });
        }

        /// <summary>Teleporte/interior: true quando o detalhe e o chão em volta de <paramref name="p"/> já chegaram.</summary>
        public static bool ProntoEm(Vector3 p, float raio = 60f)
        {
            if (atual == null) return true;
            if (!atual.aneis) foreach (var s in atual.setores) if (s != null && s.Distancia(p) < raio && !s.Perto) return false;
            return atual.ChaoPronto(p);
        }

        /// <summary>O jogador está esperando o chão (cena perto com colisores) chegar.</summary>
        public static bool Segurando { get; private set; }
        /// <summary>Quantas vezes o jogador foi segurado esperando o chão (relatório do percurso).</summary>
        public static int VezesSegurado { get; private set; }
        /// <summary>Renderizadores trocados na última rodada (para o medidor do percurso).</summary>
        public static int UltimaRodada { get; private set; }

        public static string Estado
        {
            get
            {
                if (atual == null) return "sem setores";
                if (!atual.aneis) return $"{atual.perto}/{atual.setores.Length} células com detalhe, {CenasSetores.Carregadas} cenas de setor";
                int[] n = new int[3]; for (int i = 0; i < atual.idxEnd.Length; i++) if (CenasSetores.Carregada(atual.idxEnd[i])) n[atual.idxNivel[i]]++;
                return $"cenas perto {n[0]}/{atual.total[0]}, médio {n[1]}/{atual.total[1]}, longe {n[2]}/{atual.total[2]} (cargas {CenasSetores.TotalCargas}, descargas {CenasSetores.TotalDescargas}, " +
                       $"carga média {CenasSetores.MediaCargaS:F2} s máx {CenasSetores.MaiorCargaS:F2} s em {CenasSetores.MaiorCena}, segurado {VezesSegurado}x) | {atual.MemoriaAneis()}{CenarioAndroid.Estado}";
            }
        }

        /// <summary>Cena de setor ativada/desativada (SetorConteudo): entrega/retira o conteúdo das células dela.</summary>
        public static void Registrar(SetorConteudo c, bool entrou)
        {
            // 06/11/2026 (agente SS): quais cenas de setor estão na memória agora, para os sistemas que só valem nelas (luz dos postes)
            if (c != null && !string.IsNullOrEmpty(c.endereco))
            {
                if (CenasSetores.AtivacaoDescartada(c.gameObject.scene)) return;
                if (CenarioAndroid.Plano != null && atual != null)
                {
                    if (entrou && !CenasSetores.Aceitar(c.endereco, c.gameObject.scene)) return;
                    if (!entrou && !atual.carregados.Contains(c)) return;
                }
                bool mudou = entrou ? ativos.Add(c.endereco) : ativos.Remove(c.endereco);
                if (mudou) CenaMudou?.Invoke(c.endereco, entrou);
            }
            if (atual == null) { if (entrou) pendentes.Add(c); else pendentes.Remove(c); return; }
            atual.Aplicar(c, entrou);
        }

        static readonly HashSet<string> ativos = new HashSet<string>();
        /// <summary>06/11/2026 (agente SS): a cena de setor <paramref name="endereco"/> entrou (SetorConteudo ativo) e ainda não saiu.</summary>
        public static bool SetorAtivo(string endereco) => ativos.Contains(endereco);
        /// <summary>06/11/2026 (agente SS): cena de setor entrou (true) ou vai sair (false). Quem guarda dados do cenário dela (CicloDiaNoite: lâmpadas dos postes) acende/apaga por aqui.</summary>
        public static event System.Action<string, bool> CenaMudou;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAtivos() { ativos.Clear(); CenaMudou = null; }
#if UNITY_EDITOR
        /// <summary>Teste do editor (sem cenas de setor no projeto principal): finge que a cena <paramref name="endereco"/> entrou/saiu.</summary>
        public static void TesteSetor(string endereco, bool entrou)
        {
            bool mudou = entrou ? ativos.Add(endereco) : ativos.Remove(endereco);
            if (mudou) CenaMudou?.Invoke(endereco, entrou);
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            AoCarregar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AoCarregar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Single && s.name != "ReeloCity") CenasSetores.Zerar();
            if (s.name != "ReeloCity" || atual != null) return;
            var setores = FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (setores.Length == 0) return;
            CenasSetores.Zerar();
            atual = new GameObject("StreamingSetores").AddComponent<StreamingSetores>();
            atual.setores = setores;
            foreach (var x in setores) atual.porChave[x.chave] = x;
            var idx = FindFirstObjectByType<IndiceCenasSetores>();
            if (idx != null && idx.enderecos != null && idx.caixas != null && idx.niveis != null && idx.chaves != null && idx.caixas.Length == idx.enderecos.Length)
            {
                atual.aneis = true;
                CenarioAndroid.Iniciar();
                atual.idxEnd = idx.enderecos; atual.idxCaixa = CaixasSemOrigem(idx.caixas, idx.niveis); atual.idxNivel = idx.niveis; atual.idxChave = idx.chaves;
                atual.idxCol = idx.colisores != null && idx.colisores.Length == idx.enderecos.Length ? idx.colisores : new int[idx.enderecos.Length];
                atual.precisouEm = new float[idx.enderecos.Length];
                for (int i = 0; i < atual.precisouEm.Length; i++) { atual.precisouEm[i] = -999f; atual.total[Mathf.Clamp(atual.idxNivel[i], 0, 2)]++; }
                celulaM = idx.celula > 1f ? idx.celula : 50f;
            }
            else
            {
                // índice antigo (04/11): caixa = união das células da cena, sem colisores, sem anéis
                var cx = new Dictionary<string, Bounds>();
                foreach (var x in setores)
                    if (!string.IsNullOrEmpty(x.cenaSetor)) { if (cx.TryGetValue(x.cenaSetor, out var b)) { b.Encapsulate(x.caixa); cx[x.cenaSetor] = b; } else cx[x.cenaSetor] = x.caixa; }
                atual.idxEnd = new string[cx.Count]; atual.idxCaixa = new Bounds[cx.Count]; atual.idxCol = new int[cx.Count];
                atual.idxNivel = new int[cx.Count]; atual.idxChave = new Vector2Int[cx.Count]; atual.precisouEm = new float[cx.Count];
                int i = 0; foreach (var kv in cx) { atual.idxEnd[i] = kv.Key; atual.idxCaixa[i] = kv.Value; i++; }
            }
            pinos.Clear();
            foreach (var c in pendentes) if (c != null) atual.Aplicar(c, true);
            pendentes.Clear();
            if (atual.aneis) atual.StartCoroutine(atual.LimparNaCarga());
            Debug.Log($"[Setores] {setores.Length} células, {atual.idxEnd.Length} cenas de setor ({(atual.aneis ? $"anéis: perto {atual.total[0]}, médio {atual.total[1]}, longe {atual.total[2]}; célula {celulaM:F0} m" : "índice antigo")})");
        }

        SetorCidade[] setores;
        bool aneis;
        readonly Dictionary<Vector2Int, SetorCidade> porChave = new Dictionary<Vector2Int, SetorCidade>();
        readonly List<(SetorCidade s, float d, bool perto)> trocas = new List<(SetorCidade, float, bool)>();
        string[] idxEnd = new string[0]; Bounds[] idxCaixa = new Bounds[0]; int[] idxCol = new int[0], idxNivel = new int[0]; Vector2Int[] idxChave = new Vector2Int[0];
        float[] precisouEm = new float[0];
        readonly int[] total = new int[3];
        readonly Plane[] planosPerto = new Plane[6], planosMedio = new Plane[6];
        Transform alvo; Vector3 antes, frente; float relogio; int perto;
        Vector3 segura; bool temSegura;
        float proxLimpeza; int descargasNaLimpeza;

        sealed class OrdemTrocas : IComparer<(SetorCidade s, float d, bool perto)>
        {
            public static readonly OrdemTrocas I = new OrdemTrocas();
            public int Compare((SetorCidade s, float d, bool perto) a, (SetorCidade s, float d, bool perto) b) =>
                a.perto != b.perto ? (a.perto ? -1 : 1) : a.perto ? a.d.CompareTo(b.d) : b.d.CompareTo(a.d);
        }

        Vector3 ultimaSegura, direcao;
        bool temUltimaSegura;
        float adiante, inicioEspera;

        void OnDestroy()
        {
            if (atual != this) return;
            if (CenarioAndroid.Plano != null) CenasSetores.Zerar();
            CenarioAndroid.Parar();
            atual = null;
        }

        readonly List<SetorConteudo> carregados = new List<SetorConteudo>();

        void Aplicar(SetorConteudo c, bool entrou)
        {
            if (c.chaves == null || c.inicio == null) return;
            Ganchos(c, entrou);
            for (int i = 0; i < c.chaves.Length && i + 1 < c.inicio.Length; i++)
            {
                if (!porChave.TryGetValue(c.chaves[i], out var s) || s == null) continue;
                bool antes = s.Perto;
                if (entrou) s.AdicionarDetalhe(c, c.renderers, c.inicio[i], c.inicio[i + 1]);
                else s.RemoverDetalhe(c);
                if (!aneis && antes != s.Perto) perto += s.Perto ? 1 : -1;
            }
        }

        void Update()
        {
            relogio += Time.unscaledDeltaTime;
            if (relogio < INTERVALO) return;
            float dt = relogio; relogio = 0f;
            if (alvo == null) { var j = Jogador.Atual; alvo = j != null ? j.transform : Camera.main != null ? Camera.main.transform : null; if (alvo == null) return; antes = alvo.position; }
            var p = alvo.position;
            var cam = Camera.main;
            if (cam != null) Shader.SetGlobalFloat(idLodK, QualitySettings.lodBias / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            var v = (p - antes) / Mathf.Max(dt, 1e-3f); antes = p;
            if (v.sqrMagnitude > 60f * 60f) v = Vector3.zero;   // teleporte: sem antecipar
            if (CenarioAndroid.Plano != null)
            {
                var horizontal = new Vector3(v.x, 0f, v.z);
                direcao = horizontal.normalized;
                adiante = CenarioAndroid.Plano.Antecipar(horizontal.magnitude, Anel);
            }
            frente = p + new Vector3(v.x, 0f, v.z) * ANTECIPA;
            pinos.RemoveAll(x => x.ate < Time.time);
            if (aneis) { Celulas(p); return; }
            // pipeline antigo: perto/longe pelo raio
            float entra = RaioEntra, sai = RaioSai;
            trocas.Clear(); perto = 0;
            foreach (var s in setores)
            {
                if (s == null) continue;
                float d = Mathf.Min(s.Distancia(p), s.Distancia(frente));
                bool pinado = false; foreach (var pi in pinos) if (s.Distancia(pi.p) < pi.raio) { pinado = true; break; }   /* 26/11: o pino segura SÓ o raio dele (40 m); antes somava o raio de saída (140-260 m) e o alvo do GPS prendia o bairro inteiro (26 setores, 18 mil renderers) a 700 m do jogador */
                if (s.Perto) { perto++; if (d > sai && !pinado) trocas.Add((s, d, false)); }
                else if ((d < entra || pinado) && s.DetalhePronto) trocas.Add((s, pinado ? Mathf.Min(d, entra) : d, true));
            }
            trocas.Sort(OrdemTrocas.I);
            int rs = 0;
            for (int i = 0; i < trocas.Count && i < TROCAS_POR_VEZ; i++)
            {
                int n = trocas[i].s.Renderizadores;
                if (i > 0 && rs + n > RENDERERS_POR_VEZ) break;
                rs += n;
                trocas[i].s.Mostrar(trocas[i].perto); perto += trocas[i].perto ? 1 : -1;
            }
            UltimaRodada = rs;
        }

        /// <summary>
        /// 06/11/2026 (agente QQ; TT mediu: commit 9,0 → 5,0 GB só no 1º UnloadUnusedAssets, t≈38 s): logo que as primeiras cenas em
        /// volta do jogador chegam (nenhuma carga em andamento por 1 s, ou 20 s no máximo), ainda na tela de carregamento, solta o que a
        /// carga da cidade trouxe e nada usa — num PC de 4 GB o jogo fechava antes da limpeza que vinha depois.
        /// </summary>
        System.Collections.IEnumerator LimparNaCarga()
        {
            float t0 = Time.realtimeSinceStartup, quieto = 0f;
            while (Time.realtimeSinceStartup - t0 < 20f && quieto < 1f)
            {
                quieto = CenasSetores.EmAndamento == 0 && CenasSetores.TotalCargas > 0 ? quieto + Time.unscaledDeltaTime : 0f;
                yield return null;
            }
            var op = Resources.UnloadUnusedAssets();
            while (!op.isDone) yield return null;
            Debug.Log($"[Setores] limpeza da carga feita em {Time.realtimeSinceStartup - t0:F1} s ({CenasSetores.TotalCargas} cenas carregadas)");
        }

        /// <summary>Anéis: as células só de núcleo ficam com o núcleo à vista no alcance do anel médio.</summary>
        void Celulas(Vector3 p)
        {
            float m = Medio;
            foreach (var s in setores)
            {
                if (s == null || !s.SoNucleo) continue;
                bool q = s.Distancia(p) < m;
                if (q != s.NucleoPerto) { s.NucleoPerto = q; s.Atualizar(); }
            }
        }

        // ------------------------------------------------------------ medição (percurso): memória por anel
        static long BytesMalha(Mesh m)
        {
            if (m == null) return 0;
            long v = 0; for (int s = 0; s < m.vertexBufferCount; s++) v += (long)m.GetVertexBufferStride(s) * m.vertexCount;
            long i = 0; for (int s = 0; s < m.subMeshCount; s++) i += m.GetIndexCount(s);
            return v + i * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32 ? 4 : 2) + (m.isReadable ? v : 0);
        }
        static long BytesTextura(Texture t)
        {
            if (t == null) return 0;
            var f = t.graphicsFormat; if (f == UnityEngine.Experimental.Rendering.GraphicsFormat.None) return 0;
            int corte = t is Texture2D t2 && !t2.ignoreMipmapLimit ? QualitySettings.globalTextureMipmapLimit : 0;
            uint bs = UnityEngine.Experimental.Rendering.GraphicsFormatUtility.GetBlockSize(f), bw = UnityEngine.Experimental.Rendering.GraphicsFormatUtility.GetBlockWidth(f), bh = UnityEngine.Experimental.Rendering.GraphicsFormatUtility.GetBlockHeight(f);
            long b = 0;
            for (int k = corte; k < Mathf.Max(1, t.mipmapCount); k++) b += ((Mathf.Max(1, t.width >> k) + bw - 1) / bw) * ((Mathf.Max(1, t.height >> k) + bh - 1) / bh) * (long)bs;
            return b;
        }
        static readonly List<Material> matsTmp = new List<Material>();
        static void Somar(Renderer r, HashSet<Object> vistos, ref long malhas, ref long texturas)
        {
            if (r == null) return;
            var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null && vistos.Add(mf.sharedMesh)) malhas += BytesMalha(mf.sharedMesh);
            r.GetSharedMaterials(matsTmp);
            foreach (var m in matsTmp)
            {
                if (m == null) continue;
                foreach (var id in m.GetTexturePropertyNameIDs()) { var t = m.GetTexture(id); if (t != null && vistos.Add(t)) texturas += BytesTextura(t); }
            }
        }
        float proxMem; string memTxt = "";
        /// <summary>
        /// Malhas e texturas (MB, estimadas pelo formato, com o corte de mip da qualidade) do cenário por anel: núcleo (cena principal,
        /// sem personagens), perto, médio e longe — cada asset contado uma vez, no anel mais "interno" que o usa. A cada 10 s no máximo.
        /// </summary>
        public string MemoriaAneis()
        {
            if (Time.unscaledTime < proxMem) return memTxt;
            proxMem = Time.unscaledTime + 10f;
            var vistos = new HashSet<Object>(); var mal = new long[4]; var tex = new long[4];
            var cena = gameObject.scene.IsValid() ? gameObject.scene : SceneManager.GetActiveScene();
            foreach (var raiz in SceneManager.GetSceneByName("ReeloCity").GetRootGameObjects())
                foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true)) Somar(r, vistos, ref mal[0], ref tex[0]);
            for (int nv = 0; nv < 3; nv++)
                foreach (var c in carregados)
                    if (c != null && c.nivel == nv && c.renderers != null) foreach (var r in c.renderers) Somar(r, vistos, ref mal[nv + 1], ref tex[nv + 1]);
            string M(long b) => (b / 1048576f).ToString("F0");
            memTxt = $"memória do cenário (malhas+texturas MB): núcleo {M(mal[0])}+{M(tex[0])}, perto {M(mal[1])}+{M(tex[1])}, médio {M(mal[2])}+{M(tex[2])}, longe {M(mal[3])}+{M(tex[3])}";
            return memTxt;
        }

        // ------------------------------------------------------------ 26/11/2026 (t03_pipas_setor): o setor de uma pipa de NPC
        // Eduardo: "Tem pipa do outro lado da cidade carregando no mapa todo, não pode acontecer isso. As pipas só carregam nos seus
        // setores." A pipa pertence à célula (grade de celulaM m, a mesma chave do pipeline: floor(x/célula), floor(z/célula)) do ponto
        // de origem dela (o posto do dono). Ela existe só enquanto essa célula está com o anel PERTO carregado.
        static readonly Plane[] planosPipa = new Plane[6];
        /// <summary>29/11/2026 (i02): o campo de visão do anel MÉDIO para a regra da pipa (<see cref="SetorVistoCarregado"/>).</summary>
        static readonly Plane[] planosPipaMedio = new Plane[6];
        static float medioPipa;
        static int quadroPipa = -1; static bool camPipaOk; static Vector3 camPipa, jogPipa;

        /// <summary>Altura (m) da caixa da célula usada para a regra quando não há cena perto dela: do chão até acima das pipas.</summary>
        const float ALTURA_CELULA_PIPA = 80f;

        /// <summary>
        /// 26/11/2026 (t03_pipas_setor): a célula de <paramref name="origem"/> está com o anel PERTO carregado?
        /// <list type="bullet">
        /// <item>com cenas de setor e a célula com cena perto (ou só núcleo), ou no pipeline antigo: o estado real da célula
        ///   (<see cref="SetorCidade.Perto"/> — a cena perto dela já chegou e ainda não saiu);</item>
        /// <item>sem cena perto para a célula (projeto do editor, sem células, célula vazia): a MESMA regra do anel perto de
        ///   <see cref="Cenas"/> — caixa da célula a menos de <see cref="Anel"/> m do jogador (ou de onde ele vai estar), ou no campo de
        ///   visão aberto em <see cref="FOLGA_GRAUS"/>° até <see cref="Visao"/> m, ou num pino — e a mesma segurada de
        ///   <see cref="SEGURA_S"/> s depois de sair da regra (<paramref name="precisouEm"/> guarda o último instante em que valeu).</item>
        /// </list>
        /// </summary>
        public static bool SetorPertoCarregado(Vector3 origem, ref float precisouEm)
        {
            float cel = celulaM > 1f ? celulaM : 50f;
            var chave = new Vector2Int(Mathf.FloorToInt(origem.x / cel), Mathf.FloorToInt(origem.z / cel));
            SetorCidade s = null;
            if (atual != null && atual.porChave.TryGetValue(chave, out var achada)) s = achada;
            if (s != null && (!s.PorAneis || !string.IsNullOrEmpty(s.cenas[0]) || s.SoNucleo)) return Segurar(s.Perto, ref precisouEm);   // 04/12: mesma segurada do editor

            if (quadroPipa != Time.frameCount)
            {
                quadroPipa = Time.frameCount;
                var cam = Camera.main; camPipaOk = cam != null;
                var j = Jogador.Atual;
                jogPipa = j != null ? j.transform.position : camPipaOk ? cam.transform.position : Vector3.zero;
                camPipa = camPipaOk ? cam.transform.position : jogPipa;
                if (camPipaOk) Frustum(cam, FOLGA_GRAUS, Visao + 20f, planosPipa);
                medioPipa = Horizonte.NaAltura(Medio, camPipa.y);   // 29/11 (i02): o mesmo alcance do anel médio de Cenas
                if (camPipaOk) Frustum(cam, FOLGA_MEDIO, medioPipa + 20f, planosPipaMedio);
            }
            var b = new Bounds(new Vector3((chave.x + 0.5f) * cel, origem.y + ALTURA_CELULA_PIPA * 0.5f - 10f, (chave.y + 0.5f) * cel),
                               new Vector3(cel, ALTURA_CELULA_PIPA, cel));
            var fr = atual != null && atual.frente != Vector3.zero ? atual.frente : jogPipa;
            bool precisa = Mathf.Min(DistCaixa(b, jogPipa), DistCaixa(b, fr)) < RaioDetalhe;
            if (!precisa && camPipaOk && Mathf.Sqrt(b.SqrDistance(camPipa)) < Visao && GeometryUtility.TestPlanesAABB(planosPipa, b)) precisa = true;
            if (!precisa) foreach (var pi in pinos) if (DistCaixa(b, pi.p) < pi.raio) { precisa = true; break; }
            float agora = Time.unscaledTime;
            if (precisa) precisouEm = agora;
            return precisa || agora - precisouEm <= Retencao;
        }

        /// <summary>
        /// 29/11/2026 (i02, Eduardo: "quando tá em terceira pessoa a pipa dependendo da distância some da câmera"): a célula de
        /// <paramref name="origem"/> (o posto do dono da pipa) está CARREGADA com o anel PERTO ou o MÉDIO? A pipa continua sendo do setor
        /// dela (t03_pipas_setor: "as pipas só carregam nos seus setores") — só que o setor conta como carregado também quando está à
        /// vista pelo anel médio (no campo de visão até <see cref="Medio"/> m, na altura da câmera, e em volta até
        /// <see cref="MEDIO_VOLTA"/> m), e não só até os 50–75 m do anel perto: com a regra do anel perto a pipa saía do mundo a 50–75 m
        /// da câmera e o rótulo de metros (até 160 m) ficava sozinho no céu.
        /// <list type="bullet">
        /// <item>célula com anéis (cena perto ou média, ou só núcleo): o anel mostrado agora (<see cref="SetorCidade.Mostrado"/> 0 ou 1);</item>
        /// <item>pipeline antigo: <see cref="SetorCidade.Perto"/> (o raio dele já vai a 110–210 m);</item>
        /// <item>sem cena perto/média para a célula: a regra do anel perto (<see cref="SetorPertoCarregado"/>) OU a do anel médio de
        ///   <see cref="Cenas"/> (mesmas distâncias, mesma folga de visão, mesma segurada de <see cref="SEGURA_S"/> s).</item>
        /// </list>
        /// </summary>
        public static bool SetorVistoCarregado(Vector3 origem, ref float precisouEm)
        {
            float cel = celulaM > 1f ? celulaM : 50f;
            var chave = new Vector2Int(Mathf.FloorToInt(origem.x / cel), Mathf.FloorToInt(origem.z / cel));
            SetorCidade s = null;
            if (atual != null && atual.porChave.TryGetValue(chave, out var achada)) s = achada;
            // 04/12/2026 (Eduardo: "dialogs de distância das pipas piscando" só no jogo compilado): com cenas de setor (só na build) a
            // resposta era o estado da célula NAQUELE quadro, sem a segurada de SEGURA_S que o caminho do editor tem — a célula troca
            // de anel girando a câmera e a pipa saía e voltava ao mundo (com o rótulo de metros) várias vezes por segundo
            if (s != null && !s.PorAneis) return Segurar(s.Perto, ref precisouEm);
            if (s != null && (!string.IsNullOrEmpty(s.cenas[0]) || !string.IsNullOrEmpty(s.cenas[1]) || s.SoNucleo)) return Segurar(s.Mostrado == 0 || s.Mostrado == 1, ref precisouEm);

            float antes = precisouEm;
            if (SetorPertoCarregado(origem, ref precisouEm) && precisouEm != antes) return true;   // perto valeu agora (o cache do quadro está pronto)
            var b = new Bounds(new Vector3((chave.x + 0.5f) * cel, origem.y + ALTURA_CELULA_PIPA * 0.5f - 10f, (chave.y + 0.5f) * cel),
                               new Vector3(cel, ALTURA_CELULA_PIPA, cel));
            var fr = atual != null && atual.frente != Vector3.zero ? atual.frente : jogPipa;
            bool precisa = !SemLonge && Mathf.Min(DistCaixa(b, jogPipa), DistCaixa(b, fr)) < MEDIO_VOLTA;
            if (!precisa && camPipaOk && Mathf.Sqrt(b.SqrDistance(camPipa)) < medioPipa && GeometryUtility.TestPlanesAABB(planosPipaMedio, b)) precisa = true;
            float agora = Time.unscaledTime;
            if (precisa) precisouEm = agora;
            return precisa || agora - precisouEm <= Retencao;
        }

        /// <summary>04/12/2026: valeu agora = guarda o instante; senão continua valendo por <see cref="SEGURA_S"/> s (não pisca).</summary>
        static bool Segurar(bool agoraVale, ref float precisouEm)
        {
            float agora = Time.unscaledTime;
            if (agoraVale) precisouEm = agora;
            return agoraVale || agora - precisouEm <= Retencao;
        }

        static float DistCaixa(Bounds b, Vector3 p)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - b.center.x) - b.extents.x), dz = Mathf.Max(0f, Mathf.Abs(p.z - b.center.z) - b.extents.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Todas as cenas perto com colisores cuja caixa (com folga) contém <paramref name="p"/> já chegaram (ou falharam).</summary>
        bool ChaoPronto(Vector3 p)
        {
            for (int i = 0; i < idxEnd.Length; i++)
            {
                if (idxNivel[i] != 0 || DistCaixa(idxCaixa[i], p) > FOLGA_CHAO) continue;
                if (CenarioAndroid.Plano != null)
                {
                    if (!CenasSetores.Carregada(idxEnd[i]) || !SetorAtivo(idxEnd[i])) return false;
                    continue;
                }
                if (idxCol[i] == 0) continue;
                if (!CenasSetores.Carregada(idxEnd[i]) && !CenasSetores.Falhou(idxEnd[i])) return false;
            }
            return true;
        }

        bool DestinoFalhou(Vector3 p)
        {
            for (int i = 0; i < idxEnd.Length; i++)
                if (idxNivel[i] == 0 && DistCaixa(idxCaixa[i], p) <= FOLGA_CHAO && CenasSetores.Falhou(idxEnd[i]))
                    return true;
            return false;
        }

        /// <summary>
        /// Chão ainda não chegou embaixo do jogador: ele fica parado onde está (o ponto em que entrou na espera; um salto maior que
        /// 5 m num quadro é teleporte, e o novo ponto vale) até a cena chegar — a gravidade do Jogador não o derruba no vazio.
        /// </summary>
        void SegurarJogador()
        {
            var j = Jogador.Atual; if (j == null) { Segurando = false; return; }
            var t = j.transform; var p = t.position;
            if (ChaoPronto(p))
            {
                if (CenarioAndroid.Plano != null) { ultimaSegura = p; temUltimaSegura = true; }
                if (Segurando) Debug.Log($"[Setores] chão pronto em {p}: jogador solto");
                Segurando = false; temSegura = false; return;
            }
            if (!temSegura || (p - segura).sqrMagnitude > 25f) { segura = p; temSegura = true; inicioEspera = Time.unscaledTime; }
            if (CenarioAndroid.Plano != null && temUltimaSegura && Time.unscaledTime - inicioEspera >= 5f &&
                ChaoPronto(ultimaSegura) && (DestinoFalhou(segura) || CenarioAndroid.BloqueioEssencial))
            {
                t.position = ultimaSegura;
                Physics.SyncTransforms();
                Segurando = temSegura = false;
                Debug.LogWarning("[Setores] transição cancelada, área anterior mantida para nova tentativa");
                return;
            }
            if (!Segurando) { VezesSegurado++; Debug.Log($"[Setores] esperando o chão em {segura} (cena perto ainda não chegou)"); }
            Segurando = true;
            if ((p - segura).sqrMagnitude > 1e-6f) { t.position = segura; Physics.SyncTransforms(); }
        }

        /// <summary>Índice: caixas que nasceram de um Bounds vazio na origem (o gerador fez Encapsulate a partir de (0,0,0)): num eixo, centro == ±meia
        /// extensão, e a caixa vai de 0 até o setor. Lido do ReeloCity.unity em 26/11: 39 de 1085 (Perto_10_1 = x 0…562, z 0…130), e o jogador
        /// na Vila ficava "dentro" de setores a 500–800 m, que nunca descarregavam. O lado certo (o oposto à origem) fica; o outro passa a ficar a
        /// LADO do lado certo: o maior lado das caixas boas do índice (perto 170 m, médio 200 m) com folga — nunca menor que o setor de verdade.</summary>
        static readonly float[] LADO = { 175f, 205f, 205f };
        public static Bounds[] CaixasSemOrigem(Bounds[] cs, int[] niveis)
        {
            var r = (Bounds[])cs.Clone();
            for (int i = 0; i < r.Length; i++)
            {
                Vector3 mn = r[i].min, mx = r[i].max; bool mudou = false;
                float lado = LADO[Mathf.Clamp(niveis != null && i < niveis.Length ? niveis[i] : 2, 0, 2)];
                for (int k = 0; k < 3; k += 2)   // só x e z
                {
                    if (Mathf.Abs(mn[k]) < 0.01f && mx[k] > lado) { mn[k] = mx[k] - lado; mudou = true; }
                    else if (Mathf.Abs(mx[k]) < 0.01f && mn[k] < -lado) { mx[k] = mn[k] + lado; mudou = true; }
                }
                if (mudou) r[i].SetMinMax(mn, mx);
            }
            return r;
        }

        void LateUpdate()
        {
            if (idxEnd.Length == 0) return;
            if (CenarioAndroid.Plano != null) CenarioAndroid.Quadro();
            SegurarJogador();
            var j = Jogador.Atual; var pj = j != null ? j.transform.position : alvo != null ? alvo.position : Vector3.zero;
            if (aneis) Cenas(pj, frente == Vector3.zero ? pj : frente);
            else CenasAntigo(pj);
        }

        static void Frustum(Camera cam, float folga, float longe, Plane[] planos)
        {
            float v = cam.fieldOfView * Mathf.Deg2Rad, h = Mathf.Atan(Mathf.Tan(v * 0.5f) * cam.aspect);
            float v2 = Mathf.Min(170f * Mathf.Deg2Rad, v + 2f * folga * Mathf.Deg2Rad), h2 = Mathf.Min(85f * Mathf.Deg2Rad, h + folga * Mathf.Deg2Rad);
            var proj = Matrix4x4.Perspective(v2 * Mathf.Rad2Deg, Mathf.Tan(h2) / Mathf.Tan(v2 * 0.5f), 0.1f, longe);
            GeometryUtility.CalculateFrustumPlanes(proj * cam.worldToCameraMatrix, planos);
        }

        /// <summary>Decide, a cada quadro, quais cenas de cada anel precisam estar na memória; carrega a mais urgente e descarrega a sobra.</summary>
        void Cenas(Vector3 p, Vector3 fr)
        {
            var cam = Camera.main; bool temCam = cam != null; Vector3 pc = temCam ? cam.transform.position : p;
            float visao = Visao, medio = Horizonte.NaAltura(Medio, pc.y), longe = Alcance, anel = RaioDetalhe;   // 13/11 nevoa_altura: na Baixa o médio sobe com a câmera (o corte também)
            if (temCam) { Frustum(cam, FOLGA_GRAUS, visao + 20f, planosPerto); Frustum(cam, FOLGA_MEDIO, medio + 20f, planosMedio); }
            float agora = Time.unscaledTime;
            var plano = CenarioAndroid.Plano;
            bool android = plano != null;
            bool essencial = false;
            if (android)
            {
                medio *= 1f - .15f * CenarioAndroid.Gpu;
            }
            string carregar = null, descarregar = null; float dc = float.MaxValue, dd = -1f; int nvCarregar = 2;
            for (int i = 0; i < idxEnd.Length; i++)
            {
                var b = idxCaixa[i]; int nv = idxNivel[i];
                float dp = DistCaixa(b, p);
                if (!android) dp = Mathf.Min(dp, DistCaixa(b, fr));
                float dcam = temCam ? Mathf.Sqrt(b.SqrDistance(pc)) : dp;
                bool precisa; float urg;
                if (nv == 0)
                {
                    precisa = dp < anel; urg = dp;
                    if (!precisa && temCam && dcam < visao && GeometryUtility.TestPlanesAABB(planosPerto, b)) { precisa = true; urg = 20f + dcam; }
                    if (!android && !precisa) foreach (var pi in pinos) if (DistCaixa(b, pi.p) < pi.raio) { precisa = true; urg = 40f + dcam; break; }
                }
                else if (nv == 1)
                {
                    precisa = !SemLonge && dp < MEDIO_VOLTA; urg = 60f + dp;
                    if (!precisa && temCam && dcam < medio && GeometryUtility.TestPlanesAABB(planosMedio, b)) { precisa = true; urg = 60f + dcam; }
                }
                else { precisa = !SemLonge && Mathf.Min(dp, dcam) < longe; urg = 200f + dcam; }
                bool obrigatoria = false;
                if (android && nv == 0)
                {
                    // Piso e visual mínimo, destino dos pinos, corredor e só então a vista.
                    if (dp <= FOLGA_CHAO)
                    {
                        precisa = obrigatoria = true;
                        urg = (idxCol[i] > 0 ? 0f : 10f) + dp;
                    }
                    else
                    {
                        urg = 300f + Mathf.Min(dp, dcam);
                        foreach (var pi in pinos)
                        {
                            float d = DistCaixa(b, pi.p);
                            if (d >= pi.raio) continue;
                            precisa = obrigatoria = true;
                            urg = Mathf.Min(urg, 20f + Mathf.Min(d, 50f));
                        }
                        if (!obrigatoria && adiante > 0f)
                        {
                            var origem = new Vector3(p.x, b.center.y, p.z);
                            b.Expand(new Vector3(2 * FOLGA_CHAO, 0, 2 * FOLGA_CHAO));
                            if (b.IntersectRay(new Ray(origem, direcao), out float entrada) && entrada <= adiante)
                            {
                                precisa = true;
                                urg = 80f + entrada;
                            }
                        }
                        if (!obrigatoria && plano.Pressao) precisa = false;
                    }
                }
                else if (android)
                {
                    urg += 500f;
                    if (plano.Pressao) precisa = false;
                }
                if (precisa) precisouEm[i] = agora;
                var e = idxEnd[i];
                bool tem = CenasSetores.Carregada(e);
                if (android)
                {
                    if (tem && temUltimaSegura && nv == 0 && DistCaixa(idxCaixa[i], ultimaSegura) <= FOLGA_CHAO)
                        precisa = true;
                    CenasSetores.Desejar(e, precisa);
                }
                if (!tem && precisa && urg < dc && !CenasSetores.Ocupada(e) && !CenasSetores.Falhou(e)) { carregar = e; dc = urg; nvCarregar = nv; essencial = obrigatoria; }
                else if (tem && !precisa && (android && plano.Pressao || agora - precisouEm[i] > Retencao) && dcam > dd) { descarregar = e; dd = dcam; }
            }
            int prioridade = nvCarregar == 0 ? 200 : nvCarregar == 1 ? 100 : 50;
            if (android)
            {
                // Serializar também a descarga. Não adiantar crédito de memória.
                if (CenasSetores.EmAndamento == 0)
                {
                    if (carregar != null && (essencial || descarregar == null) && CenarioAndroid.Admitir(carregar, nvCarregar, essencial))
                        CenasSetores.CarregarAndroid(carregar, prioridade);
                    else if (descarregar != null) CenasSetores.Descarregar(descarregar);
                }
            }
            else
            {
                if (carregar != null) CenasSetores.Carregar(carregar, prioridade);
                if (descarregar != null) CenasSetores.Descarregar(descarregar);
            }
            // a memória volta com o bundle; de tempos em tempos, sem carga em andamento, solta o que sobrou sem dono (o que veio de um bundle
            // compartilhado que continua aberto). Medido na b6: ~50 ms cada, 1–6 mil assets soltos — não é ela que segurava a carga de 13 s.
            // 07/11/2026 (b11): no perfil mínimo a limpeza vem mais cedo (a cada 20 s com 6 descargas): o censo da b10 aos 40 s ainda tinha
            // ~15 MB de malhas de cenas que já tinham saído (_LOD1_T30, libertad, kelowna), soltas só na limpeza seguinte
            bool minimo = OrcamentoVideo.Minimo;
            if (agora > proxLimpeza && (CenasSetores.TotalDescargas - descargasNaLimpeza >= (OrcamentoVideo.AndroidLeve ? 2 : minimo ? 6 : 20) || limpezaPedida) && CenasSetores.EmAndamento == 0)
            {
                proxLimpeza = agora + (OrcamentoVideo.AndroidLeve ? 8f : minimo ? 20f : 45f); descargasNaLimpeza = CenasSetores.TotalDescargas; limpezaPedida = false;
                SoltarAvataresSemUso();
                Resources.UnloadUnusedAssets();
            }
        }

        static bool limpezaPedida;
        /// <summary>07/11/2026 (agente QQ, b10): algo soltou a referência de assets (pipa de NPC desmontada): a próxima limpeza vale mesmo sem 20 descargas.</summary>
        public static void PedirLimpeza() => limpezaPedida = true;

        /// <summary>
        /// 07/11/2026 (agente QQ, b10; censo da b9: peças do catálogo — Moletom_M1, Calca_C1, mochilas, boné, bucket, jogador_menina —
        /// e malhas WardrobeGear carregadas sem ninguém vestir): antes de cada limpeza, a pré-carga dos NPCs larga as referências
        /// (NpcsGeniesPreCarga guardava TODA peça já lida até sair da cidade; os NPCs agora desmontam longe) e o catálogo devolve ao
        /// disco as texturas das peças que nenhum AvatarMontado vivo veste (CatalogoAvatar.SoltarNaoUsadas, do agente T). O que está
        /// vestido fica; peça que voltar a ser usada é relida do disco.
        /// </summary>
        static void SoltarAvataresSemUso()
        {
#if GENIES_SDK
            try { PipaVerse.Avatares.NpcsGeniesPreCarga.Soltar(); } catch (System.Exception e) { Debug.LogException(e); }
#endif
            try { PipaVerse.AvatarProprio.CatalogoAvatar.SoltarNaoUsadas(); } catch (System.Exception e) { Debug.LogException(e); }
            try { PipaVerse.AvatarProprio.FormaCorpo.SoltarNaoUsadas(); } catch (System.Exception e) { Debug.LogException(e); }
#if !UNITY_EDITOR
            try { SoltarModelosDoJogo(); } catch (System.Exception e) { Debug.LogException(e); }   // no editor são os assets do projeto
#endif
        }

        /// <summary>
        /// 07/11/2026 (agente QQ, b12; censo: "char1" — as malhas dos modelos Meshy antigos jogador_menina/menino, digo2, dona_lucia...
        /// legíveis com ossos — e as texturas bone_ny, mochila_*, chapeu_bucket, jogador_menina_*_tex0 sem renderizador): o Jogo segura
        /// por campo serializado os prefabs <c>jogaveis</c>, <c>cachorro</c> e <c>acessorios</c>; na cidade eles só servem de molde (o
        /// empinador nasce do prefab e perde o corpo Meshy para o Genies, NpcsGenies.RemoverMeshy). Nas limpezas, as malhas e texturas
        /// desses prefabs que nenhum renderizador vivo usa voltam ao disco (Resources.UnloadAsset: o objeto continua valendo e o Unity
        /// relê do disco se alguém instanciar o prefab de novo — criação de personagem, vitrine). Nada em uso sai.
        /// </summary>
        static void SoltarModelosDoJogo()
        {
            var jogo = FindFirstObjectByType<Jogo>();
            if (jogo == null) return;
            var prefabs = new List<GameObject>();
            if (jogo.jogaveis != null) foreach (var j in jogo.jogaveis) if (j != null && j.prefab != null) prefabs.Add(j.prefab);
            // 12/11/2026 (agente t09, Eduardo: "Textura do cachorro ta bugada"): o cachorro NÃO entra mais. Ele não é só molde: o cão
            // da Praça do Vento (Missao), o do mandado (Cap. 1) e o da Dona Cida (Diárias) nascem dele DEPOIS desta limpeza, e a malha/
            // texturas relidas depois do UnloadAsset saíam erradas (cão preto com manchas prateadas). Medido no Play: tools/agentes_12-11/t09_cachorro.
            if (jogo.acessorios != null) foreach (var a in jogo.acessorios) if (a != null && a.prefab != null) prefabs.Add(a.prefab);
            if (prefabs.Count == 0) return;
            var malhas = new HashSet<Mesh>(); var texs = new HashSet<Texture>(); var ids = new List<int>();
            void Texturas(Renderer r, HashSet<Texture> em)
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    m.GetTexturePropertyNameIDs(ids);
                    foreach (var id in ids) { var t = m.GetTexture(id); if (t != null && !(t is RenderTexture)) em.Add(t); }
                }
            }
            foreach (var pf in prefabs)
                foreach (var r in pf.GetComponentsInChildren<Renderer>(true))
                {
                    var mm = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                    if (mm != null) malhas.Add(mm);
                    Texturas(r, texs);
                }
            // em uso: qualquer renderizador de cena (ativo ou não)
            var usoM = new HashSet<Mesh>(); var usoT = new HashSet<Texture>();
            foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (r == null || !r.gameObject.scene.IsValid()) continue;
                var mm = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mm != null && malhas.Contains(mm)) usoM.Add(mm);
                Texturas(r, usoT);
            }
            int nm = 0, nt = 0;
            foreach (var m in malhas) if (!usoM.Contains(m)) { try { Resources.UnloadAsset(m); nm++; } catch (System.Exception) { } }
            foreach (var t in texs) if (!usoT.Contains(t)) { try { Resources.UnloadAsset(t); nt++; } catch (System.Exception) { } }
            if (nm + nt > 0 && !soltouModelos) { soltouModelos = true; Debug.Log($"[Memoria] modelos do Jogo (jogaveis/cachorro/acessórios) sem uso de volta ao disco: {nm} malhas, {nt} texturas"); }
        }
        static bool soltouModelos;

        /// <summary>Pipeline de 04/11 (sem anéis): carrega pela distância às células, como antes.</summary>
        void CenasAntigo(Vector3 p)
        {
            float lim = RaioEntra + MARGEM_CARREGA, solta = RaioSai + MARGEM_DESCARREGA;
            string carregar = null, descarregar = null; float dc = float.MaxValue, dd = 0f;
            for (int i = 0; i < idxEnd.Length; i++)
            {
                float d = DistCaixa(idxCaixa[i], p); var e = idxEnd[i];
                bool tem = CenasSetores.Carregada(e);
                if (!tem && d < lim && d < dc && !CenasSetores.Ocupada(e) && !CenasSetores.Falhou(e)) { carregar = e; dc = d; }
                else if (tem && d > solta && d > dd) { descarregar = e; dd = d; }
            }
            if (carregar != null) CenasSetores.Carregar(carregar);
            else if (descarregar != null) CenasSetores.Descarregar(descarregar);
        }

        /// <summary>
        /// Ganchos da entrada/saída de uma cena de setor: sombras pequenas da qualidade atual, corte por
        /// tamanho da máquina fraca e CAM-04 (colisores que a câmera atravessa).
        /// </summary>
        void Ganchos(SetorConteudo c, bool entrou)
        {
            if (entrou)
            {
                if (carregados.Contains(c)) return;
                carregados.Add(c);
                if (PipaVerse.Demo.MenuInicial.MaquinaFraca)
                    foreach (var g in c.GetComponentsInChildren<LODGroup>(true))
                    {
                        if (g.lodCount != 1) continue;
                        var l = g.GetLODs();
                        if (Mathf.Abs(l[0].screenRelativeTransitionHeight - CORTE_NORMAL) > 1e-4f) continue;
                        l[0].screenRelativeTransitionHeight = CORTE_FRACA; g.SetLODs(l);
                    }
                SombrasPequenas(c, nivel <= 1);
                Camera04(c, true);
            }
            else
            {
                if (!carregados.Remove(c)) return;
                Camera04(c, false);
                c.semSombra.Clear();
            }
        }

        /// <summary>
        /// 06/11/2026 (agente QQ): colisores que chegam com a cena (o CAM-04 da partida não os viu): a câmera atravessa os que a marca
        /// do pipeline (ColisorSetor.camera, decidida com o pai e o material originais) manda; saem do registro com a cena (SS).
        /// </summary>
        static void Camera04(SetorConteudo c, bool entrou)
        {
            if (c.nivel != 0) return;
            foreach (var col in c.GetComponentsInChildren<Collider>(true))
            {
                if (col.isTrigger) continue;
                if (!entrou) { PipaVerse.GTA4.ColisaoCamera.Remover(col); continue; }
                var m = ColisorSetor.De(col);
                bool deve = m != null && m.camera >= 0 ? m.camera == 1 : PipaVerse.GTA4.MarcadorCameraAtravessa.DevePadrao(col);
                if (deve) PipaVerse.GTA4.ColisaoCamera.Registrar(col);
            }
        }

        /// <summary>JogoDemo.SombrasPequenas para uma cena de setor: desliga a sombra dos objetos &lt; 1,5 m (e só deles) ou devolve.</summary>
        static void SombrasPequenas(SetorConteudo c, bool desligar)
        {
            if (!desligar)
            {
                // T04 (26/11): só prédio/casa volta a projetar; o resto fica Off para sempre (SombraConstrucao)
                foreach (var r in c.semSombra) if (r != null && SombraConstrucao.EhConstrucao(r)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                c.semSombra.Clear(); return;
            }
            if (c.semSombra.Count > 0 || c.renderers == null) return;
            foreach (var r in c.renderers)
                if (r != null && r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On && r.bounds.size.magnitude < 1.5f)
                { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; c.semSombra.Add(r); }
        }
    }
}
