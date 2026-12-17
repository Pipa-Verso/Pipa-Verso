using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// 09/12/2026 (Eduardo: "os NPCs que empinam pipa na vila movimentem mais suas pipas, elas estão muito paradas no ar ... quero que eles
    /// parecem jogadores reais jogando ... ficar tentando cortar a pipa um do outro" / Praça do Vento: "disputa de reelos entre dois e três
    /// NPCs, quero que quando eu chegue perto e solte a minha pipa eles venham pra cima, tentem cortar a minha linha ... tomar decisões por
    /// si próprios"). O cérebro de uma criança que empina: decide o que fazer e diz ao <see cref="Rival"/> para onde a pipa vai
    /// (<see cref="Rival.alvoCerebro"/>) e quem ela caça (<see cref="Rival.cacaCerebro"/>). O Rival continua cuidando da linha, do bico, do
    /// fio e da animação.
    ///
    /// Antes: a pipa ficava num lugar fixo do céu com um vaivém de seno de 3,5 m (todas iguais, pela onda do vento) e uma embicada de 3 m.
    /// Agora cada criança tem personalidade fixa pelo nome (agressividade, habilidade, reação, gosto por manobra) e escolhe a cada fim de
    /// manobra a próxima, como um jogador:
    ///  • Varrida: corre de um lado para o outro do lugar dela (até <see cref="VARRIDA_MAX"/> m, limitado pelo vizinho mais perto);
    ///  • Embicada: mergulha <see cref="EMBICADA_MIN"/>–<see cref="EMBICADA_MAX"/> m depressa e sobe de volta devagar (nunca abaixo de
    ///    <see cref="ALTURA_MIN_MAO"/> m acima da mão);
    ///  • Giro (cabeçada): um círculo de <see cref="GIRO_RAIO"/> m no plano do céu, com o bico acompanhando (a pipa roda de verdade);
    ///  • Subida: sobe <see cref="SUBIDA"/> m e volta;
    ///  • Segurar: parada 1–3 s com puxadinhas (como antes).
    /// O tempo de cada manobra sai da conta: comprimento do trajeto ÷ velocidade da manobra (5–8,5 m/s pela habilidade; a assistência do
    /// Rival vai a <see cref="ASSIST"/> m/s, então a pipa acompanha). Toda manobra é conferida antes contra poste/fio/prédio
    /// (<see cref="ObstaculosPipa.Toca"/> da mão até 4 pontos do trajeto); se tocar, troca por outra menor ou segura.
    ///
    /// Combate (<see cref="Coordenar"/>, a cada <see cref="DECIDIR_CADA"/> s por turma):
    ///  • a vontade de brigar sobe com o tempo (agressividade ÷ <see cref="VONTADE_T"/> por s); cheia, a criança desafia a pipa vizinha mais
    ///    perto (até <see cref="DUELO_RAIO"/> m entre as pipas) — no máximo 2 atacando a mesma pipa (disputa de 2 ou 3);
    ///  • a atacada reage depois do tempo de reação dela: contra-ataca (chance = agressividade) ou foge dando linha;
    ///  • a pipa do jogador no ar (acima do mínimo de linha do corte) ao alcance (até <see cref="JOGADOR_RAIO"/> m da mão, dentro da linha
    ///    dela) atrai até <see cref="JogadorMax"/> crianças da turma (as mais perto e com mais vontade);
    ///  • o ataque é um relo de verdade: posiciona do lado dela e por cima da linha do alvo, cruza para o outro lado passando sobre a linha
    ///    (a linha dela cai sobre a do alvo), e com as linhas cruzadas segura e serra (o Rival puxa no ritmo dela). Passou sem pegar, volta
    ///    pelo outro lado. Desiste em <see cref="ATAQUE_MAX"/> s ou se o alvo sai do alcance.
    /// </summary>
    public class CerebroEmpinador
    {
        /// <summary>Chave geral (teste antes/depois no mesmo Play): falso = como antes (lugar fixo + vaivém).</summary>
        public static bool Ligado = true;

        // ---- manobras (m, s, m/s)
        public const float VARRIDA_MAX = 12f, VARRIDA_MIN = 4f, EMBICADA_MIN = 6f, EMBICADA_MAX = 12f, GIRO_RAIO = 4f, SUBIDA = 6f;
        public const float ALTURA_MIN_MAO = 12f, VEL_MIN = 5f, VEL_MAX = 8.5f, ASSIST = 11f, FIRMEZA = 22f, FOLGA_VIZINHO = 0.45f;
        // ---- combate
        public const float DECIDIR_CADA = 0.5f, VONTADE_T = 35f, DUELO_RAIO = 38f, JOGADOR_RAIO = 75f, ATAQUE_MAX = 40f, FUGA_S = 4f;
        public const float POSICIONA_LADO = 7f, POSICIONA_CIMA = 4f, CRUZA_LADO = 7f, CRUZA_BAIXO = 2f, RECUO_LINHA = 3f, CHEGOU = 3f;
        /// <summary>Quantas crianças da turma vão para cima da pipa do jogador ao mesmo tempo (0 = Praça do Vento, 1 = Pracinha da Vila).</summary>
        public static int JogadorMax(int grupo) => grupo == 0 ? 3 : 2;
        /// <summary>Disputas entre crianças ao mesmo tempo numa turma (à vista do jogador).</summary>
        public static int DuelosMax(int quantos) => Mathf.Max(3, quantos / 3);
        /// <summary>10/12/2026 (Eduardo: "eles só atacam o jogador"): vontade mínima para começar um relo — a mesma contra a pipa do
        /// jogador e contra a de outra criança (antes: 0,25 contra o jogador e 1,0 contra criança, e o jogador vinha sempre primeiro).</summary>
        public const float VONTADE_ATACA = 0.4f;
        /// <summary>10/12/2026: com a pipa do jogador e a de outra criança ao alcance, a chance de escolher a do jogador.</summary>
        public const float CHANCE_JOGADOR = 0.5f;

        public enum Modo { Empinando, Atacando, Fugindo }
        public enum Manobra { Segurar, Varrida, Embicada, Giro, Subida }

        public readonly string nome;
        public readonly int grupo;
        /// <summary>Personalidade fixa pelo nome (0–1): quer brigar; acerta o relo e manobra rápido; demora a reagir (s); gosta de manobrar.</summary>
        public readonly float agressividade, habilidade, reacao, manobreiro;
        uint sem;

        public Modo modo { get; private set; }
        public Manobra manobra { get; private set; }
        /// <summary>A pipa que ela está caçando (null = nenhuma).</summary>
        public Pipa alvo { get; private set; }
        public float vontade;
        // manobra: deslocamento (lado, cima) em m em relação ao lugar dela no céu
        Vector2 off, offIni, offFim; float tM, durM; int ladoVarrida = 1; float giroSentido = 1f;
        // ataque
        int faseAtaque; float tAtaque, tFase, semContato, reageEm = -1f; Pipa atacante; int ladoAtaque;
        readonly Vector3[] pts = new Vector3[3];
        /// <summary>Medição: manobras feitas por tipo, ataques começados (a criança / ao jogador), contra-ataques, fugas.</summary>
        public int[] Feitas = new int[5]; public int Ataques, AtaquesJogador, Contras, Fugas, Rejeitadas;

        /// <summary>Todos os cérebros (para o par em disputa no combate e para a medição).</summary>
        public static readonly Dictionary<Pipa, CerebroEmpinador> PorPipa = new Dictionary<Pipa, CerebroEmpinador>();

        public CerebroEmpinador(string nome, int grupo, Pipa kite)
        {
            this.nome = nome; this.grupo = grupo;
            uint h = 2166136261u; if (nome != null) foreach (char ch in nome) h = (h ^ ch) * 16777619u;
            sem = h | 1u;
            agressividade = 0.35f + 0.65f * Rnd();
            habilidade = Rnd();
            reacao = Mathf.Lerp(0.35f, 1.2f, Rnd());
            manobreiro = 0.4f + 0.6f * Rnd();
            vontade = Rnd();                       // nem todos com vontade cheia na mesma hora
            ladoVarrida = Rnd() < 0.5f ? 1 : -1; giroSentido = Rnd() < 0.5f ? 1f : -1f;
            if (kite != null) PorPipa[kite] = this;
        }

        /// <summary>Sequência própria (xorshift, semente pelo nome): mesmo nome = mesmas escolhas na mesma situação.</summary>
        float Rnd() { sem ^= sem << 13; sem ^= sem >> 17; sem ^= sem << 5; return (sem & 0xFFFFFF) / 16777216f; }

        float VelManobra => Mathf.Lerp(VEL_MIN, VEL_MAX, habilidade);

        /// <summary>As duas pipas estão numa disputa (uma caça a outra): o combate deixa cruzar fora do limite de cruzamentos entre crianças.</summary>
        public static bool EmDisputa(Pipa a, Pipa b)
        {
            if (!Ligado || a == null || b == null) return false;
            return (PorPipa.TryGetValue(a, out var ca) && ca.alvo == b && ca.modo == Modo.Atacando)
                || (PorPipa.TryGetValue(b, out var cb) && cb.alvo == a && cb.modo == Modo.Atacando);
        }

        // ================================================================ passo de cada criança
        /// <summary>Um passo (antes do <see cref="Rival.Update"/>): escolhe/segue a manobra ou o ataque e põe o alvo no Rival.
        /// <paramref name="vizinhos"/> = pipas da mesma turma (para o tamanho da varrida).</summary>
        public void Passo(float dt, Rival bot, Vento vento, List<Pipa> vizinhos)
        {
            var k = bot.kite;
            if (!Ligado || k.state != EstadoPipa.Voando || bot.Desenroscando || bot.esperarCeu || !CombateLinha.LinhaAcima(k) && modo == Modo.Empinando && k.lineLength < 15f)
            {
                Soltar(bot);
                if (!Ligado || k.state != EstadoPipa.Voando) { modo = Modo.Empinando; alvo = null; }
                else if (modo == Modo.Atacando) PararAtaque();   // 10/12/2026: parada (desenroscando/esperando o céu) não fica "atacando" para sempre
                return;
            }
            vontade = Mathf.Min(1.5f, vontade + agressividade / VONTADE_T * dt);
            var W = vento.DirecaoBase(); W.y = 0f; W.Normalize();
            var L = Tri.Cruz(Vector3.up, W).normalized;
            var hand = bot.hand;
            var casa = bot.LugarCeu(W);

            // reação a quem veio para cima dela
            if (atacante != null && reageEm >= 0f) { reageEm -= dt; if (reageEm < 0f) Reagir(bot, casa); }

            if (modo == Modo.Atacando)
            {
                if (PassoAtaque(dt, bot, hand)) return;
                PararAtaque();
            }
            if (modo == Modo.Fugindo)
            {
                tFase += dt;
                var de = atacante != null && atacante.Active ? atacante.position : k.position - W;
                var fora = k.position - de; fora.y = 0f; fora = fora.sqrMagnitude > 1e-3f ? fora.normalized : L;
                var p = casa + fora * 8f + Vector3.up * 6f;
                bot.alvoCerebro = Seguro(p, hand, casa); bot.cacaCerebro = null; bot.firmezaCerebro = FIRMEZA; bot.linhaCerebro = 1; bot.bicoNaVelocidade = true;
                if (tFase >= FUGA_S) { modo = Modo.Empinando; atacante = null; NovaManobra(bot, hand, casa, W, L, vizinhos); }
                return;
            }

            // empinando: segue a manobra; acabou, escolhe a próxima
            tM += dt;
            if (tM >= durM) NovaManobra(bot, hand, casa, W, L, vizinhos);
            off = Trajeto(manobra, Mathf.Clamp01(tM / Mathf.Max(0.01f, durM)), offIni, offFim, GIRO_RAIO * giroSentido);
            bot.alvoCerebro = casa + L * off.x + Vector3.up * off.y;
            bot.cacaCerebro = null;
            bot.firmezaCerebro = FIRMEZA;
            bot.linhaCerebro = 0;
            bot.bicoNaVelocidade = manobra != Manobra.Segurar;
        }

        void Soltar(Rival bot) { bot.alvoCerebro = null; bot.cacaCerebro = null; bot.firmezaCerebro = -1f; bot.linhaCerebro = 0; bot.bicoNaVelocidade = false; }

        /// <summary>Posição (lado, cima) da manobra em u ∈ [0,1] (conta exata, sem sorteio): varrida e subida em S (smoothstep); embicada
        /// desce no 1º terço (rápido) e sobe nos 2/3 restantes; giro = círculo de raio r começando e terminando no ponto inicial.</summary>
        public static Vector2 Trajeto(Manobra m, float u, Vector2 ini, Vector2 fim, float r)
        {
            switch (m)
            {
                case Manobra.Varrida: return Vector2.Lerp(ini, fim, u * u * (3f - 2f * u));
                case Manobra.Subida:
                case Manobra.Embicada:
                {
                    // fim = ponto mais longe (fundo da embicada / topo da subida); volta para ini
                    float a = m == Manobra.Embicada ? 1f / 3f : 0.5f;
                    float s = u < a ? Suave(u / a) : 1f - Suave((u - a) / (1f - a));
                    return Vector2.Lerp(ini, fim, s);
                }
                case Manobra.Giro:
                {
                    float ang = u * 2f * Mathf.PI;
                    // centro acima do ponto inicial (a pipa sobe, vira e desce): (sen, 1 − cos) × r
                    return ini + new Vector2(Mathf.Sin(ang) * r, (1f - Mathf.Cos(ang)) * Mathf.Abs(r));
                }
                default: return ini;
            }
        }
        static float Suave(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// <summary>Escolhe a próxima manobra (pesos pela personalidade, sem repetir a anterior), o tamanho (pelo vizinho e pela altura) e a
        /// duração (trajeto ÷ velocidade). Confere poste/fio/prédio da mão até o trajeto; se tocar, tenta a próxima mais segura.</summary>
        void NovaManobra(Rival bot, Vector3 hand, Vector3 casa, Vector3 W, Vector3 L, List<Pipa> vizinhos)
        {
            offIni = off; tM = 0f;
            // espaço livre para cada lado: metade (FOLGA_VIZINHO) da distância lateral até a pipa vizinha mais perto daquele lado
            float livreE = VARRIDA_MAX / FOLGA_VIZINHO, livreD = livreE;
            if (vizinhos != null)
                foreach (var v in vizinhos)
                {
                    if (v == null || v == bot.kite || !v.Active) continue;
                    var d = v.position - casa; if (Mathf.Abs(d.y) > 14f || Mathf.Abs(Vector3.Dot(d, W)) > 20f) continue;
                    float x = Vector3.Dot(d, L);
                    if (x > 0f) livreD = Mathf.Min(livreD, x); else livreE = Mathf.Min(livreE, -x);
                }
            float maxD = Mathf.Min(VARRIDA_MAX, livreD * FOLGA_VIZINHO), maxE = Mathf.Min(VARRIDA_MAX, livreE * FOLGA_VIZINHO);
            float alturaMao = casa.y - hand.y;
            float fundoMax = Mathf.Max(0f, alturaMao + offIni.y - ALTURA_MIN_MAO);
            float v0 = VelManobra;
            var ordem = Sortear();
            foreach (var m in ordem)
            {
                Vector2 fim = offIni; float comp;
                switch (m)
                {
                    case Manobra.Varrida:
                    {
                        float lim = ladoVarrida > 0 ? maxD : maxE;
                        if (lim < VARRIDA_MIN) { ladoVarrida = -ladoVarrida; lim = ladoVarrida > 0 ? maxD : maxE; }
                        if (lim < VARRIDA_MIN) continue;
                        float x = ladoVarrida * Mathf.Lerp(VARRIDA_MIN, lim, 0.5f + 0.5f * Rnd());
                        fim = new Vector2(x, Mathf.Lerp(-2f, 3f, Rnd()));
                        comp = (fim - offIni).magnitude; ladoVarrida = -ladoVarrida;
                        break;
                    }
                    case Manobra.Embicada:
                    {
                        float fundo = Mathf.Min(Mathf.Lerp(EMBICADA_MIN, EMBICADA_MAX, Rnd()), fundoMax);
                        if (fundo < EMBICADA_MIN * 0.75f) continue;
                        fim = offIni + new Vector2((Rnd() - 0.5f) * 4f, -fundo);
                        // desce a 1,4× a velocidade, sobe a 0,8×: duração = fundo/(1,4 v) + fundo/(0,8 v), com a fração de descida do Trajeto (1/3)
                        comp = fundo * 3f;
                        break;
                    }
                    case Manobra.Giro:
                        if (alturaMao + offIni.y < ALTURA_MIN_MAO) continue;
                        fim = offIni; comp = 2f * Mathf.PI * GIRO_RAIO; giroSentido = Rnd() < 0.5f ? 1f : -1f;
                        break;
                    case Manobra.Subida:
                        fim = offIni + new Vector2(0f, SUBIDA); comp = 2f * SUBIDA;
                        break;
                    default:
                        fim = offIni * 0.5f; comp = 0f;   // volta devagar para o meio do lugar
                        break;
                }
                // poste/fio/prédio: da mão até 4 pontos do trajeto (u = ¼, ½, ¾, 1)
                bool livre = true;
                for (int i = 1; i <= 4 && livre; i++)
                {
                    var o = Trajeto(m, i * 0.25f, offIni, fim, GIRO_RAIO * giroSentido);
                    var p = casa + L * o.x + Vector3.up * o.y;
                    var dir = p - hand; float dl = dir.magnitude; if (dl < 3f) continue;
                    if (ObstaculosPipa.Toca(hand + dir / dl * 1.5f, p, 1.5f, out _, out _)) livre = false;
                }
                if (!livre) { Rejeitadas++; continue; }
                manobra = m; offFim = fim;
                durM = m == Manobra.Segurar ? Mathf.Lerp(1f, 3f, Rnd()) * (1.4f - manobreiro) : comp / v0;
                durM = Mathf.Max(durM, 0.8f);
                Feitas[(int)m]++;
                return;
            }
            manobra = Manobra.Segurar; offFim = Vector2.zero; durM = 1.5f; Feitas[0]++;
        }

        /// <summary>Ordem de tentativa das manobras: pesos pela personalidade (quem gosta de manobrar segura menos), a anterior por último.</summary>
        Manobra[] Sortear()
        {
            float[] p = { 1.4f - manobreiro, 1.6f, 0.6f + 0.6f * habilidade, 0.3f + 0.8f * habilidade * manobreiro, 0.5f };
            p[(int)manobra] *= 0.15f;
            var r = new Manobra[5]; var usado = new bool[5];
            for (int i = 0; i < 5; i++)
            {
                float s = 0f; for (int j = 0; j < 5; j++) if (!usado[j]) s += p[j];
                float x = Rnd() * s; int esc = -1;
                for (int j = 0; j < 5; j++) { if (usado[j]) continue; esc = j; x -= p[j]; if (x <= 0f) break; }
                usado[esc] = true; r[i] = (Manobra)esc;
            }
            return r;
        }

        /// <summary>Ponto longe de poste/fio/prédio (da mão até ele) e ao alcance da linha; senão o lugar dela.</summary>
        Vector3 Seguro(Vector3 p, Vector3 hand, Vector3 casa)
        {
            var dir = p - hand; float dl = dir.magnitude;
            if (dl < 3f) return p;
            return ObstaculosPipa.Toca(hand + dir / dl * 1.5f, p, 1.5f, out _, out _) ? casa : p;
        }

        // ================================================================ ataque (relo)
        /// <summary>Começa a caçar <paramref name="quem"/> (pipa de outra criança ou do jogador).</summary>
        public void Atacar(Pipa quem, bool jogador)
        {
            modo = Modo.Atacando; alvo = quem; faseAtaque = 0; tAtaque = 0f; tFase = 0f; semContato = 0f; ladoAtaque = 0;
            vontade = 0f; Ataques++; if (jogador) AtaquesJogador++;
            if (!jogador && PorPipa.TryGetValue(quem, out var outro)) outro.FoiAtacada(this);
        }

        void FoiAtacada(CerebroEmpinador quem)
        {
            if (modo == Modo.Atacando) return;            // já está brigando com alguém
            atacante = PipaDe(quem); reageEm = reacao;
        }
        Pipa PipaDe(CerebroEmpinador c) { foreach (var kv in PorPipa) if (kv.Value == c) return kv.Key; return null; }

        /// <summary>Depois do tempo de reação: contra-ataca (chance = agressividade, mais se for habilidosa) ou foge dando linha.</summary>
        void Reagir(Rival bot, Vector3 casa)
        {
            reageEm = -1f;
            if (atacante == null || !atacante.Active || modo == Modo.Atacando) { atacante = null; return; }
            if (Rnd() < Mathf.Clamp01(agressividade * (0.7f + 0.6f * habilidade))) { var a = atacante; atacante = null; Contras++; Atacar(a, false); }
            else { modo = Modo.Fugindo; tFase = 0f; Fugas++; }
        }

        void PararAtaque() { modo = Modo.Empinando; alvo = null; tM = durM; }

        /// <summary>Um passo do relo. Falso = acabou (alvo cortado/guardado, fora do alcance ou tempo esgotado).</summary>
        bool PassoAtaque(float dt, Rival bot, Vector3 hand)
        {
            var k = bot.kite; var a = alvo;
            tAtaque += dt; tFase += dt;
            if (a == null || a.state != EstadoPipa.Voando || tAtaque > ATAQUE_MAX || !CombateLinha.LinhaAcima(a)) return false;
            if (a.PontosLinha(pts) != 3) return false;
            var E = a.position; var Eh = pts[0];
            var lin = E - Eh; lin.y = 0f; if (lin.sqrMagnitude < 1e-3f) lin = Vector3.forward; lin.Normalize();
            var n = Tri.Cruz(Vector3.up, lin).normalized;
            // lado em que ela está agora (o relo começa do lado dela e cruza para o outro)
            float ladoAgora = Mathf.Sign(Vector3.Dot(k.position - E, n)); if (ladoAgora == 0f) ladoAgora = 1f;
            if (ladoAtaque == 0) ladoAtaque = (int)ladoAgora;
            bool contato = bot.contact;
            Vector3 p;
            var baseP = E - lin * RECUO_LINHA;   // um pouco antes da pipa, sobre a linha do alvo
            if (contato) { faseAtaque = 2; semContato = 0f; }
            switch (faseAtaque)
            {
                case 0:   // posiciona: do lado dela e por cima da linha do alvo
                    p = baseP + n * (ladoAtaque * POSICIONA_LADO) + Vector3.up * POSICIONA_CIMA;
                    if ((k.position - p).magnitude < CHEGOU || tFase > 4f) { faseAtaque = 1; tFase = 0f; }
                    break;
                case 1:   // cruza: passa para o outro lado descendo sobre a linha do alvo (a linha dela cai sobre a dele)
                    p = baseP - n * (ladoAtaque * CRUZA_LADO) - Vector3.up * CRUZA_BAIXO;
                    if ((k.position - p).magnitude < CHEGOU || tFase > 3.5f) { faseAtaque = 0; tFase = 0f; ladoAtaque = -ladoAtaque; }   // passou sem pegar: volta pelo outro lado
                    break;
                default:  // serra: linhas cruzadas — segura do lado de lá com a linha esticada (o Rival puxa no ritmo dela)
                    p = baseP - n * (ladoAtaque * CRUZA_LADO * 0.6f) - Vector3.up * CRUZA_BAIXO;
                    if (!contato) { semContato += dt; if (semContato > 1.5f) { faseAtaque = 0; tFase = 0f; ladoAtaque = -ladoAtaque; } }
                    break;
            }
            // alcance: dentro da linha dela (com folga) e sem poste/fio/prédio no caminho da linha
            float alc = (p - hand).magnitude;
            if (alc > k.maxLine - 3f) return false;
            var dir = p - hand;
            if (alc > 3f && ObstaculosPipa.Toca(hand + dir / alc * 1.5f, p, 1.5f, out _, out _)) { if (tAtaque > 6f) return false; p = hand + (k.position - hand); }
            bot.alvoCerebro = p; bot.cacaCerebro = a; bot.firmezaCerebro = 25f; bot.linhaCerebro = 0; bot.bicoNaVelocidade = true;
            return true;
        }

        // ================================================================ coordenação de uma turma (disputas e a pipa do jogador)
        /// <summary>Uma criança da turma neste passo.</summary>
        public struct Membro { public CerebroEmpinador c; public Pipa kite; public Vector3 mao; public bool livre; }

        /// <summary>
        /// Decide quem briga com quem numa turma (chamado a cada <see cref="DECIDIR_CADA"/> s). <paramref name="membros"/>: só as livres
        /// (no ar, acima do mínimo de linha, à vista, sem correr atrás de pipa nem tirar do fio). <paramref name="jogador"/> = pipa do
        /// jogador (null = guardada).
        /// </summary>
        public static void Coordenar(List<Membro> membros, Pipa jogador, int grupo)
        {
            if (!Ligado || membros.Count == 0) return;
            // quantos já caçam cada pipa
            int CacandoA(Pipa p) { int n = 0; foreach (var m in membros) if (m.c.modo == Modo.Atacando && m.c.alvo == p) n++; return n; }

            // 10/12/2026 (Eduardo: "os NPCs só tentam cortar a linha do jogador"): uma escolha só. Cada criança livre com vontade escolhe
            // o alvo — a pipa do jogador ou a de outra criança — pelo que está perto da pipa dela; com as duas ao alcance, sorteia
            // (CHANCE_JOGADOR). Antes a do jogador vinha primeiro com vontade 0,25 e criança contra criança só com vontade cheia.
            bool jogadorNoAr = jogador != null && jogador.state == EstadoPipa.Voando && CombateLinha.LinhaAcima(jogador);
            int noJogador = jogadorNoAr ? CacandoA(jogador) : 0;
            int duelos = 0; foreach (var m in membros) if (m.c.modo == Modo.Atacando && m.c.alvo != jogador) duelos++;
            int max = DuelosMax(membros.Count);
            // quem tem mais vontade decide primeiro
            var ordem = new List<Membro>(membros);
            ordem.Sort((x, y) => y.c.vontade.CompareTo(x.c.vontade));
            foreach (var m in ordem)
            {
                if (!m.livre || m.c.modo != Modo.Empinando || m.c.vontade < VONTADE_ATACA) continue;
                // a pipa do jogador ao alcance (e ainda cabe mais um em cima dela)
                bool podeJogador = jogadorNoAr && noJogador < JogadorMax(grupo)
                                   && (jogador.position - m.mao).magnitude < Mathf.Min(JOGADOR_RAIO, m.kite.maxLine - 5f);
                // a pipa de criança mais perto ao alcance (no máximo 2 em cima da mesma)
                Membro outra = default; float melhor = DUELO_RAIO;
                if (duelos < max)
                    foreach (var o in membros)
                    {
                        if (o.c == m.c || !o.livre || o.c.alvo == jogador && o.c.modo == Modo.Atacando) continue;
                        float d = (o.kite.position - m.kite.position).magnitude;
                        if (d >= melhor || CacandoA(o.kite) >= 2) continue;
                        if ((o.kite.position - m.mao).magnitude > m.kite.maxLine - 5f) continue;
                        melhor = d; outra = o;
                    }
                bool podeCrianca = outra.c != null;
                if (!podeJogador && !podeCrianca) continue;
                bool noDoJogador = podeJogador && (!podeCrianca || m.c.Rnd() < CHANCE_JOGADOR);
                if (noDoJogador) { m.c.Atacar(jogador, true); noJogador++; }
                else { m.c.Atacar(outra.kite, false); duelos++; }
            }
        }
    }
}
