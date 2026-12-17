using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// 01/12/2026 (bug 3, Eduardo: andando de skate na orla — calçada larga entre a avenida da praia e o canteiro de palmeiras e
    /// postes — o skate para seco "no nada", várias vezes). Desde a cidade por partes o gerador de setores deixa no NÚCLEO (sempre
    /// carregado) o colisor de todo objeto cujo nome ou o do pai CONTÉM "rua", "grama", "piso"… (<c>CidadeSetoresCenas.ColisorFica</c>):
    /// o núcleo tem 80 Arvore_rua, 33 Palmeira_rua, 28 Arvore_Rua_Lateral_Oeste… "_colisor" (cápsulas de ~0,30 m de raio e 3,5 m de
    /// altura) e o visual só chega com a cena de 50 m do setor. Os postes assumem o colisor quando o visual chega
    /// (<see cref="ColisorDoSetorNoObjeto"/>); árvores e palmeiras nunca — se o visual não carregou, mudou de lugar ou não existe mais,
    /// sobra um tronco INVISÍVEL onde o skate (e quem anda) bate.
    /// <para>Aqui (sem precisar gerar os setores de novo): os colisores de vegetação do núcleo começam DESLIGADOS e cada um só liga
    /// enquanto existe, numa cena carregada, o visual de mesmo nome no mesmo lugar (com malha). Este componente vai no visual: ligado
    /// = colisor do núcleo ligado; desligado/destruído (a cena do setor saiu) = desligado. Árvore que se vê continua sólida.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public class ColisorSoComVisual : MonoBehaviour
    {
        /// <summary>Começo do nome (minúsculo) dos "_colisor" do núcleo que só valem com o visual: vegetação.</summary>
        public static readonly string[] Prefixos = { "arvore", "árvore", "palmeira", "coqueiro" };
        /// <summary>Distância máxima (m) entre o colisor do núcleo e o visual de mesmo nome (o gerador copia o transform no mundo).</summary>
        const float MESMO_LUGAR = 0.05f;

        static Dictionary<string, List<Collider>> indice;
        /// <summary>Quantos visuais ligados seguram cada colisor controlado (liga com 1 ou mais).</summary>
        static readonly Dictionary<Collider, int> donos = new Dictionary<Collider, int>();
        static Scene cenaIndice;
        /// <summary>Colisores de vegetação do núcleo sob controle nesta partida (prova/diagnóstico).</summary>
        public static int Controlados { get; private set; }
        /// <summary>Quantos deles estão ligados agora (visual carregado).</summary>
        public static int Ligados { get { int n = 0; foreach (var kv in donos) if (kv.Key != null && kv.Value > 0) n++; return n; } }

        readonly List<Collider> meus = new List<Collider>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { indice = null; donos.Clear(); Controlados = 0; cenaIndice = default; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.isLoaded) AoCarregar(s, LoadSceneMode.Additive); }
        }

        static void AoCarregar(Scene s, LoadSceneMode m)
        {
            bool velho = indice == null || !cenaIndice.IsValid() || !cenaIndice.isLoaded;
            if (velho)
            {
                Montar();
                if (indice.Count == 0) return;
                for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); if (c.isLoaded) Varrer(c); }
                return;
            }
            if (indice.Count > 0) Varrer(s);
        }

        /// <summary>O nome (de um "_colisor" do núcleo, sem o sufixo) é de vegetação?</summary>
        public static bool Vegetacao(string nome)
        {
            var n = nome.ToLowerInvariant();
            foreach (var p in Prefixos) if (n.StartsWith(p, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Acha os colisores de vegetação separados no núcleo ("…_colisor" com ColisorSetor) e desliga todos.</summary>
        static void Montar()
        {
            indice = new Dictionary<string, List<Collider>>(); donos.Clear(); Controlados = 0; cenaIndice = default;
            foreach (var m in Object.FindObjectsByType<PipaVerse.Mundo.ColisorSetor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var n = m.name; if (!n.EndsWith("_colisor")) continue;
                n = n.Substring(0, n.Length - "_colisor".Length);
                if (!Vegetacao(n)) continue;
                foreach (var c in m.GetComponents<Collider>())
                {
                    if (c == null || c.isTrigger || !c.enabled) continue;                     // desligado por outro sistema: não mexe
                    if (!indice.TryGetValue(n, out var l)) indice[n] = l = new List<Collider>();
                    l.Add(c); donos[c] = 0; c.enabled = false; Controlados++;
                }
                cenaIndice = m.gameObject.scene;
            }
            if (Controlados > 0) Debug.Log($"[ColisorSoComVisual] {Controlados} colisores de árvore/palmeira do núcleo só valem com o visual carregado (antes ficavam invisíveis sem ele)");
        }

        /// <summary>Visuais de vegetação desta cena com colisor no núcleo no mesmo lugar: liga o colisor enquanto o visual existir.</summary>
        static void Varrer(Scene s)
        {
            if (!s.IsValid() || !s.isLoaded) return;
            int achados = 0;
            foreach (var raiz in s.GetRootGameObjects())
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (!indice.TryGetValue(t.name, out var lista)) continue;
                if (t.GetComponentInChildren<Renderer>(true) == null) continue;               // sem malha: não é o visual
                ColisorSoComVisual dono = null;
                foreach (var c in lista)
                {
                    if (c == null || (c.transform.position - t.position).sqrMagnitude > MESMO_LUGAR * MESMO_LUGAR) continue;
                    if (dono == null && !t.TryGetComponent(out dono)) dono = t.gameObject.AddComponent<ColisorSoComVisual>();
                    if (dono.meus.Contains(c)) continue;
                    dono.meus.Add(c); achados++;
                    if (dono.isActiveAndEnabled) Contar(c, +1);                                // o OnEnable do AddComponent rodou com a lista vazia
                }
            }
            // prova no Console (no máximo 1 linha a cada 10 s): árvore visível tem que ter colisor ligado
            if (achados > 0 && Time.unscaledTime - tLog >= 10f) { tLog = Time.unscaledTime; Debug.Log($"[ColisorSoComVisual] cena {s.name}: {achados} árvores/palmeiras com o colisor do núcleo ligado; agora {Ligados} de {Controlados} ligados"); }
        }
        static float tLog = -99f;

        static void Contar(Collider c, int d)
        {
            if (c == null) return;
            donos.TryGetValue(c, out int n); n = Mathf.Max(0, n + d); donos[c] = n;
            c.enabled = n > 0;
        }

        /// <summary>Este colisor do núcleo é controlado aqui (liga/desliga com o visual)?</summary>
        public static bool Controla(Collider c) => c != null && donos.ContainsKey(c);
        /// <summary>Volta o colisor controlado ao estado que o visual manda (ligado só com visual carregado).</summary>
        public static void Reaplicar(Collider c) { if (c != null && donos.TryGetValue(c, out int n)) c.enabled = n > 0; }

        void OnEnable() { foreach (var c in meus) Contar(c, +1); }
        void OnDisable() { foreach (var c in meus) Contar(c, -1); }
    }
}
