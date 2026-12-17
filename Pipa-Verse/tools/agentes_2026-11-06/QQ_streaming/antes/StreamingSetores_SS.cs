using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Cidade por setores (04/11/2026, plano de otimização, etapa 3): a cada <see cref="INTERVALO"/> s decide, célula por célula
    /// (<see cref="SetorCidade"/>), se o detalhe aparece (perto) ou só a versão distante (longe). A distância é medida do jogador e
    /// do ponto à frente dele (velocidade × <see cref="ANTECIPA"/> s: de bike o próximo pedaço fica pronto antes de chegar). Entra
    /// no detalhe a menos de <see cref="RaioEntra"/> m e só volta à versão distante além de <see cref="RaioSai"/> m (folga maior para
    /// sair do que para entrar). No máximo <see cref="TROCAS_POR_VEZ"/> trocas por rodada, as mais perto primeiro. Pontos fixados
    /// (<see cref="Fixar"/>: a pipa no ar, o destino do GPS, uma disputa) mantêm o detalhe em volta.
    /// Cenas de setor (SetorCidade.cenaSetor, geradas por WebSetoresCenas na build): carrega a cena quando alguma célula dela fica a
    /// menos de RaioEntra + <see cref="MARGEM_CARREGA"/> m e descarrega além de RaioSai + <see cref="MARGEM_DESCARREGA"/> m (via
    /// <see cref="CenasSetores"/>, uma operação por vez); a célula só troca para o detalhe quando a cena dela já carregou.
    /// Sem células na cena (projeto do editor, que não passa pelo pipeline da build) não faz nada.
    /// </summary>
    public class StreamingSetores : MonoBehaviour
    {
        public const float INTERVALO = 0.2f, ANTECIPA = 2.5f, MARGEM_CARREGA = 80f, MARGEM_DESCARREGA = 160f;
        public const int TROCAS_POR_VEZ = 6;
        /// <summary>
        /// 05/11/2026 (agente AA): além das 6 células, no máximo este tanto de renderizadores trocados por rodada (a 1ª troca sempre
        /// passa). Uma célula da Vila tem até ~2,2 mil renderizadores; 6 dessas juntas são ~13 mil renderizadores mudando no mesmo
        /// quadro (o GPU Resident Drawer reprocessa cada MeshRenderer alterado no PostLateUpdate). Assim o pico fica espalhado.
        /// </summary>
        public const int RENDERERS_POR_VEZ = 4000;
        /// <summary>Raios por nível de qualidade (0 Baixa, 1 Média, 2 Alta): entra no detalhe / volta à versão distante (m).</summary>
        static readonly float[] ENTRA = { 110f, 160f, 210f }, SAI = { 140f, 200f, 260f };
        /// <summary>
        /// Nível de qualidade atual (JogoDemo.Qualidade faz <c>StreamingSetores.Nivel = q</c>). Ao mudar, as cenas de setor já
        /// carregadas recebem a mesma regra do JogoDemo.SombrasPequenas (Baixa/Média: objeto &lt; 1,5 m sem sombra; Alta: volta).
        /// </summary>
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
        /// <summary>Corte por tamanho dos objetos sem LOD (CortePorTamanho): o pipeline grava este nas cenas de setor; na máquina fraca vira <see cref="CORTE_FRACA"/> quando o setor entra.</summary>
        public const float CORTE_NORMAL = 0.006f, CORTE_FRACA = 0.02f;
        static readonly int idLodK = Shader.PropertyToID("_SetorLodK");
        public static float RaioEntra => ENTRA[Mathf.Clamp(Nivel, 0, 2)];
        public static float RaioSai => SAI[Mathf.Clamp(Nivel, 0, 2)];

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

        /// <summary>
        /// Teleporte/interior: true quando todas as células a menos de <paramref name="raio"/> m de <paramref name="p"/> já mostram o
        /// detalhe. Quem vai teleportar chama <see cref="Fixar"/> no destino e espera isto (o chão/colisão já está sempre na cena principal).
        /// </summary>
        public static bool ProntoEm(Vector3 p, float raio = 60f)
        {
            if (atual == null) return true;
            foreach (var s in atual.setores) if (s != null && s.Distancia(p) < raio && !s.Perto) return false;
            return true;
        }

        /// <summary>Células com detalhe agora / total (para o relatório do percurso).</summary>
        /// <summary>Renderizadores trocados na última rodada (para o medidor do percurso).</summary>
        public static int UltimaRodada { get; private set; }

        public static string Estado => atual == null ? "sem setores" : $"{atual.perto}/{atual.setores.Length} células com detalhe, {CenasSetores.Carregadas} cenas de setor";

        /// <summary>Cena de setor ativada/desativada (SetorConteudo): entrega/retira o detalhe das células dela.</summary>
        public static void Registrar(SetorConteudo c, bool entrou)
        {
            // 06/11/2026 (agente SS): quais cenas de setor estão na memória agora, para os sistemas que só valem nelas (luz dos postes)
            if (c != null && !string.IsNullOrEmpty(c.endereco))
            {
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
            foreach (var x in setores)
            {
                atual.porChave[x.chave] = x;
                if (string.IsNullOrEmpty(x.cenaSetor)) continue;
                if (!atual.cenas.TryGetValue(x.cenaSetor, out var l)) atual.cenas[x.cenaSetor] = l = new List<SetorCidade>();
                l.Add(x);
            }
            pinos.Clear();
            foreach (var c in pendentes) if (c != null) atual.Aplicar(c, true);
            pendentes.Clear();
            Debug.Log($"[Setores] {setores.Length} células da cidade com versão distante, {atual.cenas.Count} cenas de setor");
        }

        SetorCidade[] setores;
        readonly Dictionary<Vector2Int, SetorCidade> porChave = new Dictionary<Vector2Int, SetorCidade>();
        readonly Dictionary<string, List<SetorCidade>> cenas = new Dictionary<string, List<SetorCidade>>();
        readonly List<(SetorCidade s, float d, bool perto)> trocas = new List<(SetorCidade, float, bool)>();
        readonly Dictionary<SetorCidade, float> dist = new Dictionary<SetorCidade, float>();
        Transform alvo; Vector3 antes; float relogio; int perto;
        /// <summary>Ordem das trocas sem alocar a cada rodada: primeiro as que entram (mais perto primeiro), depois as que saem (mais longe primeiro).</summary>
        sealed class OrdemTrocas : IComparer<(SetorCidade s, float d, bool perto)>
        {
            public static readonly OrdemTrocas I = new OrdemTrocas();
            public int Compare((SetorCidade s, float d, bool perto) a, (SetorCidade s, float d, bool perto) b) =>
                a.perto != b.perto ? (a.perto ? -1 : 1) : a.perto ? a.d.CompareTo(b.d) : b.d.CompareTo(a.d);
        }

        void OnDestroy() { if (atual == this) atual = null; }

        readonly List<SetorConteudo> carregados = new List<SetorConteudo>();

        void Aplicar(SetorConteudo c, bool entrou)
        {
            if (c.chaves == null || c.inicio == null) return;
            Ganchos(c, entrou);
            for (int i = 0; i < c.chaves.Length && i + 1 < c.inicio.Length; i++)
            {
                if (!porChave.TryGetValue(c.chaves[i], out var s) || s == null) continue;
                if (entrou) s.AdicionarDetalhe(c.renderers, c.inicio[i], c.inicio[i + 1]);
                else { if (s.Perto) perto--; s.RemoverDetalhe(); }
            }
        }

        void Update()
        {
            relogio += Time.unscaledDeltaTime;
            if (relogio < INTERVALO) return;
            float dt = relogio; relogio = 0f;
            if (alvo == null) { var j = Jogador.Atual; alvo = j != null ? j.transform : Camera.main != null ? Camera.main.transform : null; if (alvo == null) return; antes = alvo.position; }
            var p = alvo.position;
            // versão distante: cada objeto some na mesma distância do LODGroup original (lodBias / tan(fov/2) da câmera do jogo)
            var cam = Camera.main;
            if (cam != null) Shader.SetGlobalFloat(idLodK, QualitySettings.lodBias / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            var v = (p - antes) / Mathf.Max(dt, 1e-3f); antes = p;
            if (v.sqrMagnitude > 60f * 60f) v = Vector3.zero;   // teleporte: sem antecipar
            var frente = p + new Vector3(v.x, 0f, v.z) * ANTECIPA;
            pinos.RemoveAll(x => x.ate < Time.time);
            float entra = RaioEntra, sai = RaioSai;
            trocas.Clear(); dist.Clear(); perto = 0;
            foreach (var s in setores)
            {
                if (s == null) continue;
                float d = Mathf.Min(s.Distancia(p), s.Distancia(frente));
                foreach (var pi in pinos) d = Mathf.Min(d, Mathf.Max(0f, s.Distancia(pi.p) - pi.raio));
                dist[s] = d;
                if (s.Perto) { perto++; if (d > sai) trocas.Add((s, d, false)); }
                else if (d < entra && s.DetalhePronto) trocas.Add((s, d, true));
            }
            // primeiro as que entram (mais perto primeiro), depois as que saem (mais longe primeiro)
            trocas.Sort(OrdemTrocas.I);
            int rs = 0;
            for (int i = 0; i < trocas.Count && i < TROCAS_POR_VEZ; i++)
            {
                int n = trocas[i].s.Renderizadores;
                if (i > 0 && rs + n > RENDERERS_POR_VEZ) break;   // o resto fica para a próxima rodada (0,2 s)
                rs += n;
                trocas[i].s.Mostrar(trocas[i].perto); perto += trocas[i].perto ? 1 : -1;
            }
            UltimaRodada = rs;
            if (cenas.Count > 0) Cenas();
        }

        /// <summary>
        /// Ganchos da entrada/saída de uma cena de setor (docs/architecture/setores-cidade-streaming.md §5): o chão molhado
        /// (ChuvaChao) registra/tira os renderers dela, as sombras pequenas seguem a qualidade atual e, na máquina fraca, o corte por
        /// tamanho (LODGroup de 1 nível gravado pelo pipeline) vai para 2% da tela, como o CortePorTamanho faz na cena principal.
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
                PipaVerse.GTA4.ChuvaChao.Registrar(c.renderers, true);
            }
            else
            {
                if (!carregados.Remove(c)) return;
                PipaVerse.GTA4.ChuvaChao.Registrar(c.renderers, false);
                c.semSombra.Clear();
            }
        }

        /// <summary>JogoDemo.SombrasPequenas para uma cena de setor: desliga a sombra dos objetos &lt; 1,5 m (e só deles) ou devolve.</summary>
        static void SombrasPequenas(SetorConteudo c, bool desligar)
        {
            if (!desligar)
            {
                foreach (var r in c.semSombra) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                c.semSombra.Clear(); return;
            }
            if (c.semSombra.Count > 0 || c.renderers == null) return;
            foreach (var r in c.renderers)
                if (r != null && r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On && r.bounds.size.magnitude < 1.5f)
                { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; c.semSombra.Add(r); }
        }

        /// <summary>Cenas de setor: carrega a mais perto que falta (dentro da margem), descarrega a mais longe que sobra.</summary>
        void Cenas()
        {
            string carregar = null, descarregar = null; float dc = float.MaxValue, dd = 0f;
            float lim = RaioEntra + MARGEM_CARREGA, solta = RaioSai + MARGEM_DESCARREGA;
            foreach (var kv in cenas)
            {
                float d = float.MaxValue;
                foreach (var s in kv.Value) if (s != null && dist.TryGetValue(s, out var x)) d = Mathf.Min(d, x);
                bool tem = CenasSetores.Carregada(kv.Key);
                if (!tem && d < lim && d < dc && !CenasSetores.Ocupada(kv.Key)) { carregar = kv.Key; dc = d; }
                else if (tem && d > solta && d > dd) { descarregar = kv.Key; dd = d; }
            }
            if (carregar != null) CenasSetores.Carregar(carregar);
            else if (descarregar != null) CenasSetores.Descarregar(descarregar);
        }
    }
}
