using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>Lâmpada de poste achada pelo pipeline (mesma conta de CicloDiaNoite.LampadasDe). <c>setor</c> = cena de setor que levou o poste ("" = ficou no núcleo).</summary>
    [System.Serializable]
    public struct LampadaSetor { public Vector3 p; public bool led; public float altura; public string setor; }

    /// <summary>Objeto que o LugaresCidade examina (banco, porta, vitrine, barraca, quiosque, campinho): nome, caixa das malhas e eixos.</summary>
    [System.Serializable]
    public struct LugarCandidato { public string nome; public bool temCaixa; public Bounds caixa; public Vector3 frente, direita; public string setor; }

    /// <summary>
    /// 06/11/2026 (agente WW): objeto que um script procurava pelo nome na partida só para ler pose ou caixa (raiz das lojas da
    /// ChuvaGotas, paredes/porta da Casa_G131 do Prólogo, traves/área/passagens/gramado do campinho do PeladaPES). <c>pai</c> = nome
    /// do pai original; <c>caixa</c> = bounds do 1º Renderer ativo (GetComponentInChildren, como os scripts liam); <c>setor</c> = cena.
    /// </summary>
    [System.Serializable]
    public struct MarcoSetor { public string nome, pai; public Vector3 p, escala; public Quaternion rot; public bool temCaixa; public Bounds caixa; public string setor; }

    /// <summary>
    /// 06/11/2026 (agente WW): superfície de uma água (Lago_agua, Riacho_agua) em grade de <c>cel</c> m (AguaMundo.Nivel): a célula
    /// (cx[i], cz[i]) tem água na altura y[i]. Medida no pipeline, sem precisar da malha na partida.
    /// </summary>
    [System.Serializable]
    public class AguaSetor { public string nome; public float cel = 1f; public int[] cx = new int[0], cz = new int[0]; public float[] y = new float[0]; }

    /// <summary>Tudo que o pipeline grava (também serve de JSON no teste do editor).</summary>
    [System.Serializable]
    public class PacoteDadosSetores
    {
        /// <summary>Nomes das raízes da cena principal varridas pelo pipeline: nelas, os sistemas usam os dados e não varrem.</summary>
        public string[] raizes = new string[0];
        public LampadaSetor[] lampadas = new LampadaSetor[0];
        public LugarCandidato[] lugares = new LugarCandidato[0];
        /// <summary>Pisos dos cães (AnimaisCidade.PisoNome: calçada, asfalto, gramado, rua, beco, viela), na ordem da varredura.</summary>
        public Bounds[] pisos = new Bounds[0];
        public string[] setorPiso = new string[0];
        /// <summary>06/11/2026 (agente WW): pose e caixa dos objetos de <see cref="DadosSetoresCidade.EhMarco"/> e dos gramados até 80 m.</summary>
        public MarcoSetor[] marcos = new MarcoSetor[0];
        /// <summary>06/11/2026 (agente WW): superfícies das águas (AguaMundo).</summary>
        public AguaSetor[] aguas = new AguaSetor[0];
    }

    /// <summary>
    /// 06/11/2026 (agente SS, LEI de 06/11 "a cidade carrega por partes"): dados LEVES do cenário, calculados no pipeline das cenas de
    /// setor (WebSetoresCenas, antes de mover o visual) e guardados num objeto da cena principal. Com eles, os sistemas que varriam a
    /// cidade inteira na partida procurando objetos pelo nome (postes do CicloDiaNoite, lugares do LugaresCidade, pisos dos cães do
    /// AnimaisCidade) não precisam que esses objetos fiquem no núcleo: o visual vai para a cena de setor e o dado fica.
    /// Regra de uso (<see cref="Ignorar"/>): dentro das raízes varridas pelo pipeline vale o dado; fora delas (o que scripts criam na
    /// partida) a varredura continua como antes; nada de cena de setor entra na varredura (já está nos dados).
    /// Sem este objeto (projeto do editor, que não passa pelo pipeline) nada muda: os sistemas varrem como antes.
    /// No editor, o teste pode injetar um pacote JSON (SessionState "PV_DadosSetoresTeste" = caminho do arquivo).
    /// </summary>
    public class DadosSetoresCidade : MonoBehaviour
    {
        public PacoteDadosSetores dados = new PacoteDadosSetores();

        static DadosSetoresCidade ativo;
        static PacoteDadosSetores teste; static bool testeLido;
        static readonly HashSet<string> raizes = new HashSet<string>();
        static PacoteDadosSetores raizesDe;
        static readonly Dictionary<int, bool> cobertaPorRaiz = new Dictionary<int, bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { ultimaCena = int.MinValue; ativo = null; teste = null; testeLido = false; raizes.Clear(); raizesDe = null; cobertaPorRaiz.Clear(); marcoDe = null; marcoIdx.Clear(); }

        // ------------------------------------------------------------------ marcos (06/11/2026, agente WW)

        /// <summary>
        /// Começos de nome (ordinal) dos objetos que vão como marco: quem os procurava só lia pose/caixa. Com o marco no pacote, o
        /// nome pode sair da lista do núcleo (WebSetoresCenas.Nucleo, agente QQ) e o visual vai para a célula.
        /// </summary>
        public static readonly string[] PrefixosMarco = { "PF_Shop_", "PF_loja_", "Casa_G131_", "Trave_", "Campinho_Interior", "Passagem_Campinho" };
        /// <summary>Gramado que o PeladaPES mede: nome com "grama" e caixa até este lado em x e em z (m).</summary>
        public const float GRAMA_MAX = 80f;

        /// <summary>O nome vai como marco (<see cref="PrefixosMarco"/>).</summary>
        public static bool EhMarco(string nome)
        {
            if (string.IsNullOrEmpty(nome)) return false;
            foreach (var p in PrefixosMarco) if (nome.StartsWith(p, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>O pacote tem marcos (pipeline com o WW em diante): quem usa marco não procura o objeto.</summary>
        public static bool TemMarcos { get { var d = Atual; return d != null && d.marcos != null && d.marcos.Length > 0; } }

        static PacoteDadosSetores marcoDe; static readonly Dictionary<string, int> marcoIdx = new Dictionary<string, int>();

        /// <summary>Primeiro marco com este nome exato (false = sem pacote ou sem esse nome).</summary>
        public static bool Marco(string nome, out MarcoSetor m)
        {
            m = default; var d = Atual; if (d == null || d.marcos == null || d.marcos.Length == 0 || nome == null) return false;
            if (marcoDe != d)
            {
                marcoIdx.Clear(); marcoDe = d;
                for (int i = 0; i < d.marcos.Length; i++) if (d.marcos[i].nome != null && !marcoIdx.ContainsKey(d.marcos[i].nome)) marcoIdx[d.marcos[i].nome] = i;
            }
            if (!marcoIdx.TryGetValue(nome, out int k)) return false;
            m = d.marcos[k]; return true;
        }

        /// <summary>Marcos cujo nome começa por <paramref name="prefixo"/> (na ordem da varredura).</summary>
        public static void Marcos(string prefixo, List<MarcoSetor> saida)
        {
            var d = Atual; if (d == null || d.marcos == null) return;
            foreach (var m in d.marcos) if (m.nome != null && m.nome.StartsWith(prefixo, System.StringComparison.Ordinal)) saida.Add(m);
        }

        /// <summary>Marcos de gramado (nome com "grama", até <see cref="GRAMA_MAX"/> m) — PeladaPES.</summary>
        public static void Gramados(List<MarcoSetor> saida)
        {
            var d = Atual; if (d == null || d.marcos == null) return;
            foreach (var m in d.marcos) if (m.temCaixa && m.nome != null && m.nome.ToLowerInvariant().Contains("grama")) saida.Add(m);
        }

        static MarcoSetor MarcoDe(Transform t, Renderer r)
        {
            var m = new MarcoSetor { nome = t.name, pai = t.parent != null ? t.parent.name : "", p = t.position, escala = t.lossyScale, rot = t.rotation, setor = "" };
            if (r != null) { m.temCaixa = true; m.caixa = r.bounds; }
            return m;
        }

        void Awake() { ativo = this; cobertaPorRaiz.Clear(); }
        void OnDestroy() { if (ativo == this) ativo = null; cobertaPorRaiz.Clear(); }

        /// <summary>O pacote da cidade carregada (null = sem pipeline: varrer como antes).</summary>
        public static PacoteDadosSetores Atual
        {
            get
            {
                if (ativo != null) return ativo.dados;
#if UNITY_EDITOR
                if (!testeLido)
                {
                    testeLido = true;
                    var arq = UnityEditor.SessionState.GetString("PV_DadosSetoresTeste", "");
                    if (arq.Length > 0 && System.IO.File.Exists(arq))
                    {
                        teste = JsonUtility.FromJson<PacoteDadosSetores>(System.IO.File.ReadAllText(arq));
                        Debug.Log($"[DadosSetores] TESTE: pacote {arq}: {teste.lampadas.Length} lâmpadas, {teste.lugares.Length} lugares, {teste.pisos.Length} pisos, {teste.raizes.Length} raízes");
                    }
                }
                return teste;
#else
                return null;
#endif
            }
        }

        /// <summary>Cena aditiva de setor (WebSetoresCenas grava Setor_a_b).</summary>
        public static bool EhCenaSetor(Scene s)
        {
            if (!s.IsValid()) return false;
            int h = s.handle; if (h == ultimaCena) return ultimaEhSetor;     // sem alocar o nome a cada objeto da varredura
            ultimaCena = h; ultimaEhSetor = s.name.StartsWith("Setor_"); return ultimaEhSetor;
        }
        static int ultimaCena = int.MinValue; static bool ultimaEhSetor;

        /// <summary>
        /// true = a varredura pula este objeto: está numa cena de setor (vem pelos dados) ou numa raiz que o pipeline já varreu
        /// (o dado dela está no pacote). Sem pacote: só pula cena de setor.
        /// </summary>
        public static bool Ignorar(Transform t)
        {
            var go = t.gameObject;
            if (EhCenaSetor(go.scene)) return true;
            var d = Atual; if (d == null || d.raizes == null || d.raizes.Length == 0) return false;
            if (raizesDe != d) { raizes.Clear(); foreach (var r in d.raizes) raizes.Add(r); raizesDe = d; cobertaPorRaiz.Clear(); }
            var raiz = t.root;
            int id = raiz.GetInstanceID();
            if (!cobertaPorRaiz.TryGetValue(id, out bool c)) { c = raizes.Contains(raiz.name); cobertaPorRaiz[id] = c; }
            return c;
        }

        /// <summary>A cena de setor <paramref name="setor"/> está carregada ("" = núcleo, sempre).</summary>
        public static bool Disponivel(string setor) => string.IsNullOrEmpty(setor) || StreamingSetores.SetorAtivo(setor);

        // ------------------------------------------------------------------ coleta (pipeline e teste)

        /// <summary>
        /// Coleta na cena (pipeline, ANTES de mover o visual; teste do editor). Guarda a referência de cada achado para
        /// <see cref="Marcar"/> saber em que cena de setor ele foi parar.
        /// </summary>
        public sealed class Coleta
        {
            public readonly PacoteDadosSetores pacote = new PacoteDadosSetores();
            readonly List<LampadaSetor> lampadas = new List<LampadaSetor>(); readonly List<Transform> refLampada = new List<Transform>();
            readonly List<LugarCandidato> lugares = new List<LugarCandidato>(); readonly List<Transform> refLugar = new List<Transform>();
            readonly List<Bounds> pisos = new List<Bounds>(); readonly List<string> setorPiso = new List<string>(); readonly List<MeshRenderer> refPiso = new List<MeshRenderer>();
            readonly List<MarcoSetor> marcos = new List<MarcoSetor>(); readonly List<Transform> refMarco = new List<Transform>();
            readonly List<AguaSetor> aguas = new List<AguaSetor>();

            public int Lampadas => lampadas.Count; public int Lugares => lugares.Count; public int Pisos => pisos.Count;
            public int Marcos => marcos.Count; public int Aguas => aguas.Count;

            /// <summary>Varre a cena como os sistemas varrem na partida (mesmas regras, mesma ordem do FindObjectsByType).</summary>
            public static Coleta De(Scene cena)
            {
                var c = new Coleta();
                var nomes = new List<string>(); foreach (var r in cena.GetRootGameObjects()) nomes.Add(r.name);
                c.pacote.raizes = nomes.ToArray();
                // postes: CicloDiaNoite.AcharPostesAosPoucos (Transform ativos)
                var achadas = new List<(Vector3 p, bool led, float altura)>();
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (t.gameObject.scene != cena) continue;
                    achadas.Clear(); CicloDiaNoite.LampadasDe(t, achadas);
                    foreach (var a in achadas) { c.lampadas.Add(new LampadaSetor { p = a.p, led = a.led, altura = a.altura, setor = "" }); c.refLampada.Add(t); }
                    // lugares: LugaresCidade.Start (Transform ativos)
                    var n = t.name.ToLowerInvariant();
                    if (LugaresCidade.Candidato(n))
                    {
                        var cx = LugaresCidade.Caixa(t);
                        c.lugares.Add(new LugarCandidato { nome = t.name, temCaixa = cx.HasValue, caixa = cx ?? default, frente = t.forward, direita = t.right, setor = "" });
                        c.refLugar.Add(t);
                    }
                    // marcos (06/11, WW): só pose/caixa — a mesma leitura dos scripts (Transform ativo, 1º Renderer ativo)
                    if (EhMarco(t.name)) { c.marcos.Add(MarcoDe(t, t.GetComponentInChildren<Renderer>())); c.refMarco.Add(t); }
                }
                // pisos dos cães: AnimaisCidade.EscolherPisos (MeshRenderer ligados e ativos)
                foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (mr.gameObject.scene != cena || !mr.gameObject.activeInHierarchy) continue;
                    // gramado do campinho (PeladaPES.MedirCampo: Renderer de objeto ativo, nome com "grama", até GRAMA_MAX m)
                    var bg = mr.bounds;
                    if (bg.size.x <= GRAMA_MAX && bg.size.z <= GRAMA_MAX && mr.name.ToLowerInvariant().Contains("grama"))
                    { c.marcos.Add(MarcoDe(mr.transform, mr)); c.refMarco.Add(mr.transform); }
                    if (!mr.enabled) continue;
                    if (AnimaisCidade.PisoNome(mr, out var b)) { c.pisos.Add(b); c.setorPiso.Add(""); c.refPiso.Add(mr); }
                }
                // águas (06/11, WW; AguaMundo.Nivel): a superfície em grade, medida da malha aqui (na partida não precisa dela)
                foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (mf.gameObject.scene != cena || !AguaMundo.EhAgua(mf.name) || mf.sharedMesh == null) continue;
                    var a = AguaMundo.Rasterizar(mf); if (a != null) c.aguas.Add(a);
                }
                c.Fechar();
                return c;
            }

            /// <summary>Depois de mover o visual para a cena <paramref name="nova"/> (antes de fechá-la): marca o que foi junto.</summary>
            public void Marcar(Scene nova, string nome)
            {
                for (int i = 0; i < lampadas.Count; i++)
                    if (string.IsNullOrEmpty(lampadas[i].setor) && Foi(refLampada[i], nova)) { var l = lampadas[i]; l.setor = nome; lampadas[i] = l; }
                for (int i = 0; i < lugares.Count; i++)
                    if (string.IsNullOrEmpty(lugares[i].setor) && Foi(refLugar[i], nova)) { var l = lugares[i]; l.setor = nome; lugares[i] = l; }
                for (int i = 0; i < pisos.Count; i++)
                    if (string.IsNullOrEmpty(setorPiso[i]) && refPiso[i] != null && refPiso[i].gameObject.scene == nova) setorPiso[i] = nome;
                for (int i = 0; i < marcos.Count; i++)
                    if (string.IsNullOrEmpty(marcos[i].setor) && Foi(refMarco[i], nova)) { var m = marcos[i]; m.setor = nome; marcos[i] = m; }
                Fechar();
            }

            /// <summary>O objeto, ou alguma malha dele, foi para a cena <paramref name="nova"/>.</summary>
            static bool Foi(Transform t, Scene nova)
            {
                if (t == null) return false;
                if (t.gameObject.scene == nova) return true;
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) if (r.gameObject.scene == nova) return true;
                return false;
            }

            void Fechar()
            {
                pacote.lampadas = lampadas.ToArray(); pacote.lugares = lugares.ToArray();
                pacote.pisos = pisos.ToArray(); pacote.setorPiso = setorPiso.ToArray();
                pacote.marcos = marcos.ToArray(); pacote.aguas = aguas.ToArray();
            }

            public int NoSetor()
            {
                int n = 0;
                foreach (var l in lampadas) if (!string.IsNullOrEmpty(l.setor)) n++;
                foreach (var l in lugares) if (!string.IsNullOrEmpty(l.setor)) n++;
                foreach (var s in setorPiso) if (!string.IsNullOrEmpty(s)) n++;
                foreach (var m in marcos) if (!string.IsNullOrEmpty(m.setor)) n++;
                return n;
            }
        }
    }
}
