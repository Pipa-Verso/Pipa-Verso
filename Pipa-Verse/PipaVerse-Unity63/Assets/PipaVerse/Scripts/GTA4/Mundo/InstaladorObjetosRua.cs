using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// MUN-08/09 — Instalador automático em tempo de jogo (só na ReeloCity, sem gravar nada na cena nem em prefab):
    /// acha os objetos de rua da cena pelo NOME (tabela <see cref="TabelaObjetosRua"/>), põe Rigidbody CINEMÁTICO + ObjetoDeRua
    /// (+ ObjetoQuebravel quando o tipo quebra) — o objeto fica parado e barato até ser atingido; respeita os colisores que já
    /// existem (só cria caixa quando não há nenhum). Depois, a cada 1,5 s, põe o SensorImpactoMundo nos carros do trânsito,
    /// no carro com física, no jogador e nos moradores, e o GolpeObjetosRua no jogador.
    /// Chaves de desligar: <see cref="Ligado"/> = false; tabela.ligado = false; PlayerPrefs "GTA4_ObjetosRua_Desligado" = 1;
    /// linha de comando "-semObjetosRua".
    /// </summary>
    public class InstaladorObjetosRua : MonoBehaviour
    {
        public static bool Ligado = true;
        public static bool Sensores = true, GolpeNoObjeto = true;
        public const string ChavePrefs = "GTA4_ObjetosRua_Desligado";
        public static int Instalados { get; private set; }
        public static readonly Dictionary<string, int> PorTipo = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            Instalados = 0; PorTipo.Clear();
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => Tentar(SceneManager.GetActiveScene());
        static void AoCarregar(Scene s, LoadSceneMode m) { if (!PipaVerse.Mundo.CenasSetores.EhSetor(s.name)) Tentar(s); }   // 06/11 (QQ): objeto da tabela fica no núcleo; cena de setor não tem

        public static bool Desligado()
        {
            if (!Ligado) return true;
            if (PlayerPrefs.GetInt(ChavePrefs, 0) == 1) return true;
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-semObjetosRua") return true;
            return !TabelaObjetosRua.Atual.ligado;
        }

        static void Tentar(Scene s)
        {
            if (s.name != "ReeloCity" || Desligado() || FindFirstObjectByType<InstaladorObjetosRua>() != null) return;
            var g = new GameObject("GTA4_ObjetosRua");
            SceneManager.MoveGameObjectToScene(g, s);
            g.AddComponent<InstaladorObjetosRua>();
        }

        IEnumerator Start()
        {
            yield return null;   // um quadro: o resto da cidade termina de montar
            Instalados = 0; PorTipo.Clear();   // 04/11/2026: contagem desta carga (na recarga somava a anterior: 642 → 1288)
            var tab = TabelaObjetosRua.Atual;
            var ts = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (var t in ts)
            {
                if (sw.ElapsedMilliseconds > 4) { yield return null; sw.Restart(); }   // espalhado em vários quadros (≤ 4 ms cada)
                if (t == null) continue;
                var nome = t.name;
                if (nome.Length == 0 || nome.Length > 80) continue;
                var f = tab.Achar(nome, null);
                if (f == null || !f.tomba) continue;
                var caminho = Caminho(t);
                if (!f.Casa(nome, caminho) || Pular(t, caminho)) continue;
                Instalar(t.gameObject, f, tab);
            }
            var sb = new StringBuilder($"[MUN-08] objetos de rua instalados: {Instalados} —");
            foreach (var kv in PorTipo) sb.Append($" {kv.Key} {kv.Value};");
            Debug.Log(sb.ToString());

            var espera = new WaitForSeconds(1.5f);
            while (true)
            {
                if (Sensores) PorSensores();
                yield return espera;
            }
        }

        public static string Caminho(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (var p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        static bool Pular(Transform t, string caminho)
        {
            if (t.GetComponent<ObjetoDeRua>() != null) return true;
            if (t.parent != null && t.parent.GetComponentInParent<ObjetoDeRua>() != null) return true;   // peça de um objeto já instalado
            if (t.GetComponentInParent<Rigidbody>() != null) return true;                                  // carro, bike, pedaço, algo com física própria
            if (t.GetComponentInParent<CharacterController>() != null) return true;                       // gente
            if (caminho.Contains("ModelosCenario") || caminho.Contains("GTA4_Pedacos") || caminho.Contains("Interiores_Antigos")) return true;
            if (t.GetComponentInChildren<Renderer>() == null) return true;
            return false;
        }

        /// <summary>Põe os componentes num objeto (também usado pelo gerador de calçada para conferir em Play).</summary>
        public static ObjetoDeRua Instalar(GameObject go, FichaObjetoRua f, TabelaObjetosRua tab)
        {
            // colisor: respeita os que existem; sem nenhum (ou só gatilhos), caixa das malhas
            bool temSolido = false;
            foreach (var c in go.GetComponentsInChildren<Collider>()) if (!c.isTrigger && c.enabled) { temSolido = true; break; }
            // 23/11/2026 (P03, bancos quebrados): o objeto que desceu para a cena de setor sem o colisor (ficou no núcleo como
            // "<nome>_colisor") volta a ter o colisor dele mesmo; o do núcleo desliga enquanto o objeto existe (sem sólido duplicado)
            if (!temSolido) temSolido = ColisorDoSetorNoObjeto.Assumir(go);
            if (!temSolido) CaixaDasMalhas(go);
            // Rigidbody cinemático ANTES de qualquer coisa (MeshCollider côncavo em corpo dinâmico dá erro): desliga os MeshColliders,
            // cria o corpo já cinemático e religa
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null)
            {
                var mcs = go.GetComponentsInChildren<MeshCollider>();
                var estavam = new bool[mcs.Length];
                for (int i = 0; i < mcs.Length; i++) { estavam[i] = mcs[i].enabled; mcs[i].enabled = false; }
                rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true; rb.mass = Mathf.Max(0.1f, f.massa);
                for (int i = 0; i < mcs.Length; i++) mcs[i].enabled = estavam[i];
            }
            else rb.isKinematic = true;
            var o = go.AddComponent<ObjetoDeRua>();
            o.Configurar(f, tab);
            if (f.quebra && go.GetComponent<ObjetoQuebravel>() == null) go.AddComponent<ObjetoQuebravel>().Configurar(f, tab);
            Instalados++;
            PorTipo.TryGetValue(f.tipo, out var n); PorTipo[f.tipo] = n + 1;
            return o;
        }

        static void CaixaDasMalhas(GameObject go)
        {
            var t = go.transform; bool primeiro = true; Vector3 mn = Vector3.zero, mx = Vector3.zero;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = t.InverseTransformPoint(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                    if (primeiro) { mn = mx = p; primeiro = false; } else { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); }
                }
            }
            if (primeiro) return;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = (mn + mx) * 0.5f; bc.size = Vector3.Max(mx - mn, Vector3.one * 0.05f);
        }

        static void Por(GameObject g, FonteImpacto f)
        {
            if (g == null || g.GetComponent<SensorImpactoMundo>() != null) return;
            g.AddComponent<SensorImpactoMundo>().Configurar(f);
        }

        void PorSensores()
        {
            foreach (var m in FindObjectsByType<Motorista>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) Por(m.gameObject, FonteImpacto.Carro);
            foreach (var c in FindObjectsByType<CarroDirigivel>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) Por(c.gameObject, FonteImpacto.Carro);
            foreach (var m in FindObjectsByType<Morador>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) Por(m.gameObject, FonteImpacto.Npc);
            var j = Jogador.Atual;
            if (j != null)
            {
                Por(j.gameObject, FonteImpacto.Jogador);
                if (GolpeNoObjeto && j.GetComponent<Golpes>() != null && j.GetComponent<GolpeObjetosRua>() == null) j.gameObject.AddComponent<GolpeObjetosRua>();
            }
        }
    }
}
