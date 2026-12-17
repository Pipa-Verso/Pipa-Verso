using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// A cidade de noite (09/10/2026, Eduardo: "quando escurecer, a rua quase vazia de carros e NPCs humanoides e mais
    /// animais, domésticos e da floresta, em toda região"). Segue <see cref="CicloDiaNoite.Noite"/>:
    /// - carros: vão saindo de circulação até sobrar ~12 % do trânsito e voltam de manhã — sempre fora da vista da câmera
    ///   (nada some nem aparece na frente do jogador);
    /// - moradores: a agenda manda quase todos para casa (AgendaNpc);
    /// - animais: cães e gatos a mais pelas ruas da cidade toda, que nascem e somem também fora da vista.
    /// Bichos da floresta: ficam no FaunaMata (só o gambá vem para a cidade, e só à noite).
    /// 28/10/2026 (T28): cães e gatos A MAIS seguem a curva de cada um pela hora (HorarioAnimais), não mais o "Noite" único —
    /// cães soltos têm picos no amanhecer e no anoitecer e menos na madrugada; gatos picos ~21h e ~5h. Carros: sem mudança.
    /// </summary>
    public class NoiteCidade : MonoBehaviour
    {
        const float FRACAO_CARROS_NOITE = 0.12f;
        const int CAES_NOITE = 22, GATOS_NOITE = 18;
        const float LONGE_DA_VISTA = 45f;

        static readonly AnimaisCidade.Raca[] RACAS =
        {
            new AnimaisCidade.Raca { nome = "cur",            escMin = 1.00f, escMax = 1.20f, vAndar = 0.11f, vTrote = 0.37f,  vCorrer = 0.38f },
            new AnimaisCidade.Raca { nome = "germanshepherd", escMin = 0.92f, escMax = 1.05f, vAndar = 0.37f, vTrote = 0.735f, vCorrer = 0.96f },
            new AnimaisCidade.Raca { nome = "pug",            escMin = 0.92f, escMax = 1.05f, vAndar = 0.16f, vTrote = 0.46f,  vCorrer = 0.77f },
            new AnimaisCidade.Raca { nome = "chihuahua",      escMin = 0.95f, escMax = 1.10f, vAndar = 0.13f, vTrote = 0.34f,  vCorrer = 0.38f },
            new AnimaisCidade.Raca { nome = "corgi",          escMin = 0.95f, escMax = 1.05f, vAndar = 0.17f, vTrote = 0.49f,  vCorrer = 0.84f },
        };
        static readonly string[] CORES_GATO = { "Branco", "Laranjado", "Preto", "Siames" };

        readonly List<GameObject> caes = new List<GameObject>(), gatos = new List<GameObject>();
        readonly System.Random rnd = new System.Random(2109);
        Transform raiz;
        float proximo;
        public static int CarrosNaRua, BichosDaNoite;                      // para teste

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("NoiteCidade.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("NoiteCidade").AddComponent<NoiteCidade>();
        }

        void Start() { raiz = new GameObject("BichosDaNoite").transform; }

        void Update()
        {
            if (Time.time < proximo) return;
            proximo = Time.time + 0.5f;
            var cam = Camera.main;
            if (cam == null) return;
            float noite = CicloDiaNoite.Noite;
            // GTA4 (TRA-06): o ReguladorTransito cuida dos carros por bairro e hora (com a mesma regra da rua vazia à noite)
            if (GTA4.DiretorPopulacao.Instancia == null || !GTA4.DiretorPopulacao.Instancia.regularTransito) Carros(cam, noite);
            Bichos(cam, noite);
        }

        /// <summary>Fora da vista: atrás da câmera, fora do quadro ou longe — e não colado no jogador.</summary>
        static bool Escondido(Camera cam, Vector3 p)
        {
            var d = p - cam.transform.position;
            if (d.sqrMagnitude < 25f * 25f) return false;
            if (d.sqrMagnitude > LONGE_DA_VISTA * LONGE_DA_VISTA * 4f) return true;
            var v = cam.WorldToViewportPoint(p);
            return v.z < 0f || v.x < -0.15f || v.x > 1.15f || v.y < -0.2f || v.y > 1.2f || d.sqrMagnitude > LONGE_DA_VISTA * LONGE_DA_VISTA * 1.8f;
        }

        // ------------------------------------------------ carros

        void Carros(Camera cam, float noite)
        {
            var t = TrafegoCidade.Instancia;
            if (t == null) return;
            var ms = t.Motoristas;
            int total = 0, ativos = 0;
            foreach (var m in ms) { if (m == null) continue; total++; if (m.gameObject.activeSelf) ativos++; }
            int alvo = Mathf.RoundToInt(total * Mathf.Lerp(1f, FRACAO_CARROS_NOITE, noite));
            // até 6 por vez, para a rua ir esvaziando/enchendo aos poucos
            for (int i = 0, mexidos = 0; i < ms.Count && mexidos < 6 && ativos != alvo; i++)
            {
                var m = ms[(i + Time.frameCount) % ms.Count];
                if (m == null || !Escondido(cam, m.pos)) continue;
                if (ativos > alvo && m.gameObject.activeSelf) { m.gameObject.SetActive(false); ativos--; mexidos++; }
                else if (ativos < alvo && !m.gameObject.activeSelf) { m.gameObject.SetActive(true); ativos++; mexidos++; }
            }
            CarrosNaRua = ativos;
        }

        // ------------------------------------------------ cães e gatos da noite

        void Bichos(Camera cam, float noite)
        {
            var pontos = AnimaisCidade.pontosRua;
            if (pontos.Count < 10) return;
            float hora = CicloDiaNoite.Hora;
            int alvoCaes = HorarioAnimais.Quantos(HorarioAnimais.Bicho.CaoNoite, hora, CAES_NOITE);
            int alvoGatos = HorarioAnimais.Quantos(HorarioAnimais.Bicho.GatoNoite, hora, GATOS_NOITE);
            Ajustar(caes, alvoCaes, cam, pontos, true);
            Ajustar(gatos, alvoGatos, cam, pontos, false);
            BichosDaNoite = caes.Count + gatos.Count;
        }

        void Ajustar(List<GameObject> lista, int alvo, Camera cam, List<Vector3> pontos, bool cao)
        {
            lista.RemoveAll(g => g == null);
            if (lista.Count > alvo)
            {
                for (int i = lista.Count - 1; i >= 0 && lista.Count > alvo; i--)
                    if (Escondido(cam, lista[i].transform.position)) { Destroy(lista[i]); lista.RemoveAt(i); }
                return;
            }
            for (int tentativa = 0; tentativa < 8 && lista.Count < alvo; tentativa++)
            {
                var p = pontos[rnd.Next(pontos.Count)];
                if (!Escondido(cam, p)) continue;
                var go = cao ? NovoCao(p) : NovoGato(p);
                if (go != null) lista.Add(go);
            }
        }

        GameObject NovoCao(Vector3 p)
        {
            var r = RACAS[rnd.Next(RACAS.Length)];
            var pf = Resources.Load<GameObject>("Animais/Caes/" + r.nome);
            if (pf == null) return null;
            var go = new GameObject("CaoNoite_" + r.nome);
            go.transform.SetParent(raiz);
            go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0));
            var visual = Instantiate(pf, go.transform); visual.name = "visual";
            float esc = Mathf.Lerp(r.escMin, r.escMax, (float)rnd.NextDouble());
            go.transform.localScale = Vector3.one * esc;
            go.AddComponent<CaoDeRua>().Configurar(r, esc, visual.GetComponent<Animator>());
            return go;
        }

        GameObject NovoGato(Vector3 p)
        {
            var pf = Resources.Load<GameObject>("Animais/Gatos/Gato_" + CORES_GATO[rnd.Next(CORES_GATO.Length)]);
            if (pf == null) return null;
            var go = Instantiate(pf, p, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0), raiz);
            go.name = "GatoNoite";
            go.AddComponent<Gato>().Configurar(p, rnd.Next());
            return go;
        }
    }
}
