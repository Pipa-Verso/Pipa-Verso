using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// 26/11/2026 (T04, Eduardo: "Tira todas as sombras do jogo e deixe apenas sombra dos prédios e casas, o resto não precisa ter
    /// sombra nenhuma."): só prédio e casa projetam sombra; todo o resto (gente, jogador, bichos, carros, árvores, postes, fios, chão,
    /// placas, objetos de rua, pipas, objetos na mão) fica com <see cref="ShadowCastingMode.Off"/> e nunca volta para On.
    ///
    /// Critério (<see cref="EhConstrucao(Transform)"/>), verificável no PRÓPRIO objeto e nos pais da hierarquia atual — vale igual na
    /// ReeloCity e nas cenas de setor (a divisão move a subárvore a partir do modelo do prédio/casa e perde só as pastas de cima):
    ///  1. o próprio nome casa <see cref="NAO"/> (fio, ramal, poste, lâmpada, árvore, vaso, banco...) -> não é construção;
    ///  2. sobe do próprio objeto para os pais; um pai "Interior*" para a subida (móveis das salas fechadas não são a casa);
    ///  3. algum nome casa <see cref="SIM"/> (Casa_G39_*, CasaNova_*, CasaFavela_LN_*, Predio_*, LP_Predio_Q*, LP_T31_*, Torre_T*,
    ///     PF_Shop_*, FrentePedra_G*, Guarnicao_G*...) -> prédio/casa: a sombra fica como está hoje (incluindo a regra antiga de
    ///     objetos pequenos / LOD >= 1 da Média e da Baixa no JogoDemo e no StreamingSetores).
    /// Espelho em Python (mesmas expressões) e censo nos nomes reais: tools/pedidos_2026-11-26/t04_t13_t14_efeitos/sombra_regra.py.
    ///
    /// Varredura (este componente, criado sozinho na partida, fora das cenas): cada cena que carrega (ReeloCity e as cenas de setor)
    /// é varrida uma vez em fatias de ~2 ms; e, a cada <see cref="INTERVALO_S"/> s, o que nasce depois da carga (raízes que não são da
    /// cidade nem de setor: gente, bichos, carros, pipas, efeitos, objetos do jogador) também, em fatias. Por quadro, só uma conferência do relógio.
    /// </summary>
    public class SombraConstrucao : MonoBehaviour
    {
        const RegexOptions OPC = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        /// <summary>Nome de prédio/casa (qualquer nome da cadeia próprio -> pais).</summary>
        public static readonly Regex SIM = new Regex(
            @"casa|predio|prédio|pr_dio|torre|edificio|edifício|sobrado|mans[aã]o|build|apartament|residenc|tower|fachada|pf_shop" +
            @"|^lp_|frentepedra_g|guarnicao_g|galp[aã]o|pavilh[aã]o|^hall_(corpo|ala|porta)|^terraco_", OPC);
        /// <summary>Peça que nunca é a construção, mesmo pendurada nela (só o PRÓPRIO nome).</summary>
        public static readonly Regex NAO = new Regex(
            @"ramal|(^|_)fios?($|_|\.|\d)|poste|cabo_|l[aâ]mpada|luzled|^luz_|[aá]rvore|palmeira|planta|vaso|borboleta|banco|lixeira" +
            @"|varal|rabiola|fita|camiseta|eletroduto", OPC);
        static readonly Regex INTERIOR = new Regex(@"^interior", OPC);
        /// <summary>Raízes da cidade (as mesmas do pipeline dos setores): varridas na carga da cena, não na ronda periódica.</summary>
        static readonly HashSet<string> RAIZES_CIDADE = new HashSet<string> { "ReeloCityBairros", "ModelosCenario", "Interiores" };
        /// <summary>Intervalo da ronda do que nasce depois da carga (s reais).</summary>
        public const float INTERVALO_S = 2f;
        const float FATIA_S = 0.002f;

        static readonly Dictionary<int, bool> cache = new Dictionary<int, bool>();
        static SombraConstrucao inst;
        readonly Queue<Scene> cenas = new Queue<Scene>();
        readonly List<GameObject> raizes = new List<GameObject>();
        readonly List<Renderer> rs = new List<Renderer>();
        float t0;
        /// <summary>Quantos Renderers esta regra já desligou (para medir).</summary>
        public static int Desligados { get; private set; }

        /// <summary>Prédio ou casa pelo nome do próprio objeto e dos pais (ver o resumo da classe).</summary>
        public static bool EhConstrucao(Transform t)
        {
            if (t == null || NAO.IsMatch(t.name)) return false;
            for (var p = t; p != null; p = p.parent)
            {
                var n = p.name;
                if (INTERIOR.IsMatch(n)) return false;
                if (SIM.IsMatch(n)) return true;
            }
            return false;
        }

        /// <summary><see cref="EhConstrucao(Transform)"/> com memória por Renderer.</summary>
        public static bool EhConstrucao(Renderer r)
        {
            if (r == null) return false;
            int id = r.GetInstanceID();
            if (cache.TryGetValue(id, out bool s)) return s;
            if (cache.Count > 300000) cache.Clear();
            s = EhConstrucao(r.transform); cache[id] = s;
            return s;
        }

        /// <summary>Desliga a sombra do Renderer se ele não é prédio/casa. true = desligou agora.</summary>
        public static bool Desligar(Renderer r)
        {
            if (r == null || r.shadowCastingMode == ShadowCastingMode.Off || EhConstrucao(r)) return false;
            r.shadowCastingMode = ShadowCastingMode.Off; Desligados++;
            return true;
        }

        /// <summary>Desliga a sombra de tudo que não é prédio/casa debaixo de <paramref name="raiz"/> (inclusive inativos), já.</summary>
        public static void DesligarEmTudo(GameObject raiz)
        {
            if (raiz == null) return;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) Desligar(r);
        }

        /// <summary>i06 (29/11/2026): sem sombra no jogo, a varredura periódica não sobe (só gastava CPU). EhConstrucao continua.</summary>
        public static bool VarreduraLigada = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Subir()
        {
            if (inst != null || !VarreduraLigada) return;
            var go = new GameObject("SombraConstrucao_T04") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            inst = go.AddComponent<SombraConstrucao>();
        }

        void Awake()
        {
            SceneManager.sceneLoaded += CenaChegou;
            for (int i = 0; i < SceneManager.sceneCount; i++) cenas.Enqueue(SceneManager.GetSceneAt(i));
        }

        void OnDestroy() { SceneManager.sceneLoaded -= CenaChegou; if (inst == this) inst = null; }

        void CenaChegou(Scene s, LoadSceneMode modo) => cenas.Enqueue(s);

        void Start() => StartCoroutine(Rondas());

        static bool CenaDeSetor(Scene s) => s.name.StartsWith("Perto_") || s.name.StartsWith("Medio_") || s.name.StartsWith("Longe_");

        IEnumerator Rondas()
        {
            float proxima = 0f;
            while (true)
            {
                t0 = Time.realtimeSinceStartup;
                // 1) cenas que chegaram: tudo, uma vez
                while (cenas.Count > 0)
                {
                    var s = cenas.Dequeue();
                    if (!s.IsValid() || !s.isLoaded) continue;
                    raizes.Clear(); s.GetRootGameObjects(raizes);
                    for (int i = 0; i < raizes.Count; i++)
                    {
                        var e = Varrer(raizes[i]); while (e.MoveNext()) yield return null;
                    }
                }
                // 2) ronda do que nasce depois da carga (fora das raízes da cidade e das cenas de setor)
                if (Time.realtimeSinceStartup >= proxima)
                {
                    proxima = Time.realtimeSinceStartup + INTERVALO_S;
                    for (int c = -1; c < SceneManager.sceneCount; c++)
                    {
                        var s = c < 0 ? gameObject.scene : SceneManager.GetSceneAt(c);   // -1 = DontDestroyOnLoad
                        if (!s.IsValid() || !s.isLoaded || CenaDeSetor(s)) continue;
                        raizes.Clear(); s.GetRootGameObjects(raizes);
                        for (int i = 0; i < raizes.Count; i++)
                        {
                            if (raizes[i] == null || RAIZES_CIDADE.Contains(raizes[i].name)) continue;
                            var e = Varrer(raizes[i]); while (e.MoveNext()) yield return null;
                        }
                    }
                }
                yield return null;
            }
        }

        /// <summary>Uma raiz em fatias: cada MoveNext que devolve true = passar o quadro.</summary>
        IEnumerator Varrer(GameObject raiz)
        {
            if (raiz == null) yield break;
            raiz.GetComponentsInChildren(true, rs);
            for (int k = 0; k < rs.Count; k++)
            {
                if ((k & 63) == 0 && Time.realtimeSinceStartup - t0 > FATIA_S) { yield return null; t0 = Time.realtimeSinceStartup; }
                Desligar(rs[k]);
            }
            rs.Clear();
        }
    }
}
