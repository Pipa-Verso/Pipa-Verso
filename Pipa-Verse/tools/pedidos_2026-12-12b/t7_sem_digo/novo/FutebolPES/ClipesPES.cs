using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace PipaVerse.FutebolPES
{
    /// <summary>
    /// Clipes de futebol do PES 2013 refeitos no esqueleto Genies e APROVADOS pelo Eduardo no Blender (15/10/2026):
    /// Resources/FutebolPES/pose_pes_&lt;pasta&gt;[__&lt;ID&gt;].json (formato dos pose_*.json do PoseCalculadaGenies) +
    /// meta_pes_*.json (contatos, fases) + indice_futebol_pes.json. Cada clipe é achado pelo ID do PES (u16 0x0E do clipe,
    /// o mesmo que o código do jogo usa — relatorios/movimentos.md §9).
    /// O PES grava só o lado DIREITO; o esquerdo é o mesmo clipe espelhado (motion+0x14). O espelho é feito aqui uma vez por
    /// clipe: troca Left↔Right e reflete cada rotação no plano do corpo (q → (x, −y, −z, w)) e o quadril (x → −x).
    /// </summary>
    public sealed class ClipePES
    {
        public string nome, pasta, parte; public int id = -1, quadros, fps = 30, contato = -1; public bool principal, espelhado;
        public string[] ossos; public Quaternion[] rot; public Vector3[] quadril; public int nOssos;
        /// <summary>Trilha horizontal da raiz tirada do quadril (m, x direita, z frente; começa em 0) e a velocidade média dela (m/s).</summary>
        public Vector3[] raiz; public float velRaiz;
        /// <summary>Laço (1º quadro = último): base atenta, marcação, condução, goleiro em posição, proteger.</summary>
        public bool laco;
        public float Duracao => (quadros - 1) / (float)fps;
    }

    public static class ClipesPES
    {
        public const string PASTA = "FutebolPES/";
        static Dictionary<int, string> porId;                  // ID → nome do recurso (sem .json)
        static Dictionary<string, int> principalDaPasta;       // pasta → ID do clipe principal
        static readonly Dictionary<string, ClipePES> cache = new Dictionary<string, ClipePES>();
        public static int Total => porId?.Count ?? 0;
        public static string Relato = "";

        /// <summary>Clipes que são laço (o PES os repete enquanto o estado dura).</summary>
        static readonly HashSet<int> Lacos = new HashSet<int> { 0x019, 0x1A7, 0x73D, 0x774, 0x76D, 0x033, 0x3C3, 0x75F,
            0x360, 0x6A6, 0x35F, 0x1A5, 0x7F6, 0x401, 0x3DF, 0x002,
            // locomoção, parado neutro e bola na mão (referências 23..28)
            0x6AB, 0x165, 0x6C9, 0x6DE, 0x60F, 0x414, 0x6CB, 0x6A5, 0x042, 0x0C7, 0x6AD, 0x95D, 0x606, 0x505, 0x506, 0x5C5, 0x6F5, 0x77A, 0x1BF, 0x158 };

        // principal de cada pasta (INDICE.md de C:\tools\pes\referencia_animacoes, 15/10) — reserva se o índice não vier
        static readonly (string pasta, int id)[] Principais =
        {
            ("01_base_atenta", 0x019), ("02_marcacao_de_lado", 0x360), ("03_marcacao_de_costas", 0x7F6), ("04_pedir_a_bola", 0x185),
            ("05_conduzir_correndo", 0x73D), ("05b_conduzir_sprint", 0x774), ("06_dominio_rasteiro", 0x637), ("07_dominio_no_peito", 0x6BF),
            ("08_passe_curto", 0x790), ("09_lancamento", 0x00A), ("10_chute_forte", 0x0EE), ("11_chute_colocado", 0x295),
            ("12_cabeceio", 0x0B0), ("13_drible_de_corte", 0x84D), ("14_proteger_de_costas", 0x75F), ("15_bote", 0x41E),
            ("16_carrinho", 0x62C), ("17_goleiro_em_posicao", 0x1A7), ("18_goleiro_encaixe", 0x23E), ("19_goleiro_ponte", 0x6A2),
            ("20_goleiro_reposicao_mao", 0x5D1), ("21_comemorar_gol", 0xA39), ("22_lamentar", 0x8D3),
        };

        public static int Hex(string s)
        {
            if (string.IsNullOrEmpty(s)) return -1;
            s = s.Trim(); if (s.StartsWith("0x") || s.StartsWith("0X")) s = s.Substring(2);
            return int.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out int v) ? v : -1;
        }

        static void Indexar()
        {
            if (porId != null) return;
            porId = new Dictionary<int, string>(); principalDaPasta = new Dictionary<string, int>();
            var ta = Resources.Load<TextAsset>(PASTA + "indice_futebol_pes");
            if (ta != null)
            {
                var j = JObject.Parse(ta.text);
                foreach (var it in j["itens"] as JArray ?? new JArray())
                {
                    int id = Hex((string)it["clipe_id"]); string pose = (string)it["pose"]; if (id < 0 || string.IsNullOrEmpty(pose)) continue;
                    // o mesmo ID pode aparecer em duas pastas (0x1A5/0x35F/0x360/0x6A6: marcação e goleiro) — fica o 1º
                    if (!porId.ContainsKey(id)) porId[id] = PASTA + pose;
                    if (it["variante"] == null || it["variante"].Type == JTokenType.Null) principalDaPasta[(string)it["pasta"]] = id;
                }
            }
            else
            {
                foreach (var (pasta, id) in Principais)
                    if (Resources.Load<TextAsset>(PASTA + "pose_pes_" + pasta) != null) { porId[id] = PASTA + "pose_pes_" + pasta; principalDaPasta[pasta] = id; }
            }
            Relato = $"FutebolPES: {porId.Count} clipes no índice" + (ta == null ? " (sem indice_futebol_pes.json: só os principais)" : "");
            Debug.Log("[FutebolPES] " + Relato);
        }

        public static bool Tem(int id) { Indexar(); return porId.ContainsKey(id); }

        /// <summary>Clipe pelo ID do PES; espelho = pé/lado esquerdo. null se não existe.</summary>
        public static ClipePES Pegar(int id, bool espelho = false)
        {
            Indexar();
            if (!porId.TryGetValue(id, out var nome)) return null;
            string chave = nome + (espelho ? "#E" : "");
            if (cache.TryGetValue(chave, out var c)) return c;
            c = espelho ? Espelhar(Pegar(id, false)) : Carregar(nome, id);
            cache[chave] = c;
            return c;
        }

        [System.Serializable] class Dados { public string acao; public int fps; public int quadros; public string[] ossos; public float[] rot; public float[] quadril; }

        static ClipePES Carregar(string nome, int id)
        {
            var ta = Resources.Load<TextAsset>(nome); if (ta == null) return null;
            var d = JsonUtility.FromJson<Dados>(ta.text);
            var c = new ClipePES { nome = nome, id = id, quadros = d.quadros, fps = d.fps > 0 ? d.fps : 30, ossos = d.ossos, nOssos = d.ossos.Length, laco = Lacos.Contains(id) };
            c.rot = new Quaternion[d.quadros * c.nOssos];
            for (int i = 0; i < c.rot.Length; i++) c.rot[i] = new Quaternion(d.rot[4 * i], d.rot[4 * i + 1], d.rot[4 * i + 2], d.rot[4 * i + 3]);
            c.quadril = new Vector3[d.quadros];
            for (int i = 0; i < d.quadros; i++) c.quadril[i] = new Vector3(d.quadril[3 * i], d.quadril[3 * i + 1], d.quadril[3 * i + 2]);
            SepararRaiz(c);
            // meta: quadro e parte do contato (tabela 0x38 / evento 0x24 do clipe)
            var tm = Resources.Load<TextAsset>(nome.Replace("pose_pes_", "meta_pes_"));
            if (tm != null)
            {
                var m = JObject.Parse(tm.text);
                c.pasta = (string)m["pasta"]; c.principal = m["principal"] != null && (bool)m["principal"];
                foreach (var ct in m["contatos"] as JArray ?? new JArray())
                    if (ct["quadro"] != null && ct["quadro"].Type == JTokenType.Integer) { c.contato = (int)ct["quadro"]; c.parte = (string)ct["parte"]; break; }
            }
            return c;
        }

        /// <summary>
        /// Root motion: o exportador gravou no quadril o deslocamento do corpo do PES (velocidade intrínseca × tabela 0x36 — até 4,8 m
        /// num cabeceio). No jogo quem anda é o motor (MovimentoPES), então a trilha horizontal da RAIZ sai do quadril e fica guardada
        /// em c.raiz (m, referencial do clipe); o quadril fica só com o balanço da pelve em volta dela (≤ 0,16 m em todos os 112).
        /// Raiz = média móvel de ±4 quadros (circular nos laços; nos golpes a janela encolhe nas pontas).
        /// </summary>
        static void SepararRaiz(ClipePES c)
        {
            int n = c.quadros; c.raiz = new Vector3[n]; if (n == 0) return;
            int N = Mathf.Max(1, n - 1); var D = c.quadril[n - 1] - c.quadril[0];
            // laço: o ciclo continua (quadro j além do fim = quadro j−N + deslocamento do ciclo), então a média é circular
            Vector3 E(int j) { if (!c.laco) return c.quadril[j]; int k = Mathf.FloorToInt(j / (float)N); return c.quadril[j - k * N] + D * k; }
            for (int i = 0; i < n; i++)
            {
                int k = c.laco ? 4 : Mathf.Min(4, Mathf.Min(i, n - 1 - i));   // golpe: janela simétrica que encolhe nas pontas
                var r = Vector3.zero;
                for (int j = i - k; j <= i + k; j++) r += E(j);
                r /= 2 * k + 1; r.y = 0f; c.raiz[i] = r;
            }
            var o = c.raiz[0]; o.y = 0f;
            for (int i = 0; i < n; i++) { var h = c.quadril[i]; c.quadril[i] = new Vector3(h.x - c.raiz[i].x, h.y, h.z - c.raiz[i].z); c.raiz[i] -= o; }
            c.velRaiz = n > 1 ? new Vector2(c.raiz[n - 1].x, c.raiz[n - 1].z).magnitude / ((n - 1) / (float)c.fps) : 0f;
        }

        static string Lado(string n) => n.StartsWith("Left") ? "Right" + n.Substring(4) : n.StartsWith("Right") ? "Left" + n.Substring(5) : n;

        static ClipePES Espelhar(ClipePES o)
        {
            if (o == null) return null;
            var c = new ClipePES { nome = o.nome, id = o.id, quadros = o.quadros, fps = o.fps, contato = o.contato, pasta = o.pasta, principal = o.principal,
                                   laco = o.laco, ossos = o.ossos, nOssos = o.nOssos, espelhado = true };
            c.parte = o.parte == null ? null : o.parte.Replace(" D", " #").Replace(" E", " D").Replace(" #", " E");
            var par = new int[o.nOssos];
            for (int i = 0; i < o.nOssos; i++) { par[i] = System.Array.IndexOf(o.ossos, Lado(o.ossos[i])); if (par[i] < 0) par[i] = i; }
            c.rot = new Quaternion[o.rot.Length]; c.quadril = new Vector3[o.quadros]; c.raiz = new Vector3[o.quadros]; c.velRaiz = o.velRaiz;
            for (int f = 0; f < o.quadros; f++)
            {
                for (int i = 0; i < o.nOssos; i++)
                {
                    var q = o.rot[f * o.nOssos + par[i]];
                    c.rot[f * o.nOssos + i] = new Quaternion(q.x, -q.y, -q.z, q.w);
                }
                var h = o.quadril[f]; c.quadril[f] = new Vector3(-h.x, h.y, h.z); var r = o.raiz[f]; c.raiz[f] = new Vector3(-r.x, 0f, r.z);
            }
            return c;
        }
    }
}
