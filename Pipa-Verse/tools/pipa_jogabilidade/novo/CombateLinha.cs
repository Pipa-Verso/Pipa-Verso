using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Cruzamento de linhas ("corte", LineCombat.ts). Sem cerol: o atributo fictício "resistência" (lineStrength) é o que segura.
    /// 30/10/2026 (Eduardo: "as linhas precisam colidir, eu percebi que as linhas se cruzam e atravessam uma a outra, quando a linha
    /// passar por baixo de outra elas devem ficar engarranchadas uma na outra e se passar por cima de outra linha cortar igual já é
    /// hoje"): duas linhas nunca se atravessam. No encontro vale quem estava por cima (a altura das duas no ponto em que se cruzam,
    /// guardada do passo anterior, para um cruzamento rápido entre dois passos também contar): a de baixo fica engarranchada na de
    /// cima (<see cref="Pipa.Engatar"/>: dobra no nó e não passa), e só a de cima corta, com o desgaste de sempre.
    /// Todos os pares são medidos (antes, par em que nenhuma cortava a outra nem era medido), com uma caixa em volta de cada linha
    /// antes da conta fina.
    /// </summary>
    public class CombateLinha
    {
        const int AMOSTRAS = 14;
        const float DIST_CONTATO = 0.9f;
        /// <summary>Até esta distância (m) entre as linhas a altura relativa é guardada para saber quem estava por cima.</summary>
        const float DIST_LEMBRAR = 4f;
        /// <summary>Duas pipas da molecada engarranchadas se soltam sozinhas depois disto (s): elas recolhem e desenroscam.</summary>
        const float DESENROSCA_NPC = 12f;

        public struct Evento
        {
            public bool corte;
            public Pipa loser, winner;
            /// <summary>29/10/2026 (item 9): onde as linhas se cruzaram, na linha de quem ganhou (0 = mão, 1 = pipa): ali a cortada embola.</summary>
            public float fracaoVencedor;
        }

        /// <summary>Pipas em contato neste passo (para a HUD).</summary>
        public Pipa contatoA, contatoB;
        readonly HashSet<Pipa> contatos = new HashSet<Pipa>();
        public bool EmContato(Pipa k) => k != null && contatos.Contains(k);

        const int GROSSO = 5;
        readonly List<Evento> eventos = new List<Evento>();
        /// <summary>Por par: +1 = a primeira estava por cima no último passo em que estavam perto; −1 = a segunda.</summary>
        readonly Dictionary<(Pipa, Pipa), int> porCima = new Dictionary<(Pipa, Pipa), int>();
        readonly List<(Pipa, Pipa)> velhos = new List<(Pipa, Pipa)>();
        readonly HashSet<(Pipa, Pipa)> vistos = new HashSet<(Pipa, Pipa)>();
        Bounds[] caixas = new Bounds[0];
        // pontos de cada linha, calculados uma vez por passo (fino: 14; grosso: 5, para descartar o par antes da conta fina)
        Vector3[][] finos = new Vector3[0][], grossos = new Vector3[0][];
        int[] nFino = new int[0], nGrosso = new int[0];
        int passo;

        public List<Evento> Update(float dt, Pipa[] kites)
        {
            eventos.Clear();
            contatos.Clear();
            vistos.Clear();
            contatoA = contatoB = null;
            passo++;
            if (caixas.Length < kites.Length)
            {
                int n0 = finos.Length;
                System.Array.Resize(ref caixas, kites.Length); System.Array.Resize(ref finos, kites.Length); System.Array.Resize(ref grossos, kites.Length);
                System.Array.Resize(ref nFino, kites.Length); System.Array.Resize(ref nGrosso, kites.Length);
                for (int i = n0; i < kites.Length; i++) { finos[i] = new Vector3[AMOSTRAS]; grossos[i] = new Vector3[GROSSO]; }
            }
            for (int i = 0; i < kites.Length; i++)
            {
                var k = kites[i];
                nFino[i] = nGrosso[i] = 0;
                if (k == null || !k.Active) continue;
                nFino[i] = k.PontosLinha(finos[i]);
                nGrosso[i] = k.PontosLinha(grossos[i]);
                var c = new Bounds(k.Ancora, Vector3.zero);
                for (int p = 0; p < nGrosso[i]; p++) c.Encapsulate(grossos[i][p]);
                c.Expand(DIST_LEMBRAR * 2f + 2f);
                caixas[i] = c;
            }
            for (int i = 0; i < kites.Length; i++)
            {
                for (int j = i + 1; j < kites.Length; j++)
                {
                    var ka = kites[i];
                    var kb = kites[j];
                    if (ka == null || kb == null || !ka.Active || !kb.Active) continue;
                    // engarranchadas: seguem em contato até a de cima cortar, uma sair do ar ou a de baixo chegar no nó
                    if (kb.EngateEm == ka) { Engarranchadas(dt, ka, kb, kb.engateFracao); continue; }
                    if (ka.EngateEm == kb) { Engarranchadas(dt, kb, ka, ka.engateFracao); continue; }
                    if (!caixas[i].Intersects(caixas[j])) continue;
                    var par = (ka, kb);
                    // molecada com molecada (nenhuma é a do jogador): 1 passo em 3, alternando os pares
                    if (ka.leve && kb.leve && (i + j + passo) % 3 != 0) { if (porCima.ContainsKey(par)) vistos.Add(par); continue; }
                    if (MinDistancia(grossos[i], nGrosso[i], grossos[j], nGrosso[j], out _, out _, out _, out _) > DIST_LEMBRAR + 1.5f) { porCima.Remove(par); continue; }
                    float d = MinDistancia(finos[i], nFino[i], finos[j], nFino[j], out float fa, out float fb, out var pa, out var pb);
                    if (d > DIST_LEMBRAR) { porCima.Remove(par); continue; }
                    int agora = pa.y >= pb.y ? 1 : -1;
                    bool lembra = porCima.TryGetValue(par, out int antes);
                    // atravessou entre dois passos (a de cima ficou embaixo sem passar perto): conta como encontro, com quem estava por cima
                    bool atravessou = lembra && antes != agora && d < DIST_LEMBRAR * 0.75f;
                    if (d > DIST_CONTATO && !atravessou) { porCima[par] = agora; vistos.Add(par); continue; }
                    int cima = lembra ? antes : agora;
                    porCima[par] = cima; vistos.Add(par);
                    var top = cima > 0 ? ka : kb;
                    var baixo = cima > 0 ? kb : ka;
                    float fTop = cima > 0 ? fa : fb;
                    if (baixo.EngateEm == null) baixo.Engatar(top, fTop);
                    Engarranchadas(dt, top, baixo, fTop);
                }
            }
            // esquece os pares que se afastaram (a lista não cresce sem fim)
            velhos.Clear();
            foreach (var kv in porCima) if (!vistos.Contains(kv.Key)) velhos.Add(kv.Key);
            foreach (var p in velhos) porCima.Remove(p);
            foreach (var kite in kites)
                if (kite != null && kite.Active && !contatos.Contains(kite)) kite.lineWear = Mathf.Max(0f, kite.lineWear - dt * 0.15f);
            return eventos;
        }

        /// <summary>
        /// A linha de <paramref name="baixo"/> encostada por baixo na de <paramref name="top"/> (em <paramref name="fTop"/> da linha de
        /// cima): só a de cima corta, com o desgaste de sempre (serrando: puxada ou recolhendo, linha esticada).
        /// </summary>
        void Engarranchadas(float dt, Pipa top, Pipa baixo, float fTop)
        {
            contatos.Add(top); contatos.Add(baixo);
            top.emCorteT = baixo.emCorteT = 0.15f;
            contatoA = top; contatoB = baixo;
            // a molecada entre si (nenhuma das duas é a do jogador): desenroscam sozinhas
            if (baixo.EngateEm == top && top.leve && baixo.leve && baixo.engateT > DESENROSCA_NPC) { baixo.SoltarEngate(); return; }
            if (!(top.canCutLines && baixo.canBeCut)) { eventos.Add(new Evento { corte = false }); return; }
            if (baixo.canCutLines && top.canBeCut)
            {
                // as duas cortam: a de cima serra quanto mais rápido que a de baixo ela passa a linha (como antes, só que só ela ganha)
                float st = PodeSerrar(top) ? Mathf.Abs(top.lineRate) + (top.slack ? 0f : 1.5f) : 0f;
                float sb = PodeSerrar(baixo) ? Mathf.Abs(baixo.lineRate) + (baixo.slack ? 0f : 1.5f) : 0f;
                if (st > 0f) baixo.lineWear += dt * 0.3f * Mathf.Max(0.5f, st - sb) / baixo.lineStrength;
            }
            else if (PodeSerrar(top)) baixo.lineWear += Desgaste(top, baixo, dt);
            if (baixo.lineWear >= 1f)
            {
                baixo.Cortar();
                eventos.Add(new Evento { corte = true, loser = baixo, winner = top, fracaoVencedor = fTop });
            }
            else eventos.Add(new Evento { corte = false });
        }

        static bool PodeSerrar(Pipa p) =>
            !p.requiresActivePull || (!p.slack && p.lineRate < -0.5f);

        static float Desgaste(Pipa atacante, Pipa alvo, float dt)
        {
            float velocidade = Mathf.Max(0f, -atacante.lineRate - 0.5f);
            return dt * velocidade * 0.32f / Mathf.Max(0.1f, alvo.lineStrength);
        }

        /// <summary>Menor distância entre as duas linhas; <paramref name="fa"/>/<paramref name="fb"/> = onde (0 = mão, 1 = pipa) em cada uma.</summary>
        static float MinDistancia(Vector3[] a, int na, Vector3[] b, int nb, out float fa, out float fb, out Vector3 pa, out Vector3 pb)
        {
            float best = float.PositiveInfinity;
            fa = fb = 0.5f; pa = pb = default;
            for (int i = 0; i + 1 < na; i++)
                for (int j = 0; j + 1 < nb; j++)
                {
                    ObstaculosPipa.PontosMaisPerto(a[i], a[i + 1], b[j], b[j + 1], out var p, out var q, out float s);
                    float d = Vector3.Distance(p, q);
                    if (d >= best) continue;
                    best = d; pa = p; pb = q;
                    float lb = (b[j + 1] - b[j]).sqrMagnitude;
                    float t = lb > 1e-8f ? Mathf.Clamp01(Vector3.Dot(q - b[j], b[j + 1] - b[j]) / lb) : 0f;
                    fa = (i + s) / Mathf.Max(1, na - 1); fb = (j + t) / Mathf.Max(1, nb - 1);
                }
            return best;
        }
    }
}
