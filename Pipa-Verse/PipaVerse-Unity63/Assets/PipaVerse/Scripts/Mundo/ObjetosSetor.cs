using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// 06/11/2026 (agente WW, LEI do Eduardo de 06/11 "carregar por partes": o núcleo da cidade não pode prender objeto só porque um
    /// script procura o nome dele na partida). Índice dos objetos das cenas de setor PERTO (Perto_x_y; as Medio_/Longe_ são cópias de
    /// LOD e não entram) cujo nome começa por um prefixo que algum sistema observa. A cena entra (StreamingSetores.CenaMudou) →
    /// no quadro seguinte, com ela já carregada, é varrida uma vez por todos os prefixos e cada observador recebe <c>chegou</c>;
    /// a cena sai → <c>saiu</c> na hora (o objeto ainda existe), para desfazer o que foi feito nele.
    /// <para>Quem só precisa de posição, caixa ou nome (marcador, gatilho, marquise de chuva, medida do campo) lê do
    /// <see cref="DadosSetoresCidade"/> (marcos), sem o objeto carregado. Isto aqui é para quem precisa do objeto (ligar, desligar,
    /// esconder renderizador, medir caixa da malha).</para>
    /// <para>Sem cenas de setor (projeto do editor) nada chega: os sistemas acham o objeto no núcleo como antes.</para>
    /// Ref: docs/architecture/setores-cidade-streaming.md §5 (mesmo padrão do TrafegoCidade.CarrosProntos).
    /// </summary>
    public static class ObjetosSetor
    {
        sealed class Observador
        {
            public Object dono; public bool temDono; public string prefixo;
            public System.Action<Transform> chegou, saiu; public System.Action<Scene> cena;
            public bool Morto => temDono && dono == null;
        }

        static readonly List<Observador> observadores = new List<Observador>();
        static readonly List<string> prefixos = new List<string>();
        /// <summary>Cenas perto já varridas (ainda carregadas) → objetos delas com nome observado.</summary>
        static readonly Dictionary<string, List<Transform>> porCena = new Dictionary<string, List<Transform>>();
        static readonly Queue<string> fila = new Queue<string>();
        static readonly HashSet<string> naFila = new HashSet<string>();
        static ObjetosSetorRelogio relogio;
        /// <summary>Cenas varridas por quadro (as que chegam juntas se espalham).</summary>
        public const int CENAS_POR_QUADRO = 4;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            observadores.Clear(); prefixos.Clear(); porCena.Clear(); fila.Clear(); naFila.Clear(); relogio = null; ComSetores = false;
            StreamingSetores.CenaMudou -= AoMudar;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Inscrever() { StreamingSetores.CenaMudou -= AoMudar; StreamingSetores.CenaMudou += AoMudar; }

        /// <summary>Endereço de cena de setor com os objetos de verdade (perto; "Setor_" = pipeline antigo).</summary>
        public static bool EhPerto(string endereco) =>
            !string.IsNullOrEmpty(endereco) && (endereco.StartsWith("Perto_", System.StringComparison.Ordinal) || endereco.StartsWith("Setor_", System.StringComparison.Ordinal));

        /// <summary>Já chegou alguma cena de setor perto nesta carga (com cenas de setor o objeto pode estar fora do núcleo).</summary>
        public static bool ComSetores { get; private set; }

        /// <summary>
        /// Observa os objetos das cenas perto cujo nome começa por <paramref name="prefixo"/> (ordinal). Os que já estão carregados
        /// chegam na hora. <paramref name="dono"/> destruído = o observador sai sozinho (null = estático, fica até a próxima partida).
        /// </summary>
        public static void Observar(Object dono, string prefixo, System.Action<Transform> chegou, System.Action<Transform> saiu = null)
        {
            if (string.IsNullOrEmpty(prefixo)) return;
            var o = new Observador { dono = dono, temDono = dono != null, prefixo = prefixo, chegou = chegou, saiu = saiu };
            observadores.Add(o);
            if (!prefixos.Contains(prefixo))
            {
                prefixos.Add(prefixo);
                // cenas já varridas antes deste prefixo existir: procura só ele
                foreach (var kv in porCena)
                {
                    var s = SceneManager.GetSceneByName(kv.Key);
                    if (s.IsValid() && s.isLoaded) Varrer(s, kv.Value, prefixo);
                }
            }
            if (chegou == null) return;
            foreach (var l in porCena.Values)
                for (int i = 0; i < l.Count; i++)
                    if (l[i] != null && l[i].name.StartsWith(prefixo, System.StringComparison.Ordinal)) Chamar(o.chegou, l[i]);
        }

        /// <summary>Cena perto carregada e varrida (para quem procura por posição, não por nome: a biruta do Jogo).</summary>
        public static void AoCarregarCena(Object dono, System.Action<Scene> cena)
        {
            if (cena == null) return;
            observadores.Add(new Observador { dono = dono, temDono = dono != null, cena = cena });
            foreach (var k in porCena.Keys)
            {
                var s = SceneManager.GetSceneByName(k);
                if (s.IsValid() && s.isLoaded) try { cena(s); } catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>Objeto observado com este nome exato numa cena perto carregada (null = não chegou ou está no núcleo).</summary>
        public static Transform Achar(string nome)
        {
            foreach (var l in porCena.Values)
                for (int i = 0; i < l.Count; i++)
                    if (l[i] != null && l[i].name == nome) return l[i];
            return null;
        }

        /// <summary>Todos os objetos observados carregados cujo nome começa por <paramref name="prefixo"/>.</summary>
        public static void Todos(string prefixo, List<Transform> saida)
        {
            foreach (var l in porCena.Values)
                for (int i = 0; i < l.Count; i++)
                    if (l[i] != null && l[i].name.StartsWith(prefixo, System.StringComparison.Ordinal)) saida.Add(l[i]);
        }

        static void AoMudar(string endereco, bool entrou)
        {
            if (!EhPerto(endereco)) return;
            if (entrou)
            {
                ComSetores = true;
                if (naFila.Add(endereco)) fila.Enqueue(endereco);
                if (relogio == null)
                {
                    var go = new GameObject("ObjetosSetor");
                    Object.DontDestroyOnLoad(go);
                    relogio = go.AddComponent<ObjetosSetorRelogio>();
                }
                return;
            }
            naFila.Remove(endereco);
            if (!porCena.TryGetValue(endereco, out var l)) return;
            porCena.Remove(endereco);
            // a cena está saindo: o objeto ainda existe — quem fez algo nele desfaz agora
            for (int i = 0; i < l.Count; i++) if (l[i] != null) Avisar(l[i], false);
        }

        /// <summary>Varre as cenas que chegaram (chamado pelo <see cref="ObjetosSetorRelogio"/> a cada quadro).</summary>
        internal static void Processar()
        {
            int n = fila.Count, feitas = 0;
            for (int i = 0; i < n && feitas < CENAS_POR_QUADRO; i++)
            {
                var e = fila.Dequeue();
                if (!naFila.Contains(e)) continue;                                       // saiu antes de ser varrida
                if (!StreamingSetores.SetorAtivo(e)) { naFila.Remove(e); continue; }
                var s = SceneManager.GetSceneByName(e);
                if (!s.IsValid() || !s.isLoaded) { fila.Enqueue(e); continue; }          // ainda integrando: tenta no próximo quadro
                naFila.Remove(e); feitas++;
                var l = new List<Transform>();
                porCena[e] = l;
                if (prefixos.Count > 0) Varrer(s, l, null);
                for (int k = 0; k < l.Count; k++) if (l[k] != null) Avisar(l[k], true);
                for (int k = observadores.Count - 1; k >= 0; k--)
                {
                    var o = observadores[k];
                    if (o.Morto) { observadores.RemoveAt(k); continue; }
                    if (o.cena != null) try { o.cena(s); } catch (System.Exception ex) { Debug.LogException(ex); }
                }
            }
        }

        /// <summary>Junta em <paramref name="l"/> os objetos da cena com nome observado (só <paramref name="so"/>, se não for null).</summary>
        static void Varrer(Scene s, List<Transform> l, string so)
        {
            foreach (var r in s.GetRootGameObjects())
                foreach (var t in r.GetComponentsInChildren<Transform>(true))
                {
                    var nome = t.name;
                    if (so != null)
                    {
                        if (nome.StartsWith(so, System.StringComparison.Ordinal) && !l.Contains(t)) l.Add(t);
                        continue;
                    }
                    for (int p = 0; p < prefixos.Count; p++)
                        if (nome.StartsWith(prefixos[p], System.StringComparison.Ordinal)) { l.Add(t); break; }
                }
        }

        static void Avisar(Transform t, bool chegou)
        {
            var nome = t.name;
            for (int k = observadores.Count - 1; k >= 0; k--)
            {
                if (k >= observadores.Count) continue;
                var o = observadores[k];
                if (o.Morto) { observadores.RemoveAt(k); continue; }
                if (o.prefixo == null || !nome.StartsWith(o.prefixo, System.StringComparison.Ordinal)) continue;
                Chamar(chegou ? o.chegou : o.saiu, t);
            }
        }

        static void Chamar(System.Action<Transform> a, Transform t)
        {
            if (a == null) return;
            try { a(t); } catch (System.Exception e) { Debug.LogException(e); }
        }
    }
}
