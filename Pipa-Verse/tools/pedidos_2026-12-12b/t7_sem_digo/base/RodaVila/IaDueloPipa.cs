using System.Collections.Generic;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 (documento "Tutorial e Missões do Otávio", seção Dificuldade da IA): o adversário do relô. Diz ao <see cref="Rival"/>
    /// para onde a pipa vai (<see cref="Rival.alvoCerebro"/>) e quem ela caça (<see cref="Rival.cacaCerebro"/>): o Rival continua com a
    /// linha, o bico, o fio e a animação, nos mesmos comandos e limites de qualquer pipa; o corte e o alcance são da física
    /// (<see cref="CombateLinha"/>), nada é decidido por sorteio aqui.
    ///
    /// Laço de decisão: a cada passo olha a situação real (a pipa do jogador no ar, perto da linha dele, por cima, a linha exposta ao
    /// alcance). Uma oportunidade de verdade só vira ação depois do tempo de reação do perfil e se continuar lá; então escolhe atacar,
    /// defender (subir), virar (passar para o outro lado) ou se reposicionar. Entre um ataque e o próximo respeita o intervalo do perfil;
    /// depois de atacar ou defender deixa a linha exposta (a brecha) pelo tempo do perfil. Perfis altos usam o histórico recente do
    /// jogador (de que lado e de que altura ele vem) para se antecipar e atacar pelo lado que ele deixa aberto.
    ///
    /// A dificuldade (perfil) é separada do nível do equipamento (nível da linha, carretel e pipa: quem cria o duelo decide).
    /// </summary>
    public class IaDueloPipa
    {
        public enum Acao { Empinar, Atacar, Defender, Virar, Reposicionar, Abertura }

        public RodaVila.PerfilIa perfil;
        public readonly Rival bot;
        public Acao acao { get; private set; }
        /// <summary>Medição e falas: ações começadas por tipo.</summary>
        public int Ataques, Defesas, Viradas, Reposicoes, Aberturas, Antecipacoes;
        /// <summary>O ataque atual passou a menos disto (m) da linha do jogador sem pegar (para a fala "escapou por pouco").</summary>
        public float menorDistAtaque = float.MaxValue;
        /// <summary>Um ataque acabou agora sem corte depois de passar perto da linha do jogador (quem chama zera).</summary>
        public bool quasePegou;

        // ---- constantes de geometria (m, s)
        const float PERIGO = 9f, PERIGO_ADAPTADO = 14f, POR_CIMA = 3f, LONGE_CASA = 14f, ALTURA_MIN = 10f;
        const float POSICIONA_LADO = 7f, POSICIONA_CIMA = 4f, CRUZA_LADO = 7f, CRUZA_BAIXO = 2f, RECUO_LINHA = 3f, CHEGOU = 3f;
        const float ATAQUE_MAX = 14f, DEFESA_S = 3.5f, VIRADA_S = 3f, SUBIDA = 7f, HISTORICO_S = 30f, QUASE = 3f;

        Acao vista = Acao.Empinar;
        float vendo, tAcao, tFase, semContato, proximoAtaque, fimAbertura, relogio, ultimaAproximacao = -99f;
        int faseAtaque, ladoAtaque, ladoFuga;
        Vector3 erroCruza;
        uint sem;
        readonly Vector3[] pts = new Vector3[3];
        readonly List<(float t, int lado, bool porCima)> historico = new List<(float, int, bool)>();

        public IaDueloPipa(Rival bot, RodaVila.PerfilIa perfil, int semente)
        {
            this.bot = bot; this.perfil = perfil;
            sem = (uint)semente | 1u;
            proximoAtaque = perfil.intervaloAtaque * 0.5f;   // a primeira investida não vem no primeiro segundo
        }

        float Rnd() { sem ^= sem << 13; sem ^= sem >> 17; sem ^= sem << 5; return (sem & 0xFFFFFF) / 16777216f; }

        /// <summary>Volta ao começo da rodada (pipas recolocadas): sem ação, sem brecha, intervalo cheio até o primeiro ataque.</summary>
        public void NovaRodada()
        {
            acao = Acao.Empinar; vista = Acao.Empinar; vendo = 0f; tAcao = 0f;
            proximoAtaque = relogio + perfil.intervaloAtaque * 0.5f; fimAbertura = 0f;
            menorDistAtaque = float.MaxValue; quasePegou = false;
            Soltar();
        }

        void Soltar() { bot.alvoCerebro = null; bot.cacaCerebro = null; bot.firmezaCerebro = -1f; bot.linhaCerebro = 0; bot.bicoNaVelocidade = false; }

        /// <summary>Um passo (antes do <see cref="Rival.Update"/>).</summary>
        public void Passo(float dt, Pipa jogador, Vento vento)
        {
            relogio += dt; tAcao += dt; tFase += dt;
            var k = bot.kite;
            if (k.state != EstadoPipa.Voando || bot.Desenroscando) { Soltar(); acao = Acao.Empinar; return; }
            var W = vento.DirecaoBase(); W.y = 0f; if (W.sqrMagnitude < 1e-4f) W = Vector3.forward; W.Normalize();
            var L = Tri.Cruz(Vector3.up, W).normalized;
            var hand = bot.hand;
            var casa = bot.LugarCeu(W);
            Registrar(jogador, k, L);

            // 1) o que dá para ver agora
            var agora = Oportunidade(jogador, k, hand, casa);
            if (agora != vista) { vista = agora; vendo = 0f; } else vendo += dt;

            // 2) reação: só age se a oportunidade continuar depois do tempo de reação (e fora da brecha)
            bool livre = acao == Acao.Empinar || (acao == Acao.Abertura && relogio >= fimAbertura);
            if (acao == Acao.Abertura && relogio >= fimAbertura) acao = Acao.Empinar;
            if (livre && vista != Acao.Empinar && vendo >= perfil.reacao) Comecar(vista, jogador, k, L);

            // 3) segue a ação
            switch (acao)
            {
                case Acao.Atacar:
                    if (!PassoAtaque(jogador, k, hand)) Terminar(true);
                    return;
                case Acao.Defender:
                {
                    // sobe por cima do lugar dele e um pouco para o lado oposto ao jogador (a linha dele sai de baixo da do jogador)
                    var p = casa + Vector3.up * SUBIDA + L * (ladoFuga * 4f);
                    Mandar(Seguro(p, hand, casa), 1, true);
                    if (tAcao >= DEFESA_S) Terminar(false);
                    return;
                }
                case Acao.Virar:
                {
                    // passa para o outro lado do lugar dele (vira o bico e corre a pipa de lado)
                    var p = casa + L * (ladoFuga * 9f) + Vector3.up * 2f;
                    Mandar(Seguro(p, hand, casa), 0, true);
                    if (tAcao >= VIRADA_S) Terminar(false);
                    return;
                }
                case Acao.Reposicionar:
                    Mandar(casa, 0, false);
                    if ((k.position - casa).magnitude < 4f || tAcao > 6f) acao = Acao.Empinar;
                    return;
                case Acao.Abertura:
                {
                    // a brecha: parada mais baixa, linha sem puxar, bem à vista
                    var p = casa - Vector3.up * 3f;
                    Mandar(Seguro(p, hand, casa), 0, false);
                    return;
                }
                default:
                {
                    // empinando: segura o lugar com um vaivém lento (pipa viva, sem atacar)
                    float vai = Mathf.Sin(relogio * 0.35f + 1.3f) * 3f;
                    Mandar(casa + L * vai + Vector3.up * (Mathf.Sin(relogio * 0.5f) * 1.5f), 0, false);
                    return;
                }
            }
        }

        void Mandar(Vector3 alvo, int linha, bool bico)
        {
            bot.alvoCerebro = alvo; bot.cacaCerebro = null; bot.firmezaCerebro = 22f; bot.linhaCerebro = linha; bot.bicoNaVelocidade = bico;
        }

        /// <summary>A oportunidade real e visível neste passo (Empinar = nenhuma).</summary>
        Acao Oportunidade(Pipa j, Pipa k, Vector3 hand, Vector3 casa)
        {
            float alturaMao = k.position.y - hand.y;
            if ((k.position - casa).magnitude > LONGE_CASA * 1.6f || alturaMao < ALTURA_MIN * 0.6f) return Acao.Reposicionar;
            if (j == null || j.state != EstadoPipa.Voando || !CombateLinha.LinhaAcima(j)) return Acao.Empinar;
            // perigo: a pipa do jogador chegando na linha dele (a distância da pipa do jogador até a linha do Otávio)
            float dLinha = DistAteLinha(j.position, k);
            float raio = PERIGO;
            if (perfil.adaptacao > 0f && PrevistoPeloHistorico(j, k)) raio = PERIGO_ADAPTADO;
            if (dLinha < raio)
            {
                bool porCima = j.position.y > k.position.y + POR_CIMA;
                return porCima ? Acao.Virar : Acao.Defender;
            }
            // ataque: linha do jogador exposta e ao alcance, fora do intervalo entre ataques
            if (relogio >= proximoAtaque && j.PontosLinha(pts) == 3)
            {
                var alvo = j.position;
                bool alcance = (alvo - hand).magnitude < k.maxLine - 5f;
                bool exposta = !j.Puxando && (j.position.y <= k.position.y + 1f || j.slack);
                if (alcance && exposta) return Acao.Atacar;
            }
            if ((k.position - casa).magnitude > LONGE_CASA) return Acao.Reposicionar;
            return Acao.Empinar;
        }

        void Comecar(Acao a, Pipa j, Pipa k, Vector3 L)
        {
            acao = a; tAcao = 0f; tFase = 0f;
            switch (a)
            {
                case Acao.Atacar:
                {
                    Ataques++; faseAtaque = 0; semContato = 0f; menorDistAtaque = float.MaxValue;
                    // lado do ataque: o lado em que ele está, ou (perfil com adaptação) o lado que o jogador deixa aberto
                    int ladoNatural = Mathf.Sign(Vector3.Dot(k.position - j.position, L)) >= 0f ? 1 : -1;
                    int previsto = LadoPreferido();
                    ladoAtaque = previsto != 0 && Rnd() < perfil.adaptacao ? -previsto : ladoNatural;
                    // erro do cruzamento: quanto menos preciso, mais longe da linha ele passa
                    float e = (1f - Mathf.Clamp01(perfil.precisao)) * 5f;
                    erroCruza = new Vector3(0f, (Rnd() - 0.5f) * e, 0f) + L * ((Rnd() - 0.5f) * e);
                    break;
                }
                case Acao.Defender:
                case Acao.Virar:
                    if (a == Acao.Defender) Defesas++; else Viradas++;
                    ladoFuga = j != null && Vector3.Dot(j.position - k.position, L) > 0f ? -1 : 1;
                    break;
                case Acao.Reposicionar: Reposicoes++; break;
            }
        }

        /// <summary>Fim do ataque ou da defesa: a brecha pelo tempo do perfil e o intervalo até o próximo ataque.</summary>
        void Terminar(bool foiAtaque)
        {
            if (foiAtaque)
            {
                proximoAtaque = relogio + perfil.intervaloAtaque;
                if (menorDistAtaque < QUASE && !bot.contact) quasePegou = true;
            }
            acao = Acao.Abertura; fimAbertura = relogio + perfil.abertura; Aberturas++;
            tAcao = 0f;
        }

        /// <summary>O relo (mesma geometria do CerebroEmpinador): posiciona do lado e por cima da linha do jogador, cruza descendo
        /// sobre ela e, com as linhas cruzadas, segura do lado de lá (o Rival serra no ritmo dele). Falso = acabou.</summary>
        bool PassoAtaque(Pipa a, Pipa k, Vector3 hand)
        {
            if (a == null || a.state != EstadoPipa.Voando || tAcao > ATAQUE_MAX || !CombateLinha.LinhaAcima(a)) return false;
            if (a.PontosLinha(pts) != 3) return false;
            var E = a.position; var Eh = pts[0];
            var lin = E - Eh; lin.y = 0f; if (lin.sqrMagnitude < 1e-3f) lin = Vector3.forward; lin.Normalize();
            var n = Tri.Cruz(Vector3.up, lin).normalized;
            bool contato = bot.contact;
            var baseP = E - lin * RECUO_LINHA + erroCruza;
            Vector3 p;
            if (contato) { faseAtaque = 2; semContato = 0f; }
            float d = DistAteLinha(k.position, a);
            if (d < menorDistAtaque) menorDistAtaque = d;
            switch (faseAtaque)
            {
                case 0:
                    p = baseP + n * (ladoAtaque * POSICIONA_LADO) + Vector3.up * POSICIONA_CIMA;
                    if ((k.position - p).magnitude < CHEGOU || tFase > 4f) { faseAtaque = 1; tFase = 0f; }
                    break;
                case 1:
                    p = baseP - n * (ladoAtaque * CRUZA_LADO) - Vector3.up * CRUZA_BAIXO;
                    // passou sem pegar: acaba este ataque (a brecha vem e o próximo respeita o intervalo)
                    if ((k.position - p).magnitude < CHEGOU || tFase > 3.5f) return false;
                    break;
                default:
                    p = baseP - n * (ladoAtaque * CRUZA_LADO * 0.6f) - Vector3.up * CRUZA_BAIXO;
                    if (!contato) { semContato += Time.deltaTime; if (semContato > 1.5f) return false; }
                    break;
            }
            float alc = (p - hand).magnitude;
            if (alc > k.maxLine - 3f) return false;
            var dir = p - hand;
            if (alc > 3f && ObstaculosPipa.Toca(hand + dir / alc * 1.5f, p, 1.5f, out _, out _)) return false;
            bot.alvoCerebro = p; bot.cacaCerebro = a; bot.firmezaCerebro = 25f; bot.linhaCerebro = 0; bot.bicoNaVelocidade = true;
            return true;
        }

        static Vector3 Seguro(Vector3 p, Vector3 hand, Vector3 casa)
        {
            var dir = p - hand; float dl = dir.magnitude;
            if (dl < 3f) return p;
            return ObstaculosPipa.Toca(hand + dir / dl * 1.5f, p, 1.5f, out _, out _) ? casa : p;
        }

        readonly Vector3[] ptsK = new Vector3[3];
        /// <summary>Distância de um ponto até a linha desenhada da pipa <paramref name="k"/> (mão → pipa, em 2 trechos).</summary>
        float DistAteLinha(Vector3 p, Pipa k)
        {
            if (k.PontosLinha(ptsK) != 3) return (p - k.position).magnitude;
            return Mathf.Min(DistSeg(p, ptsK[0], ptsK[1]), DistSeg(p, ptsK[1], ptsK[2]));
        }

        static float DistSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a; float l2 = ab.sqrMagnitude;
            float t = l2 > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2) : 0f;
            return (p - (a + ab * t)).magnitude;
        }

        // ---------------------------------------------------------------- histórico recente do jogador (perfis com adaptação)
        /// <summary>Cada aproximação da pipa do jogador (a menos de 10 m da linha do Otávio, uma a cada 3 s): lado e se veio por cima.</summary>
        void Registrar(Pipa j, Pipa k, Vector3 L)
        {
            for (int i = historico.Count - 1; i >= 0; i--) if (relogio - historico[i].t > HISTORICO_S) historico.RemoveAt(i);
            if (j == null || j.state != EstadoPipa.Voando || relogio - ultimaAproximacao < 3f) return;
            if (DistAteLinha(j.position, k) > 10f) return;
            ultimaAproximacao = relogio;
            historico.Add((relogio, Vector3.Dot(j.position - k.position, L) >= 0f ? 1 : -1, j.position.y > k.position.y));
        }

        /// <summary>Lado de onde o jogador mais vem nos últimos <see cref="HISTORICO_S"/> s (+1/−1; 0 = sem padrão, menos de 3 vindas).</summary>
        int LadoPreferido()
        {
            if (historico.Count < 3) return 0;
            int s = 0; foreach (var h in historico) s += h.lado;
            return Mathf.Abs(s) * 3 >= historico.Count * 2 ? (s > 0 ? 1 : -1) : 0;   // 2/3 ou mais do mesmo lado
        }

        /// <summary>O jogador está vindo pelo lado (e pela altura) de sempre: o perfil com adaptação se antecipa (sorteio pela adaptação,
        /// uma vez por aproximação).</summary>
        bool PrevistoPeloHistorico(Pipa j, Pipa k)
        {
            int lado = LadoPreferido(); if (lado == 0) return false;
            var W = k.position - bot.hand; W.y = 0f; if (W.sqrMagnitude < 1e-4f) return false;
            var L = Tri.Cruz(Vector3.up, W.normalized).normalized;
            bool mesmoLado = (Vector3.Dot(j.position - k.position, L) >= 0f ? 1 : -1) == lado;
            if (!mesmoLado) return false;
            if (antecipouEm == ultimaAproximacao) return antecipou;
            antecipouEm = ultimaAproximacao; antecipou = Rnd() < perfil.adaptacao;
            if (antecipou) Antecipacoes++;
            return antecipou;
        }
        float antecipouEm = -1f; bool antecipou;
    }
}
