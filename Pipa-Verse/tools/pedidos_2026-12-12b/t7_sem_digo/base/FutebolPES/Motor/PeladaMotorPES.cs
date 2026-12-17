// [UNITY] Gerado por tools/futebol_pes_unity/portar.py a partir de C:\tools\pes\work_ia\PeladaMotorPES.cs (versão de 15/10 10:21). NÃO editar aqui:
//         mude o original e rode o portar.py de novo.
// versão 2026-10-15 regras PES
// =====================================================================================
//  PeladaMotorPES.cs — execução física da IA da pelada com as APIs reais do port do PES 2013:
//    BolaPES.cs      (C:\tools\pes\work_bola)      : MundoBola / EstadoBola / FisicaBola (bola quadro a quadro)
//    ChutePES.cs     (C:\tools\pes\work_chute)     : ChuteForte, Cavadinha, PasseRasteiro, PasseAlto, ToqueConducao, Aplicar
//    MovimentoPES.cs (C:\tools\pes\work_movimento) : FichaPES, LocomocaoPES.PassoLivre, CondutorPES.Quadro, DominioPES.Domina
//  A IA (PeladaIA_PES.cs) decide; este arquivo executa e mede (Estatisticas).
//
//  Coordenadas: metros na IA (x = comprimento, y = largura) = PES (x/256, z/256). Ângulo PES u16 = −graus da IA.
//  Marcação: [O] vem do PES pelos motores acima; ADAPTAÇÃO = regra criada para o campinho/3x3.
//  15/10 (regras do PES no lugar das inventadas):
//    * barra de força da CPU no chute = ChutePES.BarraCpu (FUN_00fb8020) [O] (antes: 24 + 4·d, inventado);
//    * alvo do passe da CPU = FUN_00fffde0, subtipos 0 e 2/9 com jog+0xa0 != 0 [O] (antes: lead v·d/10, inventado);
//    * gol pequeno com trave, travessão e rede físicos: MundoBola.Medida = MedidaGol.Criar(...) e gol = MundoBola.Gol [O lógica].
//    * bola alta na condução: CondutorPES.PedeDominio -> DominioPES.AceitaRecepcao (FUN_00fa1010) -> estado 0xE (Receber) -> Ganhar [O].
//    * 15/10 (2): disputa = FUN_01045f40, 'outro chega antes' = FUN_00f92a60, tipo do último toque = bola+0x244 (FUN_00e1d440) [O].
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PipaVerse.FutebolPES
{
    public class Estatisticas
    {
        public int[] Gols = new int[2];
        public int PassesTentados, PassesCertos, PassesErrados, PassesParaFora;
        public int Chutes, ChutesNoAlvo, ChutesFora, ChutesBloqueados, DefesasGoleiro;
        public int Desarmes, BotesErrados, Carrinhos, PerdasNaDisputa, Furadas, Faltas;
        public int Dominios, Laterais, Escanteios, TirosDeMeta, Afastamentos, Reposicoes;
        public int QuadrosSemDono, MaiorTempoSemToque;
        public int RecepcoesNaConducao;   // 15/10: bola alta na condução aceita por FUN_00fa1010
        public int RecepcoesAereasEmCorrida, RecepcoesAltas, RecusasRecepcao;   // 15/10: detalhe de FUN_00fa1010 (f975a0 / f964f0 / recusa)
        public Dictionary<string, int> OrigemGols = new Dictionary<string, int>();
        public int Erros => PassesErrados + ChutesFora + Furadas + BotesErrados + PerdasNaDisputa;
        public string Texto(string nomeA = "A", string nomeB = "B") =>
            $"Placar {nomeA} {Gols[0]} x {Gols[1]} {nomeB}  (origem: {string.Join(", ", OrigemGols.Select(kv => kv.Value + " " + kv.Key))})\n" +
            $"Passes: {PassesCertos} certos / {PassesTentados} tentados ({(PassesTentados > 0 ? 100 * PassesCertos / PassesTentados : 0)}%), {PassesErrados} errados ({PassesParaFora} para fora, resto interceptado)\n" +
            $"Chutes: {Chutes} ({ChutesNoAlvo} no alvo, {ChutesFora} para fora, {ChutesBloqueados} bloqueados); defesas do goleiro: {DefesasGoleiro}\n" +
            $"Defesa: {Desarmes} desarmes (bote), {BotesErrados} botes errados, {Carrinhos} carrinhos com toque na bola, {PerdasNaDisputa} roubadas no corpo a corpo, {Faltas} faltas\n" +
            $"Outros: {Dominios} domínios, {Furadas} furadas, {Afastamentos} afastamentos, {Reposicoes} reposições do goleiro, {Laterais} laterais, {Escanteios} escanteios, {TirosDeMeta} tiros de meta\n" +
            $"ERROS (passes errados + chutes fora + furadas + botes errados + roubadas): {Erros}; maior tempo sem ninguém tocar: {MaiorTempoSemToque / 60f:F1} s";
    }

    public class MotorPES
    {
        public enum Tiro { Nenhum, Passe, Chute, Afastar, Reposicao }
        readonly Mundo w; readonly PeladaIA_PES ia; readonly System.Random rnd;
        public Estatisticas Est = new Estatisticas();
        public static bool Depurar;
        // [UNITY] ganchos para o tocador de clipes (PipaVerse.FutebolPES.PeladaPES). Não mudam regra nenhuma:
        //   Evento(jogador, tipo, clipe) avisa cada toque/defesa no quadro em que acontece;
        //   PreparoDoClipe(jogador, ordem, toque) devolve quantos quadros (60 Hz) faltam até o quadro de CONTATO do
        //   clipe escolhido — é ele que dispara o Golpe (o evento de contato do clipe chama a física).
        public System.Action<Jogador, string, int> Evento;
        public System.Func<Jogador, Ordem, ChutePES.Toque, int> PreparoDoClipe;
        public System.Func<MundoBola, bool> PosPassoBola;   // [UNITY] trave/travessão do campinho; true = mexeu na bola
        void Avisar(Jogador j, string tipo, int clipe = -1) { if (Evento != null) Evento(j, tipo, clipe); }
        Tiro pend; Time pendTime; bool pendNoAlvo;
        Jogador passador;                    // quem fez o passe em andamento (B.Receptor vale enquanto ninguém mais tocar)
        public static double ProfundidadeRede = 1.0;   // fundo da rede do golzinho (m) — medida do campinho, não do PES
        string ultTipo = "";                 // tipo do último toque (origem dos gols)
        int semToque;

        public MotorPES(Mundo mundo, PeladaIA_PES ia, int semente)
        {
            w = mundo; this.ia = ia; rnd = new System.Random(semente);
            ChutePES.Semente((byte)(semente * 37 + 11));
            w.Motor = this;
            // gol com a armação e a rede do PES na medida do campinho (BolaPES.MedidaGol) [O lógica; medidas do campinho]
            B.M.Medida = MedidaGol.Criar(w.L / 2.0, w.LarguraGol, w.AlturaGol, ProfundidadeRede, w.W / 2.0);
            foreach (var j in w.Todos) PrepararJogador(j);
        }

        public void PrepararJogador(Jogador j)
        {
            var f = j.F;
            j.FM = new FichaPES
            {
                PePreferido = f.PePreferido, Equilibrio = f.Equilibrio, VelocidadeMaxima = f.VelocidadeMaxima, Resposta = f.Resposta,
                Explosao = f.Explosao, DriblePrecisao = f.DriblePrecisao, DribleVelocidade = f.DribleVelocidade,
                DominioDeBola = f.DominioDeBola, AlturaCm = f.AlturaCm,
            };
            var c = new ChutePES.Jogador { pePreferido = f.PePreferido, cpu = !j.Humano };
            c.Def(0x04, f.Equilibrio); c.Def(0x0A, f.DriblePrecisao); c.Def(0x0B, f.DribleVelocidade);
            c.Def(0x0C, f.PasseCurtoPrecisao); c.Def(0x0D, f.PasseCurtoVelocidade); c.Def(0x0E, f.PasseLongoPrecisao);
            c.Def(0x0F, f.PasseLongoVelocidade); c.Def(0x10, f.ChutePrecisao); c.Def(0x11, f.ForcaChute);
            c.Def(0x14, f.Efeito); c.Def(0x18, f.DominioDeBola); c.A[0x30] = (byte)Math.Max(0, f.AlturaCm - 148);
            j.FC = c;
            j.Cond = new CondutorPES { F = j.FM, Rnd = new System.Random(rnd.Next()) };
            j.Corpo = j.Mov = U16(j.Frente);
        }

        // ------------------------------------------------------------------ conversões
        static int U16(float graus) => ((int)Math.Round(-graus / 360.0 * 65536.0)) & 0xffff;
        static float Graus(int u) => Mathf.DeltaAngle(0f, -(u & 0xffff) * 360f / 65536f);
        static int AngPts(Vector2 a, Vector2 b) => PipaVerse.FutebolPES.Ang.Pts(a.x, a.y, b.x, b.y);
        static Vector2 Dir(int u) { float a = -(u & 0xffff) * 2f * 3.14159265f / 65536f; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
        static float Ms(int v) => v / 1092.27f;
        Bola B => w.Bola; EstadoBola Eb => w.Bola.M.b;
        Jogador AdvPerto(Jogador j) => w.Adv(j.Time).Js.OrderBy(o => Vector2.Distance(o.Pos, j.Pos)).First();

        // =============================================================================
        //  QUADRO (60 Hz)
        // =============================================================================
        public void Quadro()
        {
            B.Quadro = w.Quadro + 1; B.Invalidar();             // a IA incrementa w.Quadro no início do Tick
            foreach (var j in w.Todos) if (j.Recarga > 0) j.Recarga--;
            ia.Tick();
            B.Quadro = w.Quadro;

            bool passou = false;
            var dono = B.Dono;
            if (dono != null && Eb.estado != 3) passou = ExecutarPortador(dono);
            foreach (var j in w.Todos) if (j != dono || Eb.estado == 3) Locomover(j);
            if (!passou && Eb.estado != 3) B.M.Quadro();
            if (B.M.ultimoEvento != 0) quadroUltimaTrave = w.Quadro;                       // trave/travessão -> bola+0x244 = 0xD (FUN_00e601d0) [O]
            if (Eb.estado == 3 && B.Dono != null) PrenderNaMao(B.Dono);
            if (Eb.estado != 3 && PosPassoBola != null && PosPassoBola(B.M)) { if (B.Dono != null && Vector2.Distance(B.Dono.Pos, B.Pos) > 1.2f) B.Dono = null; }   // [UNITY]
            B.Invalidar();

            Contatos();
            Defesas();
            Saidas();
            if (B.Receptor != null && (B.Dono != null || B.UltimoToque != passador)) B.Receptor = null;   // passe terminou

            foreach (var j in w.Todos) { j.TemBola = B.Dono == j; j.Vel = Dir(j.Mov) * Ms(j.V); j.Frente = Graus(j.Corpo); }
            semToque = (B.Dono != null) ? 0 : semToque + 1;
            if (B.Dono == null) Est.QuadrosSemDono++;
            Est.MaiorTempoSemToque = Math.Max(Est.MaiorTempoSemToque, semToque);
        }

        // =============================================================================
        //  LOCOMOÇÃO sem bola — LocomocaoPES.PassoLivre (FUN_00fee100, CPU = NCpu) [O]
        // =============================================================================
        void Locomover(Jogador j)
        {
            if (j.Estado == EstadoJog.Caido && j.QuadrosNoEstado < 40) { j.V = LocomocaoPES.Acelera(j.V, 0, 6); Integrar(j); return; }
            if (j.Estado == EstadoJog.Carrinho && j.QuadrosNoEstado < 50)
            {   // deslizamento: direção travada, velocidade cai (clipe do carrinho 1,23–1,40 s) [O movimentos]
                if (j.QuadrosNoEstado <= 2) { j.Mov = j.Corpo = AngPts(j.Pos, j.Alvo); j.V = Math.Max(j.V, 0x1C00); }
                else j.V = j.V * 96 / 100;
                Integrar(j); return;
            }
            Vector2 alvo = j.Alvo; float d = Vector2.Distance(j.Pos, alvo);
            int teto = j.VelAlvoU >= 0 ? j.VelAlvoU : j.Passo switch { 0 => 0x600, 1 => 0xD80, 2 => j.FM.Corrida(), _ => j.FM.Sprint() };
            bool comBolaNaMao = B.Dono == j && Eb.estado == 3;
            if (d < 0.3f)
            {
                j.V = LocomocaoPES.Acelera(j.V, 0, LocomocaoPES.NCpu(j.FM, j.V));
                // goleiro com a bola na mão vira de frente para o campo (no PES o estado 0x95 anda de frente; o giro
                // do clipe não foi portado) [ADAPTAÇÃO]; os demais olham para a bola
                j.Corpo = PipaVerse.FutebolPES.Ang.Girar(comBolaNaMao ? AngPts(j.Pos, w.GolAdv(j.Time)) : AngPts(j.Pos, B.Pos), j.Corpo, 0x400);
            }
            else
            {
                teto = Math.Min(teto, (int)(d * 3f * 1092.27f) + 0x200);          // ADAPTAÇÃO: freia ao chegar (v ≤ 3·d m/s)
                LocomocaoPES.PassoLivre(j.FM, ref j.V, ref j.Corpo, ref j.Mov, AngPts(j.Pos, alvo), teto, 2, j.Humano, false, 0);
            }
            Integrar(j);
        }

        void Integrar(Jogador j)
        {
            j.Pos += Dir(j.Mov) * (j.V / 65536f);                               // v/256 u por quadro = v/65536 m [O]
            j.Pos = new Vector2(Mathf.Clamp(j.Pos.x, -w.L / 2f - 1f, w.L / 2f + 1f), Mathf.Clamp(j.Pos.y, -w.W / 2f - 1f, w.W / 2f + 1f));
        }

        // =============================================================================
        //  PORTADOR — condução (CondutorPES.Quadro) e toques (ChutePES)
        // =============================================================================
        // 03/11/2026 (Eduardo: "não consigo chutar andando/correndo") [HUMANO] ADAPTAÇÃO: correndo, a condução deixa a bola mais à
        // frente do pé; o toque do jogador humano passa a valer a uma distância que cresce com a velocidade (CPU = 0,9 m, como no porte).
        /// <summary>Distância (m) bola–jogador para começar o toque, parado.</summary>
        public static float DIST_TOQUE = 0.9f;
        /// <summary>Acréscimo (m por m/s) da distância do toque do humano em movimento, e o teto (m).</summary>
        public static float DIST_TOQUE_POR_MS = 0.1f, DIST_TOQUE_MAX = 1.4f;
        /// <summary>Folga (m) além da distância do toque aceita no quadro do contato (era 1,1 − 0,9).</summary>
        public static float FOLGA_CONTATO = 0.2f;
        static float DistToque(Jogador p) => p.Humano ? Mathf.Min(DIST_TOQUE_MAX, DIST_TOQUE + DIST_TOQUE_POR_MS * Ms(p.V)) : DIST_TOQUE;

        static bool EhToque(Ordem o) => o == Ordem.Chute || o == Ordem.ChuteVoleio || o == Ordem.Cavadinha || o == Ordem.Passe
                                     || o == Ordem.Tabela || o == Ordem.Enfiada || o == Ordem.EnfiadaAlta || o == Ordem.Afastar;

        bool ExecutarPortador(Jogador p)
        {
            Vector2 bp = B.Pos; float dist = Vector2.Distance(p.Pos, bp), h = B.Altura;
            if (p.Preparo > 0)
            {   // corrida até o quadro de contato do clipe: anda para a bola sem tocar nela
                p.Corpo = PipaVerse.FutebolPES.Ang.Girar(AngPts(p.Pos, bp), p.Corpo, 0x400); p.Mov = AngPts(p.Pos, bp);
                int vBola = (int)(B.Vel.magnitude * 1092.27f);                  // acompanha a bola até o contato (ADAPTAÇÃO)
                int alvoV = dist > 0.45f ? Math.Min(Math.Max(vBola + 0x400, 0xA00), p.FM.Sprint()) : vBola;
                p.V = LocomocaoPES.Acelera(p.V, alvoV, LocomocaoPES.NCpu(p.FM, p.V) / 2 + 1);
                Integrar(p);
                if (--p.Preparo == 0) { B.M.Quadro(); Golpe(p); return true; }
                return false;
            }
            float hMax = p.Ordem == Ordem.ChuteVoleio ? 1.5f : 0.5f;
            if (EhToque(p.Ordem) && p.Recarga == 0 && dist <= DistToque(p) && h <= hMax)   // o tempo morto (bola+0x225) só trava o toque de condução [O]
            {
                p.TemAlvoPasseCalc = false;                                     // FUN_00fffde0 roda no início do passe (FUN_01004e70) [O]
                var t = Construir(p, p.Ordem, out _);
                int q = t.quadroContato60 > 0 ? t.quadroContato60 / 2 : 8;     // ADAPTAÇÃO: a decisão já sai no meio da passada
                p.OrdemPreparo = p.Ordem; p.Preparo = Mathf.Clamp(q, 4, 14);
                if (PreparoDoClipe != null) { int pc = PreparoDoClipe(p, p.Ordem, t); if (pc > 0) p.Preparo = Mathf.Clamp(pc, 2, 30); }   // [UNITY]
                return false;
            }
            // ---- recepção (estado 0xE) depois que FUN_00fa1010 aceitou: sai da condução e domina [O] (15/10) ----
            var c = p.Cond;
            if (c.EmRecepcao) return Receber(p);
            // ---- condução ----
            c.X = p.Pos.x * 256.0; c.Z = p.Pos.y * 256.0; c.V = p.V; c.Corpo = p.Corpo; c.Mov = p.Mov;
            float dAdv = Vector2.Distance(AdvPerto(p).Pos, p.Pos);
            c.AdversarioPerto = dAdv < 2.0f; c.Pressionado = dAdv < 1.2f;
            c.LivreLongeDoGol = dAdv > 5f && Vector2.Distance(p.Pos, w.GolAdv(p.Time)) > 25f * w.K;
            ModoConducao modo = (p.Ordem == Ordem.Proteger || p.Ordem == Ordem.Girar) ? ModoConducao.LentoR2
                              : (p.Ordem == Ordem.DribleForte && dAdv > 5f) ? ModoConducao.SprintComBola : ModoConducao.Normal;
            if (p.Humano) modo = p.DirHumano.sqrMagnitude < 0.01f || p.Ordem == Ordem.Proteger ? ModoConducao.LentoR2 : p.CorreHumano ? ModoConducao.SprintComBola : ModoConducao.Normal;   // [HUMANO] ADAPTAÇÃO
            bool toque = c.Quadro(B.M, DirecaoDrible(p), modo);              // passa a bola 1 quadro (mundo.Quadro dentro) [O]
            p.Pos = new Vector2((float)(c.X / 256.0), (float)(c.Z / 256.0)); p.V = c.V; p.Corpo = c.Corpo; p.Mov = c.Mov;
            if (toque) { Avisar(p, "toque"); ultTipo = "conduzindo"; B.UltimoToque = p; B.QuadroUltimoToque = w.Quadro; p.QuadroUltToque = w.Quadro; }
            else if (c.PedeDominio)
            {   // bola alta na condução: FUN_00f4bbe0 -> FUN_00fa1010(corpo, dirMov, 1) [O] (15/10, regras reais)
                var adv = AdvPerto(p);
                var comp = p.Time.Js.Where(o => o != p).OrderBy(o => Vector2.Distance(o.Pos, p.Pos)).FirstOrDefault();   // FUN_00e01cd0 [O]
                var e4 = Prever(4); var e5 = Prever(5); var e6 = Prever(6); var e10 = Prever(10);
                bool souDono = B.Dono == p;
                bool naoEMinha = DominioPES.BolaNaoEMinha(B.Dono == null ? -1 : (B.Dono.Time == w.A ? 0 : 1), p.Time == w.A ? 0 : 1);   // FUN_01045f40 [O]
                var gkAdv = w.Adv(p.Time).GK;
                bool outroAntes = DominioPES.OutroChegaAntes(AtorDe(p), comp == null ? default : AtorDe(comp), AtorDe(adv), Eb,
                                                            e4.x, e4.z, e5.y, e10.x, e10.z, false, gkAdv == null ? default : AtorDe(gkAdv)); // FUN_00f92a60 [O]; IA = sem controle do usuário
                bool outro = w.Todos.Any(o => o != p && Vector2.Distance(o.Pos, bp) < 1f);               // +0xc4 < 0x101 [O]
                int t = Math.Max(0, w.Quadro - B.QuadroUltimoToque);                                      // _DAT_01a2b344 [O]
                int ang6 = PipaVerse.FutebolPES.Ang.Pts(p.Pos.x * 256.0, p.Pos.y * 256.0, e6.x, e6.z);
                int distK10 = (int)(Vector2.Distance(p.Pos, new Vector2(e10.x / 256f, e10.z / 256f)) * 256f);
                var r = DominioPES.AceitaRecepcao(p.FM, p.V, p.Corpo, p.Mov, AngPts(p.Pos, B.Prevista(2)), Eb, t, TipoToquePES, souDono, naoEMinha,
                        adv.Corpo, outroAntes, e10.y, e6.vel, ang6, false, true, c.Clipe, outro, out int clipeAereo, distK10, e10.vy, DirecaoDrible(p));
                if (r != DominioPES.Recepcao.Rejeita) { c.EmRecepcao = true; c.ClipeRecepcao = clipeAereo; Est.RecepcoesNaConducao++; }
                if (r == DominioPES.Recepcao.DominioAereoEmCorrida) Est.RecepcoesAereasEmCorrida++;
                else if (r == DominioPES.Recepcao.DominioAereo) Est.RecepcoesAltas++;
                else if (r == DominioPES.Recepcao.Rejeita) Est.RecusasRecepcao++;
            }
            return true;
        }

        /// Previsão da bola (mesma física da tabela DAT_019eace0, FUN_00e1fa60) [O]
        EstadoBola Prever(int q) { var e = Eb.Copia(); var r = new RngPes(0x5a); for (int i = 0; i < q; i++) FisicaBola.Passo(e, r); return e; }
        DominioPES.Ator AtorDe(Jogador j)
        {
            Vector2 v = Dir(j.Mov) * (j.V / 256f);                                                   // u por quadro (+0x1e0/+0x1e8)
            Vector2 b2 = B.Prevista(2);
            return new DominioPES.Ator { valido = true, x = j.Pos.x * 256.0, z = j.Pos.y * 256.0, vx = v.x, vz = v.y, v = j.V, corpo = j.Corpo, mov = j.Mov,
                                         distBola = (int)(Vector2.Distance(j.Pos, b2) * 256f), recebendo = j.Cond != null && j.Cond.EmRecepcao };
        }
        /// bola+0x244 (FUN_00e1d440) a partir do último toque do motor [O valores; mapeamento dos nomes do motor: ADAPTAÇÃO]
        int TipoToquePES => B.QuadroUltimoToque < quadroUltimaTrave ? DominioPES.ToqueTrave
            : ultTipo switch
            {
                "conduzindo" or "domínio" => DominioPES.ToquePosse,
                "passe" or "reposição do goleiro" => DominioPES.ToquePasse,
                "chute" => DominioPES.ToqueChute,
                "afastamento" => DominioPES.ToqueAfastamento,                                     // FUN_00f87cc0: 8 sem alvo (1 com alvo) [O]
                "espalmada" => DominioPES.ToqueGoleiro,
                "carrinho" or "desvio no corpo" or "bote" => DominioPES.ToqueDesvio,
                _ => DominioPES.ToqueNeutro,
            };
        int quadroUltimaTrave = -1;

        /// Estado 0xE: anda até a bola prevista e domina quando ela entra no alcance (FUN_00fa4470 -> FUN_00e253b0) [O mecanismo; ADAPTAÇÃO no alcance]
        bool Receber(Jogador p)
        {
            var c = p.Cond; Vector2 bp = B.Pos; float h = B.Altura, dist = Vector2.Distance(p.Pos, bp);
            float alcance = h <= 0.5f ? 0.6f : h <= 1.9f ? 0.45f : 0f;
            if (dist <= alcance) { c.EmRecepcao = false; Ganhar(p); return false; }   // false: a bola anda neste quadro pelo laço principal (FIX semente 8)
            if (dist > 2.5f) { c.EmRecepcao = false; B.Dono = null; return false; }
            int q = 1; while (q < 40 && B.AlturaPrevista(q) > 1.9f) q++;                                  // primeiro ponto ao alcance do corpo
            Vector2 alvo = B.Prevista(q);
            p.Mov = AngPts(p.Pos, alvo); p.Corpo = PipaVerse.FutebolPES.Ang.Girar(AngPts(p.Pos, bp), p.Corpo, 0x400);
            float dAlvo = Vector2.Distance(p.Pos, alvo);
            int alvoV = dAlvo < 0.3f ? 0 : Math.Min(p.FM.VDrib(), (int)(dAlvo / Math.Max(q, 1) * 65536f) + 0x200);
            p.V = LocomocaoPES.Acelera(p.V, alvoV, LocomocaoPES.NCpu(p.FM, p.V));
            Integrar(p);
            return false;                                                      // FIX 15/10: antes devolvia true e a bola ficava congelada (semente 8)
        }

        int DirecaoDrible(Jogador p)
        {
            if (p.Humano) return p.DirHumano.sqrMagnitude > 0.01f ? U16(Ang(Vector2.zero, p.DirHumano)) : p.Corpo;   // [HUMANO] ADAPTAÇÃO: conduz para onde o jogador aponta
            Vector2 gol = w.GolAdv(p.Time); var adv = AdvPerto(p);
            float a = Ang(p.Pos, gol), aAdv = Ang(p.Pos, adv.Pos), dAdv = Vector2.Distance(p.Pos, adv.Pos);
            switch (p.Ordem)
            {
                case Ordem.Proteger: case Ordem.Girar: a = Ang(adv.Pos, p.Pos); break;
                case Ordem.Seguranca:   // SAFETY: tira a bola da zona de perigo pela lateral, nunca para o próprio gol [I]
                    a = Ang(p.Pos, new Vector2(p.Pos.x + p.Time.S * 3f, Mathf.Sign(p.Pos.y + 0.01f) * w.W * 0.4f)); break;
                case Ordem.Costas: a = p.Frente + 180f; break;
                case Ordem.CortarParaDentro: a = Ang(p.Pos, new Vector2(gol.x, 0f)); break;
                default:
                    if (dAdv < 3f && Mathf.Abs(Mathf.DeltaAngle(a, aAdv)) < 45f) a += Mathf.DeltaAngle(aAdv, a) >= 0 ? 50f : -50f;  // passa pelo lado livre [ADAPTAÇÃO]
                    break;
            }
            Vector2 dv = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            // ADAPTAÇÃO: perto do próprio gol (8 m), tira a componente da condução que aponta para ele
            Vector2 golP = w.GolProprio(p.Time);
            if (Vector2.Distance(p.Pos, golP) < 8f && dv.x * p.Time.S < 0f) { dv.x = 0.2f * p.Time.S; if (Mathf.Abs(dv.y) < 0.3f) dv.y = Mathf.Sign(p.Pos.y + 0.01f); }
            if (Mathf.Abs(p.Pos.y) > w.W / 2f - 1.5f && Mathf.Sign(dv.y) == Mathf.Sign(p.Pos.y)) dv.y = -0.3f * Mathf.Sign(p.Pos.y);   // não sai pela lateral
            if (Mathf.Abs(p.Pos.x) > w.L / 2f - 1f && Mathf.Sign(dv.x) == Mathf.Sign(p.Pos.x) && Mathf.Abs(p.Pos.y) > w.LarguraGol) dv.x = 0f;
            return U16(Ang(Vector2.zero, dv));
        }
        static float Ang(Vector2 de, Vector2 para) => Mathf.Atan2(para.y - de.y, para.x - de.x) * Mathf.Rad2Deg;

        Vector2 MiraGol(Jogador p)
        {   // canto mais longe do goleiro, 0,35 m para dentro da trave [ADAPTAÇÃO: a mira da CPU no PES não foi lida]
            Vector2 g = w.GolAdv(p.Time); var gk = w.Adv(p.Time).GK;
            float lado = gk.Pos.y > 0 ? -1f : 1f;
            if (p.Humano && Mathf.Abs(p.DirHumano.y) > 0.3f) lado = Mathf.Sign(p.DirHumano.y);   // [HUMANO] ADAPTAÇÃO: mira pelo lado que ele aponta
            return new Vector2(g.x, lado * (w.LarguraGol / 2f - 0.35f));
        }

        ChutePES.Toque Construir(Jogador p, Ordem o, out Tiro tipo)
        {
            var bp = B.Pos;
            var c = new ChutePES.Contexto
            {
                bola = Eb.Copia(), facing = (ushort)p.Corpo, dirMov = (ushort)p.Mov, vJog = p.V, espelho = p.FC.pePreferido,
                quadrosDesdeToque = Math.Min(w.Quadro - p.QuadroUltToque, 100),
                pressao = Vector2.Distance(AdvPerto(p).Pos, p.Pos) < 2f,
                p1c4 = (int)(Vector2.Distance(p.Pos + p.Vel * (8f / 60f), B.Prevista(8)) * 256f),
            };
            Vector2 alvo;
            switch (o)
            {
                case Ordem.Chute: case Ordem.ChuteVoleio: case Ordem.Cavadinha:
                {
                    alvo = MiraGol(p);
                    float dg = Vector2.Distance(bp, alvo), dgk = Vector2.Distance(bp, w.Adv(p.Time).GK.Pos);
                    c.mira = (ushort)AngPts(bp, alvo); c.distAlvo = (int)(dg * 256f);
                    c.distGol2 = (int)Math.Min((double)Mathf.Min(dg, dgk) * 256.0 * Mathf.Min(dg, dgk) * 256.0, int.MaxValue);
                    c.barra = p.Humano && p.BarraHumano >= 0 ? p.BarraHumano : ChutePES.BarraCpu(p.FC, ContextoBarra(p, bp));   // [HUMANO] barra segurada pelo jogador   // FUN_00fb8020 [O] (fad240: jog+0xA7 = fb8020() na CPU)
                    tipo = Tiro.Chute;
                    return o == Ordem.Cavadinha ? ChutePES.Cavadinha(p.FC, c) : ChutePES.ChuteForte(p.FC, c);
                }
                case Ordem.Afastar:
                    alvo = new Vector2(p.Time.S * w.L * 0.3f, Mathf.Sign(p.Pos.y + 0.01f) * w.W * 0.3f);
                    c.mira = (ushort)AngPts(bp, alvo); c.distAlvo = (int)(Vector2.Distance(bp, alvo) * 256f);
                    tipo = Tiro.Afastar; return ChutePES.PasseAlto(p.FC, c);
                default:
                {
                    var r = p.AlvoJog ?? p.Time.Linha.Where(x => x != p).OrderBy(x => Vector2.Distance(x.Pos, p.Pos)).First();
                    if (o == Ordem.EnfiadaAlta)
                    {   // subtipo 7: o ramo de FUN_00fffde0 para 1/3/4/7/10/0xF não foi portado; usa o ponto de decisão
                        // da enfiada alta de FUN_00da16e0 (receptor + 2,5 / 6 m na direção do movimento) [O ponto; I como alvo]
                        Vector2 dm = r.Vel.sqrMagnitude > 0.5f ? r.Vel.normalized : new Vector2(p.Time.S, 0);
                        alvo = r.Pos + dm * ((r.Vel.magnitude > 1f ? 6f : 2.5f) * w.K);
                    }
                    else
                    {   // rasteiro (0), tabela (0) e enfiada rasteira (2): FUN_00fffde0 da CPU [O]
                        if (!p.TemAlvoPasseCalc) { p.AlvoPasseCalc = AlvoPasseCpu(p, r, o == Ordem.Enfiada); p.TemAlvoPasseCalc = true; }
                        alvo = p.AlvoPasseCalc;
                    }
                    c.mira = (ushort)AngPts(bp, alvo); c.distAlvo = (int)(Vector2.Distance(bp, alvo) * 256f);
                    tipo = Tiro.Passe;
                    return o == Ordem.EnfiadaAlta ? ChutePES.PasseAlto(p.FC, c, true) : ChutePES.PasseRasteiro(p.FC, c, o == Ordem.Enfiada);
                }
            }
        }


        // =============================================================================
        //  ALVO DO PASSE DA CPU — FUN_00fffde0 (chamada por FUN_01004e70 no início do passe) [O salvo indicação]
        //  Subtipo 0 (rasteiro) com jog+0xa0 != 0 (CPU), asm 0x1000127–0x1000409; subtipo 2/9 (enfiada rasteira)
        //  a menos de 12 m: 0x1000xxx (decompilado l.1238–1262); a 12 m ou mais a enfiada usa o caminho do subtipo 0.
        //  "lead" = q − rand((99 − E)·q/100) quadros da velocidade do receptor (jog+0x1e0/+0x1e8 = u por quadro),
        //  q = 28 (0x1C), ou 40 + |corpo − dir. à bola|/4096 (subtipo 0) /3072 (subtipo 2) se o receptor passa de 0x1C00.
        //  E = entrosamento do par (FUN_012d0c90) + 1.  Distâncias de corpo sem escala; as de campo × K/KG (ADAPTAÇÃO).
        // =============================================================================
        Vector2 AlvoPasseCpu(Jogador p, Jogador r, bool enfiada)
        {
            float distPR = Vector2.Distance(p.Pos, r.Pos);
            Vector2 velQ = r.Vel * (1f / 60f);                                       // m por quadro
            int u21 = Math.Max(1, r.Time.Entrosamento + 1);
            int angBola = AngPts(r.Pos, B.Prevista(2));                         // jog+0xbe = direção à bola prevista 2 q [O]
            int giro = PipaVerse.FutebolPES.Ang.Dif(r.Corpo, angBola);
            var cA = PerseguidorAdv(p.Time);                                    // DAT_01a2ac8c[time adversário] [O tabela; I = 1º perseguidor]
            if (enfiada && distPR < 12f)
            {
                int q = r.V > 0x1C00 ? giro / 0xC00 + 0x28 : 0x1C;
                int f = q - R((99 - u21) * q / 100);
                Vector2 pt = r.Pos + velQ * f;
                float d2p = (cA.Pos - pt).sqrMagnitude, d2r = (cA.Pos - r.Pos).sqrMagnitude;
                int dm = PipaVerse.FutebolPES.Ang.Dif(r.Mov, angBola) >> 8;
                if (d2p <= 4f && d2p <= d2r && (r.V < 0x1481 || dm < 0x20 || dm > 0x60) && r.V < 0x1800) return LimiteGol(p, r.Pos + velQ * (f * 0.5f));
                return LimiteGol(p, pt);
            }
            // subtipo 0 da CPU
            bool paradoMarcado = r.V <= 0x1480 && (cA.Pos - r.Pos).sqrMagnitude < 4f
                                 && PipaVerse.FutebolPES.Ang.Dif(AngPts(r.Pos, w.GolAdv(r.Time)), AngPts(r.Pos, cA.Pos)) < 0x1800;   // bVar8
            int off = PipaVerse.FutebolPES.Ang.Dif(AngPts(p.Pos, r.Pos), p.Corpo);         // |jog+0xd8[receptor] − jog+0x1da| (1da ≈ corpo [I])
            if (off >= 0x1800 && off <= 0x6800)
            {
                float sx = p.Time.S * p.Pos.x;                                  // FUN_00e0dd50: faixa do campo do passador [I limites]
                float raio = sx < -w.L / 6f ? 6f : sx < w.L / 6f ? 4f : 2f;     // 1536 / 1024 / 512 u [O valores]
                int intencao = Vector2.Distance(r.Alvo, r.Pos) > 0.1f ? AngPts(r.Pos, r.Alvo) : r.Corpo;   // jog+0x1da do receptor [I]
                if (AdvNoCone(r, intencao, 0x1800, raio * raio, 0f) && !AdvNoCone(r, AngPts(r.Pos, p.Pos), 0x2000, 25f, 0f)
                    && r.Time.S * r.Pos.x > -(w.L / 2f - 4f * w.K))              // −12441 u = 4 m antes da própria linha
                {
                    if (paradoMarcado) return LimiteGol(p, r.Pos + Dir(intencao + 0x8000) * 3f);     // 0x300 para trás [O]
                    int aAlvo = Vector2.Distance(r.Alvo, r.Pos) > 0.1f ? AngPts(r.Pos, r.Alvo) : r.Corpo;
                    if (Vector2.Distance(r.Alvo, r.Pos) < 5f && PipaVerse.FutebolPES.Ang.Dif(aAlvo, intencao) > 0x4000) return LimiteGol(p, r.Alvo);
                    return LimiteGol(p, r.Pos + Dir(aAlvo) * 5f);                                         // 0x500 rumo ao alvo [O]
                }
            }
            int q0 = r.V > 0x1C00 ? (giro >> 12) + 0x28 : 0x1C;
            int f0 = q0 - R((99 - u21) * q0 / 100);
            return LimiteGol(p, r.Pos + velQ * f0);
        }
        int R(int n) => n <= 0 ? 0 : rnd.Next(n);                              // rand(n) (o PES usa FUN_004806f0; aqui o gerador do motor) [S]
        Jogador PerseguidorAdv(Time t)
        {
            var adv = w.Adv(t);
            return adv.Js.FirstOrDefault(j => j.Papel == Papel.Perseguidor1) ?? adv.Js.OrderBy(j => Vector2.Distance(j.Pos, B.Pos)).First();
        }
        // FUN_00e10620 [O]: algum adversário de 'j' com r²min < d² < r²max dentro de ±(meia + folga) da direção;
        // folga 0x500 abaixo de 4 m, 0x300 até 8 m, 0 além.
        bool AdvNoCone(Jogador j, int dir, int meia, float r2max, float r2min)
        {
            foreach (var o in w.Adv(j.Time).Js)
            {
                float d2 = (o.Pos - j.Pos).sqrMagnitude;
                int folga = d2 >= 64f ? 0 : d2 < 16f ? 0x500 : 0x300;
                if (d2 > r2min && d2 < r2max && PipaVerse.FutebolPES.Ang.Dif(AngPts(j.Pos, o.Pos), dir) < meia + folga) return true;
            }
            return false;
        }
        // fim de FUN_00fffde0: com |z| < 1067 u o alvo não passa de 1 m antes da própria linha do gol (−13209 u) [O; × K/KG]
        Vector2 LimiteGol(Jogador p, Vector2 a)
        {
            float lim = w.L / 2f - 1f * w.K;
            if (Mathf.Abs(a.y) < 4.168f * w.KG && p.Time.S * a.x < -lim) a.x = -p.Time.S * lim;
            return a;
        }

        // Contexto da barra da CPU (FUN_00fb8020): distâncias reais (a física da bola não é escalada).
        ChutePES.ContextoBarraCpu ContextoBarra(Jogador p, Vector2 bp)
        {
            Vector2 gol = w.GolAdv(p.Time); var gk = w.Adv(p.Time).GK;
            int dx = (int)((bp.x - gol.x) * 256f), dz = (int)((bp.y - gol.y) * 256f);
            float dgk = Vector2.Distance(p.Pos, gk.Pos) * 256f, dgol = Vector2.Distance(p.Pos, gol) * 256f;
            int angGol = AngPts(p.Pos, gol);
            int movGk = gk.Vel.sqrMagnitude > 0.0001f ? AngPts(Vector2.zero, gk.Vel) : gk.Mov;
            return new ChutePES.ContextoBarraCpu
            {
                estado = 4, dist2GolBola = dx * dx + dz * dz, distGolU = (int)Math.Sqrt((double)dx * dx + (double)dz * dz),
                dist2Goleiro = (int)Math.Min(dgk * dgk, int.MaxValue), dist2GolJog = (uint)Math.Min(dgol * dgol, uint.MaxValue),
                angGol = (ushort)angGol, dirPretendida = (ushort)p.Corpo, corpo = (ushort)p.Corpo,
                goleiroAvancando = gk.V >= 0x1100 && PipaVerse.FutebolPES.Ang.Dif(angGol, movGk) >= 0x6000,   // estado 0x91 do GK [I]
                dirBola = (ushort)Eb.ang, angGoleiro = (ushort)AngPts(p.Pos, gk.Pos),
                corredorBloqueado = ia.CorredorBloqueado(p.Pos, p.Pos + Dir(Eb.ang) * Mathf.Max(1f, Vector2.Distance(p.Pos, gol))),
                nivel = ChutePES.NivelCpu(w.Dificuldade, p.FC), peFraco = false,   // o motor sempre chuta com o pé preferido [S]
                semHumano = !w.Todos.Any(j => j.Humano), jogadorDoCursor = false,
            };
        }

        void Golpe(Jogador p)
        {
            var o = p.OrdemPreparo; float dist = Vector2.Distance(p.Pos, B.Pos), h = B.Altura;
            if (B.Dono != p || dist > DistToque(p) + FOLGA_CONTATO || h > (o == Ordem.ChuteVoleio ? 1.6f : 0.6f)) { Est.Furadas++; p.Recarga = 10; Avisar(p, "furada"); return; }
            var t = Construir(p, o, out Tiro tipo);
            ChutePES.Aplicar(B.M, t, tipo == Tiro.Chute ? 4 : 5);
            Avisar(p, tipo == Tiro.Chute ? "chute" : tipo == Tiro.Passe ? "passe" : "afastar");   // [UNITY]
            B.Dono = null; B.UltimoToque = p; B.QuadroUltimoToque = w.Quadro; p.QuadroUltToque = w.Quadro; p.Recarga = 12;
            B.Invalidar(); CancelarDefesas();
            pend = tipo; pendTime = p.Time; pendNoAlvo = false; ultTipo = tipo == Tiro.Chute ? "chute" : tipo == Tiro.Passe ? "passe" : "afastamento";
            if (tipo == Tiro.Passe && p.AlvoJog != null)
            {   // jog+0xa5 (receptor) e jog+0x19c/+0x1a0 (alvo) do passador [O]
                B.Receptor = p.AlvoJog; passador = p;
                B.AlvoPasse = (o != Ordem.EnfiadaAlta && p.TemAlvoPasseCalc) ? p.AlvoPasseCalc : p.AlvoJog.Pos;
            }
            else B.Receptor = null;
            p.TemAlvoPasseCalc = false;
            if (tipo == Tiro.Chute)
            {
                Est.Chutes++;
                pendNoAlvo = CruzaNoGol(w.Adv(p.Time));
                if (pendNoAlvo) Est.ChutesNoAlvo++;
            }
            else if (tipo == Tiro.Passe) Est.PassesTentados++;
            else Est.Afastamentos++;
        }

        bool CruzaNoGol(Time defensor)
        {
            int s = defensor.S; float lx = -s * w.L / 2f;
            for (int q = 1; q < 224; q++)
            {
                Vector2 b = B.Prevista(q);
                if (s * b.x <= s * lx) return Mathf.Abs(b.y) < w.LarguraGol / 2f && B.AlturaPrevista(q) < w.AlturaGol;
            }
            return false;
        }

        // =============================================================================
        //  CONTATOS: domínio (DominioPES.Domina), disputa, goleiro com a mão
        // =============================================================================
        bool DentroDaArea(Jogador gk) => Mathf.Abs(gk.Pos.x - w.GolProprio(gk.Time).x) < 16.5f * w.K && Mathf.Abs(gk.Pos.y) < 20.16f * w.K;   // ADAPTAÇÃO

        void Contatos()
        {
            if (Eb.estado == 3) return;
            Vector2 bp = B.Pos; float h = B.Altura;
            var dono = B.Dono;
            if (dono != null && Vector2.Distance(dono.Pos, bp) > 2.5f && dono.Preparo == 0) { B.Dono = dono = null; }
            float alcance = h <= 0.5f ? 0.6f : h <= 1.9f ? 0.45f : 0f;
            Jogador cand = null; float melhor = float.MaxValue;
            foreach (var j in w.Todos)
            {
                if (j == dono || j.Recarga > 0 || j.Estado == EstadoJog.Caido) continue;
                if (dono != null && j.Time == dono.Time) continue;
                float r = alcance;
                if (j.Estado == EstadoJog.Carrinho && h <= 0.5f && j.QuadrosNoEstado < 40) r = 0.9f;
                bool maos = j.EhGoleiro && DentroDaArea(j) && h <= 2.3f && (B.UltimoToque == null || B.UltimoToque.Time != j.Time);
                if (maos) r = Mathf.Max(r, 0.9f);
                float d = Vector2.Distance(j.Pos, bp);
                if (d <= r && d < melhor) { melhor = d; cand = j; }
            }
            if (cand == null) return;
            var c = cand;
            bool maosC = c.EhGoleiro && DentroDaArea(c) && h <= 2.3f && (B.UltimoToque == null || B.UltimoToque.Time != c.Time);

            if (dono != null)
            {   // disputa no corpo a corpo: regra do Equilíbrio (FUN_01025390) [O]
                if (dono.F.Equilibrio > c.F.Equilibrio + 10 && dono.V <= 0x1100 && Vector2.Distance(dono.Pos, bp) <= melhor + 0.3f) return;
                if (c.Estado == EstadoJog.Carrinho) { Carrinho(c); return; }
                Est.PerdasNaDisputa++; dono.Preparo = 0; B.Dono = null;
            }
            if (maosC) { ResolverPendente(c, true); Avisar(c, "pegou"); Segurar(c); ia.GoleiroPegou(c); return; }
            if (B.Vel.magnitude > 22f)
            {   // bola forte demais para dominar: desvia no corpo [ADAPTAÇÃO]
                ResolverPendente(c, false);
                Eb.ang = (Eb.ang + 0x8000 + rnd.Next(-0x2800, 0x2800)) & 0xffff; Eb.vel = Eb.vel * 35 / 100; Eb.vy = -4 * 188; Eb.cont = 0; Eb.estado = 4;
                B.UltimoToque = c; c.Recarga = 10; B.Invalidar(); CancelarDefesas(); ultTipo = "desvio no corpo"; Avisar(c, "desvio");
                return;
            }
            if (c.Estado == EstadoJog.Carrinho) { Carrinho(c); return; }
            Ganhar(c);
        }

        void Carrinho(Jogador c)
        {
            ResolverPendente(c, false);
            var ctx = Ctx(c);
            var t = ChutePES.ToqueConducao(c.FC, ctx, (ushort)((c.Mov + rnd.Next(-0x1800, 0x1800)) & 0xffff), 0x1600);
            ChutePES.Aplicar(B.M, t, 5);
            Avisar(c, "carrinho"); ultTipo = "carrinho"; B.Dono = null; B.UltimoToque = c; c.Recarga = 30; Est.Carrinhos++; B.Invalidar(); CancelarDefesas();
        }

        ChutePES.Contexto Ctx(Jogador j) => new ChutePES.Contexto
        { bola = Eb.Copia(), facing = (ushort)j.Corpo, dirMov = (ushort)j.Mov, vJog = j.V, espelho = j.FC.pePreferido };

        void Ganhar(Jogador c)
        {
            ResolverPendente(c, false);
            var parte = DominioPES.ParteDoCorpo(c.FM, Eb.y);
            if (parte == DominioPES.Parte.Nenhuma) return;
            int clipe = parte == DominioPES.Parte.Pe ? 0x637 : DominioPES.EscolheAereo(B.Altura);
            var adv = AdvPerto(c); bool adv2 = Vector2.Distance(adv.Pos, c.Pos) < 2f;
            int dirDes = adv2 ? AngPts(adv.Pos, c.Pos) : AngPts(c.Pos, w.GolAdv(c.Time));
            if (Vector2.Distance(c.Pos, w.GolProprio(c.Time)) < 8f && Dir(dirDes).x * c.Time.S < 0f)          // ADAPTAÇÃO: não domina para o próprio gol
                dirDes = AngPts(c.Pos, new Vector2(c.Pos.x + c.Time.S * 2f, Mathf.Sign(c.Pos.y + 0.01f) * w.W * 0.4f));
            int t = Math.Max(1, Math.Min(48, w.Quadro - B.QuadroUltimoToque));
            var s = DominioPES.Domina(c.FM, clipe, c.V, Eb, dirDes, t, adv2, false, rnd);
            Eb.vel = s.vel; Eb.ang = s.ang & 0xffff; Eb.vy = -s.alt * 188; Eb.spin = s.spin; Eb.cont = 0; Eb.estado = 4;
            B.Dono = c; B.UltimoToque = c; B.QuadroUltimoToque = w.Quadro; c.QuadroUltToque = w.Quadro;
            c.Cond.TempoMorto = s.tempoMorto; c.Cond.UltimoToqueMeu = true; c.Preparo = 0;
            Est.Dominios++; B.Invalidar(); CancelarDefesas(); ultTipo = "domínio"; Avisar(c, "dominio", clipe);
        }

        void ResolverPendente(Jogador quem, bool goleiroComMao)
        {
            if (pend == Tiro.Passe || pend == Tiro.Reposicao)
            {
                if (quem.Time == pendTime) Est.PassesCertos++; else Est.PassesErrados++;
            }
            else if (pend == Tiro.Chute && quem.Time != pendTime)
            {
                if (quem.EhGoleiro && pendNoAlvo) Est.DefesasGoleiro++;
                else Est.ChutesBloqueados++;
            }
            pend = Tiro.Nenhum;
        }

        // =============================================================================
        //  DEFESA DO GOLEIRO (plano feito pela IA em TentarDefesa)
        // =============================================================================
        void CancelarDefesas() { foreach (var t in new[] { w.A, w.B }) { var g = t.GK; if (g.EstadoGK == EstadoGK.Defesa) g.EstadoGK = EstadoGK.Posicao; g.DefesaQuadro = 0; } }

        void Defesas()
        {
            foreach (var t in new[] { w.A, w.B })
            {
                var gk = t.GK;
                if (gk.EstadoGK != EstadoGK.Defesa || gk.DefesaQuadro != w.Quadro) continue;
                gk.EstadoGK = EstadoGK.Posicao;
                if (!gk.DefesaOk || B.Dono != null) continue;
                Vector2 bp = B.Pos;
                gk.Pos = Vector2.Lerp(gk.Pos, bp, 0.85f);                      // mergulho até a bola
                if (pend == Tiro.Chute) Est.DefesasGoleiro++;
                pend = Tiro.Nenhum;
                Avisar(gk, gk.DefesaAgarra ? "defesa_agarra" : "defesa_espalma");   // [UNITY]
                if (gk.DefesaAgarra) { Segurar(gk); ia.GoleiroPegou(gk); continue; }
                // espalma para o lado de fora (ADAPTAÇÃO: a direção da espalmada do PES não foi lida)
                int fora = AngPts(w.GolProprio(t), gk.Pos);
                int lado = bp.y >= 0 ? 0x2000 : -0x2000;
                Eb.ang = (fora + lado + rnd.Next(-0x800, 0x800)) & 0xffff; Eb.vel = Eb.vel * 35 / 100; Eb.vy = -6 * 188; Eb.spin = 0; Eb.cont = 0; Eb.estado = 4;
                B.UltimoToque = gk; gk.Recarga = 20; B.Invalidar(); ultTipo = "espalmada";
            }
        }

        // =============================================================================
        //  SAÍDAS: gol, lateral, linha de fundo. Gol = MundoBola.Gol (FUN_00e3c3e0: bola inteira além da linha,
        //  tendo entrado pela boca, modo 1 de FUN_00e2a080) com a trave/travessão/rede do PES na medida do golzinho.
        // =============================================================================
        void Saidas()
        {
            if (Eb.estado == 3) return;                                       // bola na mão do goleiro não "sai"
            Vector2 bp = B.Pos; float h = B.Altura, r = 0.11f;
            bool gol = B.M.Gol;
            bool fundo = !gol && B.M.modo != 1 && Mathf.Abs(bp.x) > w.L / 2f + r, lateral = !gol && Mathf.Abs(bp.y) > w.W / 2f + r;
            if (!gol && !fundo && !lateral) return;
            if (gol)
            {
                var marcou = bp.x > 0 ? (w.A.S > 0 ? w.A : w.B) : (w.A.S < 0 ? w.A : w.B);
                Est.Gols[marcou == w.A ? 0 : 1]++;
                string orig = (B.UltimoToque != null && B.UltimoToque.Time != marcou) ? "contra (" + ultTipo + ")" : ultTipo;
                Est.OrigemGols[orig] = (Est.OrigemGols.TryGetValue(orig, out int n) ? n : 0) + 1;
                if (Depurar) { var u = B.UltimoToque; System.Console.WriteLine($"  GOL q{w.Quadro}: último toque {(u == null ? "-" : (u.EhGoleiro ? "GK" : "linha") + " do time " + (u.Time == w.A ? "A" : "B") + " ordem " + u.Ordem + " papel " + u.Papel + " pos " + u.Pos.x.ToString("F1") + "," + u.Pos.y.ToString("F1"))} estado {w.Estado} bola h={B.Altura:F2}"); }
                pend = Tiro.Nenhum;
                Avisar(B.UltimoToque, marcou == w.A ? "gol_A" : "gol_B");   // [UNITY]
                ia.Gol(marcou);
            }
            else
            {
                if (pend == Tiro.Chute) Est.ChutesFora++;
                else if (pend == Tiro.Passe || pend == Tiro.Reposicao) { Est.PassesErrados++; Est.PassesParaFora++; }
                pend = Tiro.Nenhum;
                ia.BolaSaiu(bp, B.UltimoToque ?? w.A.Js[0]);
                if (w.Estado == EstadoJogo.Lateral) Est.Laterais++; else if (w.Estado == EstadoJogo.Escanteio) Est.Escanteios++; else Est.TirosDeMeta++;
            }
            B.Dono = null; ColocarBola(bp); CancelarDefesas();
            foreach (var j in w.Todos) { j.Preparo = 0; j.V = 0; }
        }

        // =============================================================================
        //  Serviços chamados pela IA
        // =============================================================================
        public void ColocarBola(Vector2 p)
        {
            var m = B.M; var b = m.b;
            b.x = p.x * 256f; b.z = p.y * 256f; b.y = -28f; b.vel = b.vy = b.spin = b.cont = 0; b.estado = 0;
            m.px = b.x; m.py = b.y; m.pz = b.z; m.modo = 0; m.cruzouLinha = 0;
            B.Dono = null; B.Receptor = null; B.Invalidar();
        }
        public void DarPosse(Jogador j)
        {
            B.Dono = j; B.UltimoToque = j; B.QuadroUltimoToque = w.Quadro;
            j.Cond.TempoMorto = 0; j.Cond.UltimoToqueMeu = true; j.Preparo = 0; j.Recarga = 0;
        }
        public void Segurar(Jogador gk) { B.Dono = gk; B.UltimoToque = gk; Eb.estado = 3; Eb.vel = Eb.vy = Eb.spin = 0; PrenderNaMao(gk); CancelarDefesas(); }
        void PrenderNaMao(Jogador gk)
        {
            Vector2 p = gk.Pos + Dir(gk.Corpo) * 0.3f;
            p.x = Mathf.Clamp(p.x, -w.L / 2f + 0.3f, w.L / 2f - 0.3f);       // segura dentro do campo
            Eb.x = p.x * 256f; Eb.z = p.y * 256f; Eb.y = -28f - 230f;  // ~0,9 m de altura
            B.M.px = Eb.x; B.M.py = Eb.y; B.M.pz = Eb.z;
        }
        public void SoltarNoPe(Jogador gk)
        {   // 0x91: solta a bola (0x5D2) e joga com o pé [O]
            gk.Corpo = gk.Mov = AngPts(gk.Pos, w.GolAdv(gk.Time));        // vira para o campo antes de soltar [ADAPTAÇÃO]
            ColocarBola(gk.Pos + Dir(gk.Corpo) * 0.4f); DarPosse(gk); Est.Reposicoes++; Avisar(gk, "soltar");
        }
        /// MundoBola.Chutar (BolaPES.cs) — usado nas reposições do goleiro (velocidades do f161f0/f19d30 calculadas na IA)
        public void ChutarMs(Jogador de, Vector2 vh, float vyCima, float spinMs, Tiro tipo)
        {
            if (Eb.estado == 3) { Vector2 p = de.Pos + vh.normalized * 0.4f; Eb.x = p.x * 256f; Eb.z = p.y * 256f; Eb.y = -28f - 128f; }
            B.M.px = Eb.x; B.M.py = Eb.y; B.M.pz = Eb.z;
            B.M.Chutar(vh.x, vyCima, vh.y, spinMs);
            B.Dono = null; B.UltimoToque = de; B.QuadroUltimoToque = w.Quadro; de.Recarga = 15; B.Invalidar();
            pend = tipo; pendTime = de.Time; ultTipo = "reposição do goleiro"; Avisar(de, "reposicao");
            if (tipo == Tiro.Reposicao) { Est.Reposicoes++; Est.PassesTentados++; }
        }
        /// Bote certo: ChutePES.ToqueConducao do defensor, para o lado oposto ao portador
        public void Cutucar(Jogador d, Jogador p)
        {
            int dir = (AngPts(p.Pos, B.Pos) + rnd.Next(-0x1800, 0x1800)) & 0xffff;
            var t = ChutePES.ToqueConducao(d.FC, Ctx(d), (ushort)dir, 0x1A00);
            ChutePES.Aplicar(B.M, t, 5);
            B.Dono = null; B.UltimoToque = d; B.QuadroUltimoToque = w.Quadro; d.Recarga = 6; p.Preparo = 0;
            pend = Tiro.Nenhum; Est.Desarmes++; B.Invalidar(); CancelarDefesas(); ultTipo = "bote"; Avisar(d, "bote");
        }
    }
}
