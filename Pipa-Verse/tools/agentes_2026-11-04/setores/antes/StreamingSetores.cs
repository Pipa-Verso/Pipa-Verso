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
    /// (<see cref="Fixar"/>: a pipa no ar, o destino do GPS, uma disputa) mantêm o detalhe em volta. Sem células na cena (projeto do
    /// editor, que não passa pelo pipeline da build) não faz nada.
    /// </summary>
    public class StreamingSetores : MonoBehaviour
    {
        public const float INTERVALO = 0.2f, ANTECIPA = 2.5f;
        public const int TROCAS_POR_VEZ = 6;
        /// <summary>Raios por nível de qualidade (0 Baixa, 1 Média, 2 Alta): entra no detalhe / volta à versão distante (m).</summary>
        static readonly float[] ENTRA = { 110f, 160f, 210f }, SAI = { 140f, 200f, 260f };
        /// <summary>Nível de qualidade atual (JogoDemo.Qualidade).</summary>
        public static int Nivel = 1;
        public static float RaioEntra => ENTRA[Mathf.Clamp(Nivel, 0, 2)];
        public static float RaioSai => SAI[Mathf.Clamp(Nivel, 0, 2)];

        struct Pino { public Vector3 p; public float raio, ate; public object dono; }
        static readonly List<Pino> pinos = new List<Pino>();
        static StreamingSetores atual;

        /// <summary>Mantém o detalhe num raio em volta de <paramref name="p"/> por <paramref name="segundos"/> (renovar enquanto valer). Um pino por dono.</summary>
        public static void Fixar(object dono, Vector3 p, float raio, float segundos = 1f)
        {
            for (int i = 0; i < pinos.Count; i++) if (pinos[i].dono == dono) { pinos[i] = new Pino { p = p, raio = raio, ate = Time.time + segundos, dono = dono }; return; }
            pinos.Add(new Pino { p = p, raio = raio, ate = Time.time + segundos, dono = dono });
        }

        /// <summary>Células com detalhe agora / total (para o relatório do percurso).</summary>
        public static string Estado => atual == null ? "sem setores" : $"{atual.perto}/{atual.setores.Length} células com detalhe";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            AoCarregar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AoCarregar(Scene s, LoadSceneMode m)
        {
            if (s.name != "ReeloCity" || atual != null) return;
            var setores = FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (setores.Length == 0) return;
            atual = new GameObject("StreamingSetores").AddComponent<StreamingSetores>();
            atual.setores = setores;
            pinos.Clear();
            Debug.Log($"[Setores] {setores.Length} células da cidade com versão distante");
        }

        SetorCidade[] setores;
        readonly List<(SetorCidade s, float d, bool perto)> trocas = new List<(SetorCidade, float, bool)>();
        Transform alvo; Vector3 antes; float relogio; int perto;

        void OnDestroy() { if (atual == this) atual = null; }

        void Update()
        {
            relogio += Time.unscaledDeltaTime;
            if (relogio < INTERVALO) return;
            float dt = relogio; relogio = 0f;
            if (alvo == null) { var j = FindFirstObjectByType<Jogador>(); alvo = j != null ? j.transform : Camera.main != null ? Camera.main.transform : null; if (alvo == null) return; antes = alvo.position; }
            var p = alvo.position;
            var v = (p - antes) / Mathf.Max(dt, 1e-3f); antes = p;
            if (v.sqrMagnitude > 60f * 60f) v = Vector3.zero;   // teleporte: sem antecipar
            var frente = p + new Vector3(v.x, 0f, v.z) * ANTECIPA;
            pinos.RemoveAll(x => x.ate < Time.time);
            float entra = RaioEntra, sai = RaioSai;
            trocas.Clear(); perto = 0;
            foreach (var s in setores)
            {
                if (s == null) continue;
                float d = Mathf.Min(s.Distancia(p), s.Distancia(frente));
                foreach (var pi in pinos) d = Mathf.Min(d, Mathf.Max(0f, s.Distancia(pi.p) - pi.raio));
                if (s.Perto) { perto++; if (d > sai) trocas.Add((s, d, false)); }
                else if (d < entra) trocas.Add((s, d, true));
            }
            // primeiro as que entram (mais perto primeiro), depois as que saem (mais longe primeiro)
            trocas.Sort((a, b) => a.perto != b.perto ? (a.perto ? -1 : 1) : a.perto ? a.d.CompareTo(b.d) : b.d.CompareTo(a.d));
            for (int i = 0; i < trocas.Count && i < TROCAS_POR_VEZ; i++) { trocas[i].s.Mostrar(trocas[i].perto); perto += trocas[i].perto ? 1 : -1; }
        }
    }
}
