// [UNITY] Gerado por tools/futebol_pes_unity/portar.py a partir de C:\tools\pes\work_ia\PeladaIA_PES.cs (versão de 15/10 09:32). NÃO editar aqui:
//         mude o original e rode o portar.py de novo.
// versão 2026-10-15 regras PES
// =====================================================================================
//  PeladaIA_PES.cs  —  IA de pelada 3 contra 3 (2 de linha + 1 goleiro-linha por time)
//  Regras tiradas da engenharia reversa ESTÁTICA do PES 2013 (pes2013_dec.exe).
//  Relatório: C:\tools\pes\relatorios\ia_goleiro.md (seções 1–4 e "Pendências fechadas").
//
//  Legenda nos comentários:
//    [O]  observado no código (literal ou fluxo lido)        — endereço da função ao lado
//    [I]  inferido pelo uso
//    ADAPTAÇÃO  regra criada para o campinho pequeno / 3x3 (não existe no PES)
//  15/10: saíram as regras inventadas de "quem vai na bola" (ponto alcançável a 6 m/s e +10 m para quem
//  acabou de tocar). Entraram: custo = distância à bola prevista DAT_01a2aa76 = 2 quadros [O FUN_00d9d130/
//  FUN_00df9260]; o receptor do passe é o 1º perseguidor do seu time [I]. Ver ia_goleiro.md §7.8.
//
//  Unidades: metros, graus, segundos.  PES: 256 u = 1 m, 0x10000 = 360°, 60 quadros/s,
//  velocidade 1092,3 u = 1 m/s.  O "quadro" desta IA é 1/60 s (FixedUpdate a 60 Hz).
//
//  Escala para o campinho (ADAPTAÇÃO):
//    * distâncias "de campo" (linha, marcação, 20 m, 28 m, alvo de corrida)  × Mundo.K  (= L/105)
//    * distâncias "de corpo" (1,5 m de proteção, 2,5 m de pressão, alcance de bote/goleiro) sem escala
//    * distâncias do goleiro ligadas ao gol (18 m, 6 m, 4,125 m, 24 m)          × Mundo.KG (= larguraGol/7,32)
//  Eixos: x = comprimento (gol próprio em x = -s·L/2), y = largura. s = sentido de ataque (±1).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PipaVerse.FutebolPES
{
    // ----------------------------------------------------------------------------------
    //  Ordens do portador: números do enum BPAI_ORDER do PES (ligação número→nome [I],
    //  ver relatório).  Só as que a pelada usa.
    // ----------------------------------------------------------------------------------
    public enum Ordem
    {
        Nenhuma = 0x00,          // BPAI_ORDER_NONE
        Chute = 0x01,            // SHOOT
        ChuteVoleio = 0x02,      // SHOOT_VOLLEY (bola acima de 1 m)
        Cavadinha = 0x06,        // SHOOT_LOOP (goleiro a ≥ 7 m da linha)
        Girar = 0x0b,            // 1º slot do bloco DRIBBLE_ISHIKI (gira/atrasa)
        Seguranca = 0x0f,        // DRIBBLE_ISHIKI_SAFETY [I]
        DribleFraco = 0x12,      // drible com atributo < 80
        Proteger = 0x15,         // DRIBBLE_ISHIKI_BALLKEEP [I]
        DribleForte = 0x16,      // drible com atributo ≥ 80
        Costas = 0x17,           // DRIBBLE_ISHIKI_BACK (direção + 180°)
        Tabela = 0x14,
        CortarParaDentro = 0x20, // DRIBBLE_ISHIKI_SIDE_TO_CENTER
        Passe = 0x2c,            // BPAI_ORDER_PASS (passe de saída / curto rasteiro)
        Enfiada = 0x34,          // THROUGHPASS
        EnfiadaAlta = 0x35,      // THROUGHPASS_FLY
        Afastar = 0x3c,          // CLEAR_KICK [I]
    }

    public enum EstadoJogo { Corrido, SaidaDeBola, Lateral, Escanteio, TiroDeMeta, GoleiroComBola, Gol }

    public enum Papel { Portador, Perseguidor1, Perseguidor2, Apoio, Goleiro }

    // Estados do jogador de linha (números do PES entre parênteses)
    public enum EstadoJog { Livre, Pressao /*0x0f*/, Bote /*0x0c*/, Carrinho /*0x0d*/, Caido, Desmarque /*tarefa 0x02*/, Marcando /*tarefa 0x0b*/, Linha /*tarefa 0x0c*/ }

    // Sub-modos da pressão (FUN_00f764a0 → jog+0x26c) [O números, I nomes]
    public enum ModoPressao { IrNaBola = 0x1000, Conter = 0x1004, ConterLonge = 0x1005, BolaSolta = 0x1007, Disputa = 0x1008, Dobrar = 0x1009, FecharPasse = 0x100d }

    // Estados do goleiro (0x81..0x95 no PES)
    public enum EstadoGK { Posicao /*0x82*/, Defesa /*0x87*/, SegurandoBola /*0x81*/, AndandoComBola /*0x95/0x10*/, ReposicaoMao /*0x92*/, ReposicaoPe /*0x94*/, SoltarEJogar /*0x91*/ }

    // ==================================================================================
    //  Dados mínimos (o projeto liga isto aos objetos reais da cena)
    // ==================================================================================
    // Nomes oficiais PT-BR por offset da ficha (jogador+0x5a8): C:/tools/pes/relatorios/atributos.md
    public class Ficha
    {
        public int ChutePrecisao = 70;     // +0x10 Chute (precisão)
        public int DriblePrecisao = 70;    // +0x0A Drible (precisão) — limiares 80/85/90 do drible [I qual byte]
        public int DominioDeBola = 70;     // +0x18 Domínio de bola (afastar < 80; chute de longe ≥ 90)
        public int Defesa = 70;            // +0x03 Defesa (carrinho bom ≥ 60; reação do marcador)
        public int Equilibrio = 70;        // +0x04 Equilíbrio (duelo de corpo, direito ao toque)
        public int HabilidadeGoleiro = 70; // +0x1B Habilidade de goleiro (atraso de reação, sub-modos de posição, r ≤ 6 m)
        public int AlturaCm = 180;         // +0x30 = altura − 148 cm (alcances (148+h)·K/180 do goleiro e do bote)
        public int TendenciaATQ = 1;       // +0x19 bits 0–1 Tendência ATQ (0–2): "estilo" (v·20+50) do goleiro e tempo segurando
        public int BitsChuteGK = 0;        // ficha+0x00 bits 10–11 (sem nome no mapa): 2/3 = clipe 0x5D3/0x5D4
        public bool CartaArremessoLongo;   // carta 0x51 GK Long Throw (ficha+0x1c bit 0x100000)
        // usados pelos motores (ChutePES / MovimentoPES)
        public int ForcaChute = 75;        // +0x11 Força do chute
        public int PasseCurtoPrecisao = 75;// +0x0C
        public int PasseCurtoVelocidade = 75; // +0x0D
        public int PasseLongoPrecisao = 70;// +0x0E
        public int PasseLongoVelocidade = 70; // +0x0F
        public int Efeito = 70;            // +0x14
        public int VelocidadeMaxima = 78;  // +0x06
        public int Explosao = 75;          // +0x09
        public int DribleVelocidade = 75;  // +0x0B
        public int Resposta = 75;          // +0x08
        public int PePreferido = 0;        // +0x00 bit 0
        public int AlturaMenos148 => AlturaCm - 148;
    }

    public class Jogador
    {
        public int Id; public Time Time; public Ficha F = new Ficha();
        public bool EhGoleiro; public bool Humano;
        public Vector2 DirHumano; public bool CorreHumano; public int BarraHumano = -1;   // [HUMANO] comando do jogador do Pipa Verse (direção, corrida, barra 0..128), lido pelo MotorPES — ADAPTAÇÃO
        public Vector2 Pos, Vel; public float Frente;  // Frente em graus (0 = +x)
        public Papel Papel; public EstadoJog Estado; public ModoPressao Modo;
        public EstadoGK EstadoGK;
        public float Custo; public bool IndoNaBola;
        public int QuadrosNoEstado;
        public Vector2 Alvo; public int Passo; // 0 andar,1 trote,2 corrida,3 sprint
        // tarefa de desmarque (FUN_0128de20)
        public int SubtipoCorrida; public int TimerTarefa; public int TimerDesvio; public int LadoDesvio;
        public float VelMax => 7.6f;           // sprint ~ 0x8B3/1092,3 [O movimentos.md]
        public float Speed => Vel.magnitude;
        public bool TemBola;                   // espelho de Bola.Dono == this (o motor atualiza)
        // ---- estado de execução (MotorPES) ----
        public FichaPES FM; public ChutePES.Jogador FC; public CondutorPES Cond;
        public int V, Corpo, Mov;              // velocidade (1092,27 = 1 m/s) e ângulos u16 do PES
        public int VelAlvoU = -1;              // teto pedido pela IA (conter), -1 = pelo Passo
        public Ordem Ordem; public Jogador AlvoJog;
        public Ordem OrdemPreparo; public int Preparo; // quadros até o contato do clipe de chute/passe
        public Vector2 AlvoPasseCalc; public bool TemAlvoPasseCalc; // jog+0x19c/+0x1a0 gravados por FUN_00fffde0 no início do passe [O]
        public int Recarga;                    // quadros sem poder tocar na bola (após chutar, cair, sofrer bote)
        public int QuadroUltToque = -9999;
        public int DefesaQuadro; public bool DefesaOk, DefesaAgarra; // plano de defesa do goleiro
        public bool CarrinhoTocou;
    }

    public class Time
    {
        public int S;                       // sentido de ataque ±1
        public List<Jogador> Js = new List<Jogador>();
        public Jogador GK => Js.First(j => j.EhGoleiro);
        public IEnumerable<Jogador> Linha => Js.Where(j => !j.EhGoleiro);
        public int Gols;
        public int TaticaReposicaoRapida = 50; // byte +0x79 dos dados táticos (0..100) [O]
        public float AjusteLinha01 = 0.5f;      // "Defensive line" do plano (+0x2009)   [O]
        public int Entrosamento = 49;           // byte por par de jogadores (FUN_012d0c90, registro+0x13c) [O uso];
                                                // valor 49 (+1 = 50, neutro do "(e·5 − 250)·4" do passe) [I]
        public bool TemPosse;
        public float LinhaDef;                  // x da linha defensiva suavizada
    }

    // Bola real: estado do PES (BolaPES.cs). Coordenadas da IA em metros: x = PES x/256, y = PES z/256.
    public class Bola
    {
        public MundoBola M = new MundoBola();
        public Jogador Dono;                 // quem conduz (ou o goleiro segurando: estado 3)
        public Jogador UltimoToque; public int QuadroUltimoToque;
        public Jogador Receptor; public Vector2 AlvoPasse;   // passe em andamento: jog+0xa5 do passador e jog+0x19c/+0x1a0 [O]
        public int Quadro;                   // quadro atual (o motor escreve)
        readonly EstadoBola[] traj = new EstadoBola[225]; int cacheQ = int.MinValue;
        public void Invalidar() { cacheQ = int.MinValue; }
        public Vector2 Pos => new Vector2(M.b.x / 256f, M.b.z / 256f);
        public float Altura => Mathf.Max(0f, (-M.b.y - 28f) / 256f);
        public Vector2 Vel
        {
            get
            {
                if (M.b.estado == 0 || M.b.estado == 3) return Vector2.zero;
                float v = (float)MundoBola.UParaMs(M.b.vel), a = -(M.b.ang & 0xffff) * 2f * 3.14159265f / 65536f;
                return new Vector2(v * Mathf.Cos(a), v * Mathf.Sin(a));
            }
        }
        void Cache()
        {
            if (cacheQ == Quadro) return;
            cacheQ = Quadro;
            var c = M.b.Copia(); var r = new RngPes(M.ctx.rng.b);
            traj[0] = c.Copia();
            for (int i = 1; i < traj.Length; i++) { if (c.estado != 3 && c.estado != 5) FisicaBola.Passo(c, r); traj[i] = c.Copia(); }
        }
        public Vector2 Prevista(int q) { Cache(); var e = traj[Mathf.Clamp(q, 0, 224)]; return new Vector2(e.x / 256f, e.z / 256f); }
        public float AlturaPrevista(int q) { Cache(); var e = traj[Mathf.Clamp(q, 0, 224)]; return Mathf.Max(0f, (-e.y - 28f) / 256f); }
        public bool NoChaoPrevisto(int q) { Cache(); return traj[Mathf.Clamp(q, 0, 224)].y == -28f; }
    }

    public class Mundo
    {
        public float L = 40f, W = 25f, LarguraGol = 3f, AlturaGol = 2f;
        public float K => L / 105f;             // ADAPTAÇÃO
        public float KG => LarguraGol / 7.32f;  // ADAPTAÇÃO
        public Time A, B; public Bola Bola = new Bola();
        public MotorPES Motor;                  // execução física (BolaPES/ChutePES/MovimentoPES)
        public int Quadro; public int Dificuldade = 3;   // 0..4 (FUN_00d91720) [O]
        public EstadoJogo Estado = EstadoJogo.SaidaDeBola;
        public Time TimeQueRepoe; public Vector2 PontoReposicao;
        public Time Adv(Time t) => t == A ? B : A;
        public Vector2 GolProprio(Time t) => new Vector2(-t.S * L / 2f, 0);
        public Vector2 GolAdv(Time t) => new Vector2(t.S * L / 2f, 0);
        public IEnumerable<Jogador> Todos => A.Js.Concat(B.Js);
    }

    // ==================================================================================
    //  A IA
    // ==================================================================================
    public class PeladaIA_PES
    {
        const float FPS = 60f;                                   // [O] DAT_01a2aa38 = 60
        readonly Mundo w; readonly System.Random rng = new System.Random(2013);
        public PeladaIA_PES(Mundo mundo) { w = mundo; }

        // -------- utilidades --------
        static float Ang(Vector2 de, Vector2 para) => Mathf.Atan2(para.y - de.y, para.x - de.x) * Mathf.Rad2Deg;
        static float Dif(float a, float b) => Mathf.Abs(Mathf.DeltaAngle(a, b));
        int Rand(int n) => rng.Next(n);                                   // FUN_004806f0 = rand(n) [O]
        bool Dado(int pct) => ((w.Quadro / 10) % 101) < pct;              // FUN_00ecacc0 [O]
        bool Humor(int pct) => ((w.Quadro / 600) % 101) < pct;            // FUN_00ecac90 [O]
        float D(Jogador a, Vector2 p) => Vector2.Distance(a.Pos, p);
        Jogador AdvMaisPerto(Jogador j) => w.Adv(j.Time).Js.OrderBy(o => D(o, j.Pos)).First();
        int AdvsNoRaio(Jogador j, float r) => w.Adv(j.Time).Js.Count(o => D(o, j.Pos) < r);
        float XAtaque(Jogador j) => j.Time.S * j.Pos.x;                   // "s·x" do PES

        // Tabela de dificuldade 0x14de7b8 (5 níveis × 32 bytes) [O]
        // byte[2] sprint de recuperação, [3] tabela de marcação, [7][8][9] refinamentos de marcação,
        // [10] dobra de marcação (só nível 4), float +0xc = 28/29,2/30/30,6/35 m (alcance do perseguidor).
        bool Flag(int idx)
        {
            int[][] t = {
                new[]{0,0,1,0,0,1,0,0,0,0,0},
                new[]{0,0,1,0,0,1,0,0,0,0,0},
                new[]{1,0,1,1,1,1,0,0,0,0,0},
                new[]{1,1,1,1,1,1,1,1,1,1,0},
                new[]{1,1,1,1,1,0,1,1,1,1,1}};
            return t[Mathf.Clamp(w.Dificuldade, 0, 4)][idx] != 0;
        }

        // ===============================================================================
        //  LAÇO PRINCIPAL — chamado a cada quadro (60 Hz)
        //  O PES reavalia a ordem do portador TODO quadro (FUN_00da9680 ← 0x125d850) [O];
        //  o "dado" muda a cada 10 quadros, as tarefas de marcação/desmarque vivem 60 quadros
        //  e são renovadas enquanto válidas [O].
        // ===============================================================================
        public void Tick()
        {
            w.Quadro++;
            foreach (var j in w.Todos) j.QuadrosNoEstado++;
            if (w.Estado != EstadoJogo.Corrido) { TickReinicio(); return; }

            foreach (var t in new[] { w.A, w.B })
            {
                t.TemPosse = w.Bola.Dono != null && w.Bola.Dono.Time == t;
                AtribuirPapeis(t);
                AtualizarLinhaDefensiva(t);
            }
            foreach (var j in w.Todos)
            {
                if (j.Humano)
                {   // [HUMANO] ADAPTAÇÃO: quem decide é o jogador; aqui só termina o bote/carrinho/queda dele pelo tempo do clipe (como TickPressao faz na CPU)
                    if ((j.Estado == EstadoJog.Bote || j.Estado == EstadoJog.Carrinho || j.Estado == EstadoJog.Caido) && j.QuadrosNoEstado > DuracaoAcao(j)) Mudar(j, EstadoJog.Livre);
                    continue;
                }
                if (j.EhGoleiro && (j.Papel == Papel.Goleiro || j.EstadoGK != EstadoGK.Posicao)) { TickGoleiro(j); continue; }
                switch (j.Papel)
                {
                    case Papel.Portador: TickPortador(j); break;
                    case Papel.Perseguidor1: TickPressao(j); break;
                    case Papel.Perseguidor2: TickCobertura(j); break;
                    case Papel.Apoio: TickDesmarque(j); break;
                }
            }
        }

        // ===============================================================================
        //  1) PAPÉIS — quem vai na bola  (FUN_00df9260 + FUN_00e05000) [O]
        // ===============================================================================
        void AtribuirPapeis(Time t)
        {
            Vector2 P = w.Bola.Prevista(PontoDisputavelQuadros());       // jog+0xc4 = distância à bola prevista 2 quadros [O FUN_00df9260]
            foreach (var j in t.Js)
            {
                float d = D(j, P);
                if (j.TemBola) d = 0;
                else if (j.IndoNaBola) d = d <= 4f ? d * 0.8f : d - 4f;      // bônus −20% / −4 m [O]
                if (j.Humano && !j.TemBola) d += 16f;                         // +16 m (0x1000)   [I]
                if (j.EhGoleiro && !j.TemBola) d += 16f * w.K;                // ADAPTAÇÃO: goleiro-linha só sai se for claramente o mais perto
                j.Custo = d;
            }
            var ord = t.Js.OrderBy(j => j.Custo).ToList();               // exatamente 2 perseguidores por time [O]
            // passe em andamento: o receptor (jog+0xa5 do passador, FUN_012f3810) é o 1º perseguidor do time do passe [I papel;
            // FUN_00e05000 não reescolhe os perseguidores na CPU × CPU (só com humano ou bVar17), então a escolha do PES aqui não foi lida]
            var rec = w.Bola.Dono == null ? w.Bola.Receptor : null;
            if (rec != null && rec.Time == t && ord.Remove(rec)) ord.Insert(0, rec);
            foreach (var j in t.Js) j.Papel = j.EhGoleiro ? Papel.Goleiro : Papel.Apoio;
            if (ord[0].TemBola) ord[0].Papel = Papel.Portador;
            else if (!t.TemPosse) { ord[0].Papel = Papel.Perseguidor1; ord[0].IndoNaBola = true; }
            if (!t.TemPosse && ord.Count > 1 && !ord[1].EhGoleiro) ord[1].Papel = Papel.Perseguidor2;
            foreach (var j in t.Js) if (j.Papel != Papel.Perseguidor1) j.IndoNaBola = false;
        }

        // DAT_01a2aa76 = 2: as constantes DAT_01a2aa74+i valem i quadros a 60 fps (FUN_00d9d130) [O, movimento_drible.md 11.1].
        // É o índice da previsão usado em jog+0xbe/+0xc4 (direção e distância até a bola) por FUN_00df9260.
        int PontoDisputavelQuadros() => 2;

        // ===============================================================================
        //  2) LINHA DEFENSIVA — FUN_00df4f90 [O] (escala K)
        // ===============================================================================
        void AtualizarLinhaDefensiva(Time t)
        {
            float k = w.K, s = t.S, bx = w.Bola.Pos.x, b = Mathf.Abs(bx) / k;   // trabalha em "metros PES"
            bool proprio = s * bx <= 0;
            float baseX = proprio ? -s * (10f + b / 2f) : -s * (10f - b / 2f) + s * b * 8f / 52.6f;
            float gap = proprio ? Mathf.Max(3f, 16f - b / 4f) : 8f;
            float l = (baseX - s * Mathf.Lerp(30f, 15f, t.AjusteLinha01)) * k;
            if (s * l > s * bx - gap * k) l = bx - s * gap * k;
            l = s * Mathf.Clamp(s * l, -(52.5f - 16.4f) * k, -5f * k);
            float gk = s * t.GK.Pos.x; l = s * Mathf.Max(s * l, gk + 4f * k);
            float novo = l, velho = t.LinhaDef;
            t.LinhaDef = (s * novo < s * velho) ? (7f * novo + velho) / 8f : (2f * novo + velho) / 3f;  // [O]
        }

        // ===============================================================================
        //  3) PORTADOR — cascata BpActionOrder (FUN_00da9680) [O]
        // ===============================================================================
        void TickPortador(Jogador p)
        {
            Ordem o = DecidirPortador(p, out Jogador alvo);
            Executar(p, o, alvo);
        }

        Ordem DecidirPortador(Jogador p, out Jogador alvo)
        {
            alvo = null;
            float k = w.K;
            Vector2 gol = w.GolAdv(p.Time);
            float dG = D(p, gol) / k, dO = D(p, w.GolProprio(p.Time)) / k;      // metros PES
            float aG = Ang(p.Pos, gol);
            float dir = Dif(Ang(Vector2.zero, p.Vel.sqrMagnitude > 0.01f ? p.Vel : new Vector2(Mathf.Cos(p.Frente * Mathf.Deg2Rad), Mathf.Sin(p.Frente * Mathf.Deg2Rad))), aG);
            float corpo = Dif(p.Frente, aG);
            int pressao = AdvsNoRaio(p, 2.5f);                                 // corpo: sem escala
            float perto = D(AdvMaisPerto(p), p.Pos);
            var gkAdv = w.Adv(p.Time).GK;

            // ---- CHUTE (FUN_00da5390) ----
            if (w.Bola.Altura > 1f && dG < 20f && dir <= 28f) return Ordem.ChuteVoleio;        // [O] bola acima de 1 m
            if (dG < 8f && dir <= 25f) return Ordem.Chute;                                      // [O]
            float gkFora = D(gkAdv, w.GolProprio(gkAdv.Time)) / w.KG;
            if (dG <= 20f && gkFora >= 7f && (p.F.ChutePrecisao >= 90 || Dado(20))) return Ordem.Cavadinha; // [O] 0xcc ≥ 7 m², atr ≥ 90 ou dado 20%
            if (corpo <= 78.75f || (p.F.ChutePrecisao >= 90 && corpo <= 101f))
            {
                if (dG < 10f && dir <= 67.5f) return Ordem.Chute;
                if (dG < 14f && GolNoPeBom(p)) return Ordem.Chute;
                if (dG <= 20f && D(gkAdv, p.Pos + p.Vel * (10 / FPS)) <= 4f * w.KG) return Ordem.Chute;
                if (dir <= 50.6f && dG <= 15f + 2f * p.F.ChutePrecisao / 100f) return Ordem.Chute;
                bool bloqueado = dir > 28f && AdvNoCone(p, aG, 45f, 1.125f);
                if (!bloqueado && dir <= 28f && dG < 20f + 4f * p.F.ChutePrecisao / 99f) return Ordem.Chute;
            }
            // ---- PERIGO / AFASTAR (FUN_00da4b80) ----
            if (dO < 14f && (perto < 3f || AdvNaFrente(p, 124f, 6f * k) || (perto < 4f && p.F.DominioDeBola < 80))) return Ordem.Afastar;
            if (dO < 20f && perto < 3f) return Ordem.Afastar;
            if (dO < 20f && perto < 4f) { alvo = EscolherPasse(p, pressao); if (alvo != null) return Ordem.Passe; }
            // ---- ENFIADA (FUN_00da16e0) ----
            alvo = EscolherEnfiada(p); if (alvo != null) return Ordem.Enfiada;
            // ---- PASSE CURTO (FUN_00dc8890) ----
            bool livreDeFrente = pressao < 2 && dG < 28f && dir <= 45f && corpo <= 67.5f;
            if (!livreDeFrente && !(dG > 32f && perto > 6f))
            { alvo = EscolherPasse(p, pressao); if (alvo != null) return Ordem.Passe; }
            // ---- DRIBLE (FUN_00da2340, padrão) ----
            if (perto <= 1.5f && p.Speed < 4.80f) return Ordem.Proteger;                       // 0x1480 = 4,8 m/s [O]
            if (corpo > 135f && !ConeLivre(p, aG, 45f, 3f) && p.F.DriblePrecisao < 85) return Ordem.Costas;
            if (dO < 20f) return Ordem.Seguranca;
            var col = p.Time.Linha.FirstOrDefault(c => c != p && D(c, p.Pos) < 10f * k && Dif(p.Frente, Ang(p.Pos, c.Pos)) <= 78.75f);
            if (col != null && perto > 4f) { alvo = col; return Ordem.Tabela; }
            if (p.F.DriblePrecisao >= 90 && perto > 2.5f && GolNoPeBom(p) && Mathf.Abs(p.Pos.y) > w.W * 0.3f && Dado(50)) return Ordem.CortarParaDentro;
            return p.F.DriblePrecisao >= 80 ? Ordem.DribleForte : Ordem.DribleFraco;
        }

        Jogador EscolherPasse(Jogador p, int pressao)
        {
            float k = w.K; Jogador melhor = null; float nota = float.MaxValue;
            Vector2 gol = w.GolAdv(p.Time);
            foreach (var r in p.Time.Js.Where(c => c != p))
            {
                float d = D(r, p.Pos) / k;
                if (d > (Dif(p.Frente, Ang(p.Pos, r.Pos)) <= 45f ? 28f : 22f)) continue;             // [O]
                if (Vector2.Distance(r.Pos + r.Vel * (16 / FPS), w.Bola.Pos) < 1.5f) continue;       // [O]
                float extra = pressao >= 2 ? 12f : (pressao == 0 ? 4f : 8f);
                if (D(r, gol) / k > D(p, gol) / k + extra) continue;                                  // [O]
                if (CorredorBloqueado(p.Pos, r.Pos)) continue;
                float n = pressao < 3 ? Dif(Ang(p.Pos, gol), Ang(p.Pos, r.Pos)) : D(r, w.Bola.Pos); // [O]
                if (n < nota) { nota = n; melhor = r; }
            }
            return melhor;
        }

        Jogador EscolherEnfiada(Jogador p)
        {
            Vector2 gol = w.GolAdv(p.Time);
            foreach (var r in p.Time.Linha.Where(c => c != p))
            {
                if (Dif(p.Frente, Ang(p.Pos, r.Pos)) > 78.75f) continue;
                if (Dif(Ang(p.Pos, gol), Ang(p.Pos, r.Pos)) > 56.25f) continue;
                bool correndoAoGol = r.Vel.sqrMagnitude > 1f && Dif(Ang(Vector2.zero, r.Vel), Ang(r.Pos, gol)) < 45f;
                Vector2 dirMov = r.Vel.sqrMagnitude > 0.01f ? r.Vel.normalized : (gol - r.Pos).normalized;
                Vector2 ponto = r.Pos + dirMov * ((correndoAoGol ? 6f : 2.5f) * w.K);                   // [O] 2,5 / 6 m
                if (!CorredorBloqueado(p.Pos, ponto)) return r;
            }
            return null;
        }

        // FUN_00fffc00 [O]
        public bool CorredorBloqueado(Vector2 de, Vector2 para)
        {
            float dP = Vector2.Distance(de, para), a = Ang(de, para);
            float larg = Mathf.Max(12f, dP / w.K + 2f) * 1.40625f;
            foreach (var o in w.Todos)
            {
                if (Vector2.Distance(o.Pos, de) < 0.01f) continue;
                if (o.Time.Js.Any(x => Vector2.Distance(x.Pos, de) < 0.01f)) continue;  // só adversários
                Vector2 op = o.Pos + o.Vel * (8 / FPS);
                float dO = Vector2.Distance(de, op);
                if (dO > dP + 0.125f) continue;
                float dev = Dif(Ang(de, op), a);
                if (dO < 5f ? (dev < 67.5f && dev <= larg + 11.25f) : dev <= larg) return true;
            }
            return false;
        }

        bool GolNoPeBom(Jogador p) => true; // pé preferido: ficha+0 bit0 (o projeto troca por p.PeEsquerdo)
        bool AdvNoCone(Jogador p, float ang, float meia, float raio) => w.Adv(p.Time).Js.Any(o => D(o, p.Pos) < raio && Dif(Ang(p.Pos, o.Pos), ang) <= meia);
        bool ConeLivre(Jogador p, float ang, float meia, float raio) => !AdvNoCone(p, ang, meia, raio);
        bool AdvNaFrente(Jogador p, float cone, float dist) => w.Adv(p.Time).Js.Any(o => D(o, p.Pos) < dist && Dif(p.Frente, Ang(p.Pos, o.Pos)) <= cone / 2f);

        void Executar(Jogador p, Ordem o, Jogador alvo)
        {
            // Aqui o projeto chama o sistema de chute/passe/condução (BolaPES.cs + clipes do movimentos.md §9).
            // Afastar = classe 0x80000; passe = 0x40000; enfiada = 0x10000; alto = 0x20000 [O FUN_00da9680].
            p.Ordem = o; p.AlvoJog = alvo;
            p.Alvo = alvo != null ? alvo.Pos : p.Pos + new Vector2(p.Time.S, 0) * 3f;
            // a execução (toque/chute/passe com as APIs do PES) fica no MotorPES
        }

        // ===============================================================================
        //  4) DEFESA SEM BOLA
        //     Perseguidor1 → estado 0x0f "pressão" (FUN_00f80f70 → FUN_00f7b080) [O]
        //     sub-modo por FUN_00f764a0; entrada (bote/bloqueio) FUN_00f715d0 → estado 0x0c;
        //     carrinho FUN_00f76d90 → estado 0x0d; clipe do bote FUN_00f28d80.
        // ===============================================================================
        void TickPressao(Jogador d)
        {
            var portador = w.Bola.Dono;
            if (d.Estado == EstadoJog.Bote || d.Estado == EstadoJog.Carrinho || d.Estado == EstadoJog.Caido)
            { if (d.QuadrosNoEstado > DuracaoAcao(d)) Mudar(d, EstadoJog.Pressao); return; }
            if (d.Estado != EstadoJog.Pressao) Mudar(d, EstadoJog.Pressao);

            // ---- sub-modo (FUN_00f764a0) ----
            if (portador == null) d.Modo = ModoPressao.BolaSolta;
            else
            {
                // reação: o marcador só "lê" a mudança de direção depois de 12 − 4·defesa/99 quadros [I literal O]
                int reacao = 12 - (Mathf.Min(d.F.Defesa, 99) * 4) / 99;
                bool reagiu = portador.QuadrosNoEstado >= reacao;
                bool dobrar = Flag(10) && w.Adv(portador.Time) == d.Time && d.Time.Linha.Count(x => x.Papel == Papel.Perseguidor1 || x.Papel == Papel.Perseguidor2) == 2
                              && Dif(Ang(portador.Pos, d.Pos), portador.Frente) < 22.5f;                    // dobra (0x1009) só nível 4 [O flag]
                d.Modo = !reagiu ? ModoPressao.IrNaBola : dobrar ? ModoPressao.Dobrar
                       : (d.Time.Js.Any(x => x.Humano) || w.Dificuldade >= 2) ? ModoPressao.Conter : ModoPressao.ConterLonge;
            }

            // ---- alvo e velocidade ----
            d.VelAlvoU = -1;
            if (d.Modo == ModoPressao.BolaSolta || d.Modo == ModoPressao.IrNaBola)
            {
                d.Alvo = portador != null ? portador.Pos + portador.Vel * (8 / FPS) : PontoDeInterceptacao(d); // 8 quadros à frente [O]; bola solta: ver abaixo
                d.Passo = PassoPorDistancia(D(d, d.Alvo), false);
            }
            else
            {
                // conter: fica entre o portador e o próprio gol, colado; velocidade de acompanhamento
                // v = min(110%·v_atual, 95%·v_máx), nunca abaixo de 0x1100 = 3,98 m/s [O FUN_00f7b080]
                Vector2 golP = w.GolProprio(d.Time);
                float dist = d.Modo == ModoPressao.Dobrar ? 1.0f : 1.6f;                                   // ADAPTAÇÃO (1,0–1,6 m)
                d.Alvo = portador.Pos + (golP - portador.Pos).normalized * dist;
                float v = Mathf.Max(Mathf.Min(d.Speed * 1.10f, d.VelMax * 0.95f), 3.98f);
                d.VelAlvoU = (int)(Mathf.Min(v, D(d, d.Alvo) * 4f) * 1092.27f);   // teto de velocidade (u) para o MotorPES
                d.Passo = 1;
            }

            // ---- carrinho para bloquear chute (FUN_00f76d90) ----
            if (TentarCarrinhoBloqueio(d)) return;
            // ---- carrinho para salvar a bola da lateral (FUN_00f616a0) ----
            if (TentarCarrinhoLateral(d)) return;
            // ---- bote (FUN_00f715d0 → FUN_00f28d80) ----
            if (portador != null) TentarBote(d, portador);
        }

        // Bola solta (15/10, sem a regra inventada dos 6 m/s):
        //  (o receptor do passe usa o mesmo ponto; mandá-lo ao alvo do passe jog+0x19c foi testado e piorou o passe
        //   certo de 65% para 57% em 40 partidas — e não há leitura no PES que mande o receptor para lá)
        //  * bola alta → 1º quadro da previsão (224 q, DAT_019eace0) em que a bola desce à altura de alcance
        //    (altura·0x160/0xB4 u, FUN_00e1f4a0 modo 3: a 1ª batida no chão é pulada) e só se o jogador chega a tempo:
        //    dist·256/(q+1) < sprint(+0x208) − 0x80 (FUN_00db33d0) [O];
        //  * senão → bola prevista DAT_01a2aa76 = 2 quadros (o ponto de jog+0xbe/+0xc4) [O ponto, I uso como alvo].
        public Vector2 PontoDeInterceptacao(Jogador d)
        {
            var b = w.Bola;
            float alcance = d.F.AlturaCm * (float)0x160 / 0xB4 / 256f;     // altura do centro da bola alcançável (m)
            int chao = 0;
            for (int q = 0; q < 224; q++)
            {
                bool noChao = b.NoChaoPrevisto(q);
                if (q != 0 && noChao) { if (++chao < 2) continue; }
                else if (b.AlturaPrevista(q) + 28f / 256f > alcance) continue;
                if (q == 0 && noChao) break;                                   // bola já rolando: ponto de 2 quadros
                Vector2 P = b.Prevista(q);
                int sprint = d.FM != null ? d.FM.Sprint() : (int)(d.VelMax * 1092.27f);
                if (D(d, P) * 256f * 256f / (q + 2) < sprint - 0x80) return P;
                break;
            }
            return b.Prevista(PontoDisputavelQuadros());
        }

        int DuracaoAcao(Jogador d) => d.Estado == EstadoJog.Carrinho ? 80 : d.Estado == EstadoJog.Caido ? 70 : 50; // clipes: bote 0,4–1,13 s; carrinho 1,23–1,40 s [O movimentos]

        // Passo de aproximação: >10 m corrida, >5 m trote, senão anda; sprint se >9 m e alvo nas costas [O FUN_00db7ad0]
        int PassoPorDistancia(float dist, bool alvoNasCostas)
        {
            float k = w.K;
            if (dist > 9f * k && alvoNasCostas && Flag(2)) return 3;   // byte[2] da dificuldade libera o sprint [O]
            return dist > 10f * k ? 2 : dist > 5f * k ? 1 : 0;
        }

        void TentarBote(Jogador d, Jogador p)
        {
            // Gates da CPU (FUN_00f76d90 / FUN_00f715d0) [O literais]:
            //  - jogador CPU (+0xa0 = 1) só tenta entrada com dificuldade ≥ 3; bola a > 3,5 m (0xc40000 u²) exige nível 4
            if (!d.Humano && w.Dificuldade < 3) { BoteSimples(d, p); return; }
            float distBola = Vector2.Distance(d.Pos, w.Bola.Pos);
            if (distBola > 3.5f && w.Dificuldade < 4) return;
            //  - a direção do defensor e a da bola precisam divergir mais de 33,75° (0x1800), senão "só acompanha"
            float angBola = w.Bola.Vel.sqrMagnitude > 0.01f ? Ang(Vector2.zero, w.Bola.Vel) : p.Frente;
            if (Dif(d.Frente, angBola) <= 33.75f) return;
            //  - desvio lateral da trajetória da bola até o pé ≤ 1,25 m (0x140) e bola ≤ 3,25 m (0xa9000 u²)
            float lateral = Mathf.Abs(Mathf.Sin(Dif(angBola + 180f, Ang(d.Pos, w.Bola.Pos)) * Mathf.Deg2Rad) * distBola);
            if (lateral > 1.25f || distBola > 3.25f) return;
            //  - bola baixa: abaixo de h(K) = (altura cm)·K/180 u  (K = 0xc0 → ~0,94 m para 1,80 m)
            float hMax = (148f + d.F.AlturaMenos148) * 0xc0 / 180f / 256f;
            if (w.Bola.Altura > hMax) return;
            //  - não entra se o portador está correndo para longe (> 135°) e mais rápido: perderia o lance [I]
            if (Dif(p.Frente, Ang(p.Pos, d.Pos)) > 135f && p.Speed > d.Speed) return;
            Mudar(d, EstadoJog.Bote);
            d.Alvo = w.Bola.Pos;
            ResolverBote(d, p);
        }

        /// [HUMANO] ADAPTAÇÃO: bote pedido pelo jogador (botão). Usa a entrada de FUN_00f715d0 (TentarBote, que já trata o humano);
        /// se a geometria não fecha e a bola está colada (< 1,15 m, baixa), vai no bote de botão (BoteSimples sem o dado).
        public void BoteHumano(Jogador d)
        {
            var p = w.Bola.Dono; if (p == null || p.Time == d.Time) return;
            if (d.Estado == EstadoJog.Bote || d.Estado == EstadoJog.Carrinho || d.Estado == EstadoJog.Caido) return;
            float dist = Vector2.Distance(d.Pos, w.Bola.Pos);
            TentarBote(d, p);
            if (d.Estado != EstadoJog.Bote && dist < 1.15f && w.Bola.Altura < 1.5f) { Mudar(d, EstadoJog.Bote); d.Alvo = w.Bola.Pos; ResolverBote(d, p); }
        }

        // Nível < 3: a CPU não usa a entrada de FUN_00f715d0; fica no bote "de botão" com distância curta [I]
        void BoteSimples(Jogador d, Jogador p)
        {
            float dist = Vector2.Distance(d.Pos, w.Bola.Pos);
            if (dist < 1.15f && w.Bola.Altura < 1.5f && Dado(30)) { Mudar(d, EstadoJog.Bote); ResolverBote(d, p); }  // 30% = ADAPTAÇÃO
        }

        // Clipe do bote (FUN_00f28d80) [O]: velocidade do defensor × distância à bola
        public static int ClipeBote(float vDef, float distBola)
        {
            if (vDef < 2.34f) return distBola >= 1f ? 0x41E : 0x788;       // 0xA00
            if (vDef < 6.10f) return distBola >= 1.15f ? 0x883 : 0x484;    // 0x1A00, 294,4 u
            return distBola >= 1f ? 0x894 : 0xD3;
        }

        // Resultado do bote. No PES o contato decide pelo clipe (pé no quadro 5/8 encostando na bola)
        // e pelo Equilíbrio (ficha+0x04: se o adversário > meu + 10, eu perco o direito ao toque — FUN_01025390 [O]).
        void ResolverBote(Jogador d, Jogador p)
        {
            bool alcanca = Vector2.Distance(d.Pos, w.Bola.Pos) <= 1.2f && w.Bola.Dono == p;   // alcance do pé no quadro de contato [I]
            if (!alcanca) { if (w.Motor != null) w.Motor.Est.BotesErrados++; return; }  // erra: só termina a animação
            if (p.F.Equilibrio > d.F.Equilibrio + 10 && p.Speed <= 3.98f && w.Bola.Altura < 1.5f) { if (w.Motor != null) w.Motor.Est.BotesErrados++; return; } // [O] regra do equilíbrio
            // Falta: a decisão fica no código do árbitro (demo\foul\*, não lido) [?].
            // ADAPTAÇÃO: falta se o defensor chega por trás (> 135° da frente do portador) e não tocou a bola antes
            bool porTras = Dif(p.Frente, Ang(p.Pos, d.Pos)) > 135f;
            if (porTras && Rand(100) < 40) { MarcarFalta(d, p); return; }
            w.Motor.Cutucar(d, p);                                                  // ChutePES.ToqueConducao para longe do portador
            p.Estado = EstadoJog.Caido; p.QuadrosNoEstado = 0; p.Recarga = 30;       // reação 0x6E6/0x17C [O clipes]
        }

        bool TentarCarrinhoBloqueio(Jogador d)
        {
            // FUN_00f76d90 [O]: chute indo para o gol: a bola prevista cruza a linha do próprio gol entre as
            // traves (|z| < 907 u = 3,54 m → ×KG), baixa (> −384 u = abaixo de 1,5 m), e o defensor está no caminho.
            if (!d.Humano && w.Dificuldade < 3) return false;                 // gate de dificuldade [O]
            if (w.Bola.Dono != null) return false;
            Vector2 golP = w.GolProprio(d.Time);
            for (int q = 4; q <= 40; q += 4)
            {
                Vector2 b = w.Bola.Prevista(q);
                if (d.Time.S * b.x < d.Time.S * golP.x + 0.1f && Mathf.Abs(b.y) < 3.54f * w.KG && w.Bola.AlturaPrevista(q) < 1.5f)
                {
                    float lateral = DistPontoSegmento(d.Pos, w.Bola.Pos, b);
                    if (lateral < 1.6f && Vector2.Distance(d.Pos, w.Bola.Pos) < 6f)   // alcance do carrinho [I]
                    { Mudar(d, EstadoJog.Carrinho); d.Alvo = Vector2.Lerp(w.Bola.Pos, b, 0.3f); return true; }
                }
            }
            return false;
        }

        bool TentarCarrinhoLateral(Jogador d)
        {
            // FUN_00f616a0 [O literais, I semântica]: bola prevista 16 quadros à frente baixa e indo além de
            // |y| ≥ 8473 u (33,1 m, a linha lateral é 8729 u) → carrinho para segurar a bola no campo.
            Vector2 b = w.Bola.Prevista(16);
            float meia = w.W / 2f;
            if (w.Bola.AlturaPrevista(16) < 0.47f && Mathf.Abs(b.y) >= meia * (8473f / 8729f) && Mathf.Abs(b.y) <= meia + 0.5f
                && Vector2.Distance(d.Pos, b) < 2.5f)
            { Mudar(d, EstadoJog.Carrinho); d.Alvo = b; return true; }
            return false;
        }

        static float DistPontoSegmento(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            return Vector2.Distance(p, a + ab * t);
        }

        // Perseguidor2 (o outro de linha sem bola): marca o atacante sem bola 2 m "do lado do gol" [O FUN_00db7ad0]
        void TickCobertura(Jogador d)
        {
            var advs = w.Adv(d.Time).Linha.Where(a => !a.TemBola).ToList();
            var a = advs.Where(x => D(d, x.Pos) < 20f * w.K).OrderBy(x => D(d, x.Pos)).FirstOrDefault();
            Vector2 golP = w.GolProprio(d.Time);
            if (a == null)
            {   // sem ninguém para marcar: fica na linha, entre bola e centro do gol [O FUN_00dbb000, adaptado a 1 jogador]
                d.Alvo = new Vector2(d.Time.LinhaDef, Mathf.Lerp(w.Bola.Pos.y, 0f, 0.5f));
            }
            else
            {
                Vector2 alvo = a.Pos + (golP - a.Pos).normalized * 2f * w.K;                 // 2 m do lado do gol
                if (Mathf.Abs(a.Pos.y) > w.W * 0.3f) alvo.x = a.Pos.x - d.Time.S * 3.5f * w.K; // lateral: −3,5 m em x
                alvo.x = d.Time.S * Mathf.Max(d.Time.S * alvo.x, d.Time.S * d.Time.LinhaDef);    // não recua além da linha [O]
                d.Alvo = alvo;
            }
            bool nasCostas = Dif(d.Frente, Ang(d.Pos, d.Alvo)) > 90f;
            d.Passo = PassoPorDistancia(D(d, d.Alvo), nasCostas);
            Mudar(d, EstadoJog.Marcando);
            // fecha linha de passe (0x100d) quando a bola está a > 3 m e há receptor previsto 48 quadros à frente [O FUN_00f764a0]
            var port = w.Bola.Dono;
            if (port != null && a != null && Vector2.Distance(d.Pos, w.Bola.Pos) > 3f)
            {
                Vector2 rec = a.Pos + a.Vel * (48 / FPS);
                if (Dif(Ang(port.Pos, rec), port.Frente) <= 45f || Dif(Ang(port.Pos, rec), Ang(port.Pos, a.Pos)) <= 67.5f)
                    d.Alvo = Vector2.Lerp(port.Pos, rec, 0.6f);   // ponto na linha de passe [I proporção]
            }
        }

        // ===============================================================================
        //  5) DESMARQUE — tarefa 0x02 (FUN_0128de20) [O fluxo]
        //     Subtipos: 1 profundidade no corredor, 2/5 diagonal para dentro, 3 por trás do portador,
        //     4 apoio (não passa do portador + 10 m), 6 abrir na ponta (|y| = 32,1 m).
        // ===============================================================================
        void TickDesmarque(Jogador j)
        {
            var p = w.Bola.Dono; if (p == null || p.Time != j.Time) { j.Alvo = j.Pos; return; }
            if (j.EhGoleiro) return;
            float k = w.K, s = j.Time.S, meia = w.W / 2f;
            float xJ = s * j.Pos.x, xP = s * p.Pos.x;
            if (j.Estado != EstadoJog.Desmarque) { Mudar(j, EstadoJog.Desmarque); j.SubtipoCorrida = EscolherSubtipo(j, p); j.TimerTarefa = 60; }

            // --- fim da corrida (return 1 do PES) ---
            bool fim = false;
            if (xJ > 10649f / 256f * k) fim = true;                                  // passou da marca do pênalti (41,6 m do meio)
            if (j.SubtipoCorrida == 3 && xJ > xP + 10f * k) fim = true;               // passou 10 m à frente do portador
            if (j.SubtipoCorrida == 1 && xJ < xP && Vector2.Distance(j.Pos, p.Pos) < 2.3f * k
                && Dif(j.Frente, Ang(j.Pos, p.Pos)) < 22.5f) fim = true;              // portador colado e de frente: não corre
            if (w.Bola.Vel.sqrMagnitude < 0.01f && D(j, w.Bola.Pos) > 30f * k) fim = true;
            if (--j.TimerTarefa <= 0) { if (!fim) j.TimerTarefa = 60; else { j.SubtipoCorrida = EscolherSubtipo(j, p); j.TimerTarefa = 60; } } // renova a cada 60 quadros

            // --- alvo em x: linha de impedimento prevista (ou a bola, se mais à frente) + 2 m [O] ---
            float linhaImp = LinhaImpedimentoAdv(j.Time);
            float xAlvo = Mathf.Max(linhaImp, s * w.Bola.Pos.x) + 2f * k;
            if (D(p, w.Bola.Pos) > 4f && !CorredorLivre(p.Pos, Ang(p.Pos, j.Pos), 56.25f, 5f) && xP < xJ) xAlvo = xJ + 4f * k; // [O] +1024 u
            if (xJ > linhaImp - 3f * k) xAlvo = linhaImp - (GoleiroSaindo(j.Time) ? 0.5f : 1f) * k;  // segura na linha [O] 128/256 u
            if (j.SubtipoCorrida == 4) xAlvo = Mathf.Min(xAlvo, xP + 10f * k);                          // apoio [O] +2560 u

            // --- alvo em y por subtipo ---
            float yAlvo = j.Pos.y;
            switch (j.SubtipoCorrida)
            {
                case 2: case 5: yAlvo = Mathf.Lerp(j.Pos.y, 0f, 0.40f); break;                           // [O] lerp(…,0,40)
                case 6: yAlvo = Mathf.Sign(j.Pos.y == 0 ? 1 : j.Pos.y) * meia * (8217f / 8729f); break;  // ponta [O] 8217 u
                case 3: break;
                default:
                    // desvio lateral para o lado livre: decidido a cada 2 s (120 quadros) [O param+0x30 = 2·60]
                    if (--j.TimerDesvio <= 0)
                    {
                        j.TimerDesvio = 120; j.LadoDesvio = 0;
                        if (xP < xJ - 5f * k && !CorredorLivre(j.Pos, Ang(j.Pos, w.GolAdv(j.Time)), 33.75f, 4f))
                            j.LadoDesvio = EspacoLivre(j, +1) ? +1 : EspacoLivre(j, -1) ? -1 : 0;
                    }
                    yAlvo += j.LadoDesvio * 5f * k;                                                        // [O] 1280 u
                    // aproximação lateral ao portador se estão a < 14 m em y: 10% da diferença [O]
                    float dy = j.Pos.y - p.Pos.y; if (Mathf.Abs(dy) < 14f * k) yAlvo += Mathf.Abs(dy) * 0.1f * Mathf.Sign(dy);
                    break;
            }
            // não ficar na linha do portador → bola: desvia 4 m [O 1024 u]
            if (Mathf.Abs(j.Pos.x - w.Bola.Pos.x) < 12f * k && Mathf.Abs(j.Pos.y - w.Bola.Pos.y) < 7f * k && Mathf.Abs(w.Bola.Pos.y - yAlvo) < 4f * k)
                yAlvo += Mathf.Sign(j.Pos.y - w.Bola.Pos.y + 0.001f) * 4f * k;
            yAlvo = Mathf.Clamp(yAlvo, -meia * (8473f / 8729f), meia * (8473f / 8729f));                    // |y| ≤ 33,1 m [O]

            Vector2 alvo = new Vector2(s * xAlvo, yAlvo);
            // colado atrás do portador (< 5 m em x, < 1,5 m em y): sai em ±45° [O 0x2000]
            if (xJ > xP - 5f * k && xJ < xP && Mathf.Abs(j.Pos.y - p.Pos.y) < 1.5f * k)
            { float a = Ang(j.Pos, alvo) + (Mathf.DeltaAngle(Ang(j.Pos, alvo), p.Frente) > 0 ? -45f : 45f); alvo = j.Pos + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * D(j, alvo); }
            if (D(j, alvo) < 1f) { j.Alvo = j.Pos; return; }                                                  // chegou (< 256 u) [O]
            j.Alvo = alvo;
            j.Passo = PassoPorDistancia(D(j, alvo), false);
            // pedir a bola (clipe 0x185) se o portador está de costas (> 135°): sorteio contra o atributo [O FUN_00f30ce0]
        }

        int EscolherSubtipo(Jogador j, Jogador p)
        {
            float k = w.K, meia = w.W / 2f;
            bool mesmoLado = Mathf.Sign(j.Pos.y) == Mathf.Sign(p.Pos.y) || Mathf.Abs(p.Pos.y) < 9.16f * k;
            float xJ = XAtaque(j), xP = XAtaque(p);
            // portador na ponta e colega por dentro → abrir/diagonal [O ramos do subtipo 1→2/6]
            if (!mesmoLado && xP > 36.2f * k && Mathf.Abs(p.Pos.y) > 9.16f * k) return 2;
            if (mesmoLado && Mathf.Abs(j.Pos.y) > Mathf.Abs(p.Pos.y) && Mathf.Abs(j.Pos.y - p.Pos.y) > 15f * k && xJ > xP) return 2;
            if (mesmoLado && Mathf.Abs(j.Pos.y) > 17.05f * k && Mathf.Abs(j.Pos.y) < 32.1f * k && Mathf.Abs(j.Pos.y - p.Pos.y) < 10f * k && Mathf.Abs(j.Pos.x - p.Pos.x) < 7f * k) return 6;
            if (xJ < xP - 5f * k) return 3;                                                // vem de trás: ultrapassa
            if (Vector2.Distance(j.Pos, p.Pos) > 15f * k) return 4;                         // longe: aproxima para apoio
            return 1;
        }

        float LinhaImpedimentoAdv(Time t)  // penúltimo defensor adversário (DAT_01a2acc8) [O], em "s·x"
        {
            var xs = w.Adv(t).Js.Select(o => t.S * o.Pos.x).OrderByDescending(v => v).ToList();
            return xs.Count > 1 ? Mathf.Max(xs[1], 0f) : 0f;   // ADAPTAÇÃO: pelada sem impedimento → use só como referência de profundidade
        }

        bool GoleiroSaindo(Time t) => D(w.Adv(t).GK, w.GolProprio(w.Adv(t))) > 4f * w.KG;
        bool CorredorLivre(Vector2 de, float ang, float meia, float rMax)
        {   // FUN_00e10620 [O]: bônus de +7° a < 4 m e +4,2° a < 8 m
            foreach (var o in w.Todos)
            {
                float d = Vector2.Distance(de, o.Pos); if (d < 0.05f || d >= rMax) continue;
                float bonus = d < 4f ? 7f : d < 8f ? 4.2f : 0f;
                if (Dif(Ang(de, o.Pos), ang) < meia + bonus) return false;
            }
            return true;
        }
        bool EspacoLivre(Jogador j, int lado) { Vector2 p = j.Pos + new Vector2(0, lado * 5f * w.K); return w.Adv(j.Time).Js.All(o => Vector2.Distance(o.Pos, p) > 4f); }

        // ===============================================================================
        //  6) GOLEIRO-LINHA
        // ===============================================================================
        void TickGoleiro(Jogador gk)
        {
            switch (gk.EstadoGK)
            {
                case EstadoGK.Posicao:
                    if (gk.TemBola && w.Bola.M.b.estado == 3) { EntrarComBola(gk); break; }
                    // sai do gol como jogador de linha se for o perseguidor natural (ADAPTAÇÃO do goleiro-linha)
                    gk.Alvo = PosGoleiro(gk);
                    TentarDefesa(gk);
                    break;
                case EstadoGK.SegurandoBola:
                case EstadoGK.AndandoComBola: TickGoleiroComBola(gk); break;
                case EstadoGK.ReposicaoMao: ReposicaoMao(gk); break;
                case EstadoGK.ReposicaoPe: ReposicaoPe(gk); break;
                case EstadoGK.SoltarEJogar:
                    w.Motor.SoltarNoPe(gk); gk.EstadoGK = EstadoGK.Posicao;
                    gk.Papel = Papel.Portador;   // vira jogador de linha com a bola nos pés (0x5D2) [O]
                    break;
            }
        }

        // Posição na linha (0xef3210 → 0xef8320 → 0xef7930 → 0xefc410) [O]
        Vector2 PosGoleiro(Jogador gk)
        {
            float kg = w.KG, s = gk.Time.S;
            Vector2 gol = w.GolProprio(gk.Time);
            float d = D(gk, w.Bola.Pos);
            if (d > 24f * kg) return gol + new Vector2(s * 0.40f, 0);
            float dth = Dif(gk.Frente, Ang(gk.Pos, w.Bola.Pos));
            float r = Mathf.Min(0.3f * d, 18f * kg) * (1f - Mathf.Min(dth, 90f) / 90f);
            r = (gk.F.HabilidadeGoleiro < 60 && r > 6f * kg) ? 6f * kg : Mathf.Max(r, 4.125f * kg);
            Vector2 ancora = gol + new Vector2(s * 0.15f, 0);
            var cond = w.Bola.Dono;
            Vector2 ameaca = cond != null ? w.Bola.Pos + (cond.Vel.sqrMagnitude > 0.01f ? cond.Vel.normalized : Vector2.zero) * (0.5f + cond.Speed * 1092.3f / 16f / 256f)
                                          : w.Bola.Prevista(PontoDisputavelQuadros());
            float frente = s > 0 ? 0f : 180f;
            float a = frente + Mathf.Clamp(Mathf.DeltaAngle(frente, Ang(ancora, ameaca)), -82.3f, 82.3f);
            bool advComBola = cond != null && cond.Time != gk.Time;
            float rx = r / 4f, ry = advComBola ? r / 2f : 0.9f * r;
            bool umContraUm = Vector2.Distance(ancora, ameaca) < 20f * kg && advComBola && Dif(Ang(ancora, ameaca), Ang(ancora, gk.Pos)) > 10f;
            if (umContraUm) rx = ry = Mathf.Clamp(0.9f * d, 2f, Vector2.Distance(ancora, ameaca) - 2f);
            Vector2 p = ancora + new Vector2(rx * Mathf.Cos(a * Mathf.Deg2Rad), ry * Mathf.Sin(a * Mathf.Deg2Rad));
            if (advComBola && Mathf.Abs(cond.Pos.y) > 3.67f * kg && Dif(cond.Frente, Ang(cond.Pos, gol)) <= 22f)
                p.y += Mathf.Sign(cond.Pos.y) * 0.5f;                                          // 1º pau [O]
            if (!gk.Humano) { p.x += (Rand(64) - 32) / 256f; p.y += (Rand(256) - 128) / 256f; } // ruído CPU [O]
            return p;
        }

        int AtrasoReacaoGK(int hab) => hab >= 95 ? -1 : hab >= 90 ? 0 : hab >= 80 ? 1 : hab >= 70 ? 2 : hab >= 60 ? 3 : 4; // Habilidade de goleiro (+0x1B) [O]

        void TentarDefesa(Jogador gk)
        {
            // gatilho: em <= 16 quadros a previsão cruza a linha entre as traves [O]
            if (gk.DefesaQuadro > w.Quadro || w.Bola.Dono != null) return;
            Vector2 gol = w.GolProprio(gk.Time); int s = gk.Time.S;
            for (int q = 1; q <= 16; q++)
            {
                Vector2 b = w.Bola.Prevista(q);
                if (s * b.x > s * gol.x) continue;
                if (Mathf.Abs(b.y) > w.LarguraGol / 2f || w.Bola.AlturaPrevista(q) > w.AlturaGol) return;   // vai para fora: deixa
                int util = q - 4 - AtrasoReacaoGK(gk.F.HabilidadeGoleiro);                                // [O ed1bd0: t <= atraso - 4 = sem tempo]
                // Alcance pelo tempo de mergulho: ADAPTAÇÃO (0,6 m parado + 4,5 m/s de mergulho), teto altura·3/180 [O (148+h)·3/180]
                Vector2 bq = w.Bola.Prevista(Mathf.Max(q - 1, 0));
                float alcance = Mathf.Min(0.6f + Mathf.Max(0, util) * 4.5f / FPS, gk.F.AlturaCm * 3f / 180f / 100f);
                float h = w.Bola.AlturaPrevista(q);
                float H(float K) => (148f + gk.F.AlturaMenos148) * K / 180f / 256f;
                bool deFrente = Dif(gk.Frente, Ang(gk.Pos, bq)) < 45f;
                bool forte = w.Bola.Vel.magnitude * 1092.3f >= 0x2000;                     // >= 7,5 m/s [O]
                gk.DefesaQuadro = w.Quadro + Mathf.Max(q - 1, 1);
                gk.DefesaOk = util > 0 && Vector2.Distance(gk.Pos, bq) <= alcance;
                gk.DefesaAgarra = deFrente && h < H(608) - gk.F.AlturaMenos148 / 8f / 256f - 0.125f && !forte;
                gk.EstadoGK = EstadoGK.Defesa;
                return;
            }
        }

        // ---------------- GOLEIRO COM A BOLA (0x81 → 0x95 → 0x92/0x94) ----------------
        public void GoleiroPegou(Jogador gk) => EntrarComBola(gk);
        void EntrarComBola(Jogador gk)
        {
            gk.EstadoGK = EstadoGK.SegurandoBola; gk.QuadrosNoEstado = 0;
            w.Motor.Segurar(gk);
            if (w.Estado == EstadoJogo.TiroDeMeta) { gk.EstadoGK = EstadoGK.SoltarEJogar; return; }   // DAT_01a2ad38 == 5 → 0x91 [O; semântica I]
            // reposição rápida: no 1º quadro, rand(100) < tática do time, goleiro perto da linha (|x| > 40,2 m → a < 12,3 m
            // da linha), de frente (≤ 67,5°) e com alvo válido → 0x92 [O FUN_00f19340]
            float k = w.K;
            bool pertoDaLinha = Mathf.Abs(gk.Pos.x) > (w.L / 2f - 12.3f * k);
            if (!gk.Humano && Rand(100) < gk.Time.TaticaReposicaoRapida && pertoDaLinha)
            {
                var alvo = AlvoReposicao(gk);
                if (alvo != null) { gk.Alvo = alvo.Pos; gk.EstadoGK = EstadoGK.ReposicaoMao; }
            }
        }

        void TickGoleiroComBola(Jogador gk)
        {
            float k = w.K; int s = gk.Time.S;
            // anda até x = −s·40,2 m (12,3 m da linha) [O 10288 u]; y pela metade, ou reto se o time está perdendo
            bool perdendo = gk.Time.Gols < w.Adv(gk.Time).Gols;
            Vector2 destino = new Vector2(-s * (w.L / 2f - 12.3f * k), perdendo ? gk.Pos.y : gk.Pos.y * 0.5f);
            if (w.Adv(gk.Time).Js.Any(o => D(o, gk.Pos) < 4f)) destino = gk.Pos;              // adversário a < 4 m: não avança [O 0x49800000]
            gk.Alvo = destino;
            gk.EstadoGK = D(gk, destino) > 1.5f ? EstadoGK.AndandoComBola : EstadoGK.SegurandoBola; // 0x180 u = 1,5 m [O]

            // tempo segurando: 2,0 s (Tendência ATQ ≥ 1, i.e. v·20+50 ≥ 70) ou 2,5 s; 0,5 s na situação de pressa [O FUN_00f17590]
            // espera curta só com a flag global DAT_01a2b4bc ligada, o time NÃO ganhando e o goleiro já adiantado
            // além da marca do pênalti (|x| < 41,6 m do meio); a flag não foi identificada — aqui = "perdendo" [I]
            float espera = gk.F.TendenciaATQ * 20 + 50 >= 70 ? 2.0f : 2.5f;
            if (perdendo && Mathf.Abs(gk.Pos.x) < (w.L / 2f - 10.9f * k)) espera = 0.5f;
            if (gk.QuadrosNoEstado < espera * FPS) return;
            // decisão mão × pé: rand(100) < tática OU dado 50% → mão (se houver alvo); senão chute (0x94) [O]
            if ((Rand(100) < gk.Time.TaticaReposicaoRapida || Dado(50)))
            {
                var alvo = AlvoReposicao(gk);
                if (alvo != null) { gk.Alvo = alvo.Pos; gk.EstadoGK = EstadoGK.ReposicaoMao; return; }
            }
            gk.EstadoGK = EstadoGK.ReposicaoPe;
        }

        // FUN_00f15450 → FUN_00f14ee0 (CPU) [O]
        Jogador AlvoReposicao(Jogador gk)
        {
            float k = w.K;
            if (Mathf.Abs(gk.Pos.x) < w.L / 2f - 16.3f * k) return null;        // só dentro da área (|x| ≥ 36,2 m) [O 9264 u]
            Jogador melhor = null; float notaMax = 0;
            int param2 = gk.Speed * 1092.3f > 0x1800 ? 2 : 0;                    // correndo (> 5,6 m/s) [O]
            foreach (var r in gk.Time.Linha)
            {
                float d = D(r, gk.Pos);
                if (d <= 4f * k || d > (2f * param2 + 34f) * k) continue;       // 4 m < d ≤ 34 m (+2 m·param2) [O]
                float dAdv = w.Adv(gk.Time).Js.Min(o => D(o, r.Pos));            // folga do receptor
                if (dAdv < 10f * k && dAdv < 1.3f * d) continue;                 // marcado: adversário a < 10 m e < 1,3·d [O]
                if (Dif(gk.Frente, Ang(gk.Pos, r.Pos)) >= 90f) continue;         // dentro de ±90° da frente [O 0x40<<8]
                float nota = dAdv * 100f;                                        // mais livre ganha [O]
                if (nota > notaMax) { notaMax = nota; melhor = r; }
            }
            return melhor;
        }

        // FUN_00f161f0 [O]: tipo de arremesso pela distância ao receptor previsto 24 quadros à frente
        void ReposicaoMao(Jogador gk)
        {
            float k = w.K;
            var r = gk.Time.Linha.OrderBy(x => D(x, gk.Alvo)).First();
            Vector2 alvo = r.Pos + r.Vel * (24 / FPS);
            float d = D(gk, alvo);
            bool dentro = Mathf.Abs(gk.Pos.x) >= w.L / 2f - 13.3f * k && Mathf.Abs(gk.Pos.y) <= 18.2f * w.KG;  // 10032/4648 u
            int clipe; float vMax;
            if (d > 30f * k && gk.F.CartaArremessoLongo && dentro) { clipe = 0x7D7; vMax = 19.9f; }
            else if (d <= 20f * k) { clipe = dentro ? 0x5D1 : 0x5D2; vMax = 16.9f; }       // rolando
            else { clipe = dentro ? 0x5B0 : 0x5B1; vMax = 18.75f; }                         // por cima
            // velocidade máxima passada ao solver: 0x4800/0x5000/0x5500 u/s (+0x500 por nível de corrida), mínimo 0x1100 [O]
            // backspin: rolando −(0x100+rand 0x200), longo −(0x300+rand 0x200) [O]
            float vMin = 3.98f;
            float v = Mathf.Clamp(Mathf.Sqrt(2f * 3.73f * d), vMin, vMax);                  // ADAPTAÇÃO: rolando com desaceleração ~3,7 m/s² (fisica_bola.md)
            LancarBola(gk, alvo, v, clipe >= 0x5B0 && clipe != 0x5D1 && clipe != 0x5D2);
            gk.EstadoGK = EstadoGK.Posicao; gk.TemBola = false;
        }

        // FUN_00f19d30 (0x94) [O]: chute com a bola na mão
        void ReposicaoPe(Jogador gk)
        {
            // direção: frente ± rand(16,9°); se há colega perto do ponto 12 m à frente (≤ 24 m) mira nele ± 5,6° [O]
            float dir = gk.Frente + (Rand(2) == 0 ? 1 : -1) * Rand(0xc00) * 360f / 65536f;
            var alvo = gk.Time.Linha.OrderBy(c => Vector2.Distance(c.Pos, w.GolProprio(gk.Time) + new Vector2(gk.Time.S * 12f * w.K, 0))).FirstOrDefault();
            if (alvo != null && D(alvo, gk.Pos) <= 24f * w.K) dir = Ang(gk.Pos, alvo.Pos) + (Rand(2) == 0 ? 1 : -1) * Rand(0x400) * 360f / 65536f;
            // velocidade: 27,78 m/s × (1 − rand ≤ 1/12); bits 10–11 = 3: 96%; backspin 2,3 m/s (bits = 3: 3,4 m/s) [O 0x7684]
            float v = 27.78f * (gk.F.BitsChuteGK == 3 ? 0.96f : 1f) * (1f - Rand(1000) / 12000f);
            v *= w.K;                                                                         // ADAPTAÇÃO: campinho
            Vector2 alvoP = gk.Pos + new Vector2(Mathf.Cos(dir * Mathf.Deg2Rad), Mathf.Sin(dir * Mathf.Deg2Rad)) * 10f;
            LancarBola(gk, alvoP, v, true);
            gk.EstadoGK = EstadoGK.Posicao; gk.TemBola = false;
        }

        void LancarBola(Jogador de, Vector2 alvo, float v, bool alta)
        {
            // MundoBola.Chutar (BolaPES.cs): por cima sai a ~24° (ADAPTAÇÃO); rolando sai rente com backspin pequeno
            Vector2 dirv = (alvo - de.Pos).normalized;
            float vh = alta ? v * 0.91f : v, vy = alta ? v * 0.41f : 0f;
            w.Motor.ChutarMs(de, new Vector2(dirv.x * vh, dirv.y * vh), vy, alta ? -0.9f : -0.4f, MotorPES.Tiro.Reposicao);
        }

        // ===============================================================================
        //  7) REINÍCIOS  (DAT_01a2ad38: FUN_010a0a10 / FUN_010a5490) [O tabela, I semântica]
        //     Pelada: regras do futebol simplificadas — ADAPTAÇÃO onde marcado.
        // ===============================================================================
        public void BolaSaiu(Vector2 onde, Jogador ultimoToque)
        {
            float meiaL = w.L / 2f, meiaW = w.W / 2f;
            Time cobra = w.Adv(ultimoToque.Time);
            w.TimeQueRepoe = cobra;
            if (Mathf.Abs(onde.y) > meiaW) { w.Estado = EstadoJogo.Lateral; w.PontoReposicao = new Vector2(onde.x, Mathf.Sign(onde.y) * meiaW); }
            else
            {
                bool linhaDoCobrador = Mathf.Sign(onde.x) == -cobra.S;              // saiu pela linha de fundo do time que cobra
                if (linhaDoCobrador) { w.Estado = EstadoJogo.TiroDeMeta; w.PontoReposicao = w.GolProprio(cobra) + new Vector2(cobra.S * 1.5f * w.KG, 0); }
                else { w.Estado = EstadoJogo.Escanteio; w.PontoReposicao = new Vector2(Mathf.Sign(onde.x) * meiaL, Mathf.Sign(onde.y) * meiaW); }
            }
            foreach (var j in w.Todos) { j.Estado = EstadoJog.Livre; j.QuadrosNoEstado = 0; }
        }

        public void Gol(Time marcou)
        {
            marcou.Gols++;
            w.Estado = EstadoJogo.SaidaDeBola; w.TimeQueRepoe = w.Adv(marcou);      // quem sofreu sai jogando (regra)
            w.PontoReposicao = Vector2.zero;
            foreach (var j in w.Todos) { j.Estado = EstadoJog.Livre; j.QuadrosNoEstado = 0; j.EstadoGK = EstadoGK.Posicao; }
        }

        void TickReinicio()
        {
            var t = w.TimeQueRepoe; if (t == null) { w.Estado = EstadoJogo.Corrido; return; }
            Jogador cobrador;
            switch (w.Estado)
            {
                case EstadoJogo.TiroDeMeta:
                    // goleiro-linha pega a bola, solta e joga (0x91 → 0x5D2) [O]; adversários a ≥ 4 m (ADAPTAÇÃO)
                    cobrador = t.GK; cobrador.Pos = w.PontoReposicao; w.Motor.ColocarBola(w.PontoReposicao); EntrarComBola(cobrador);
                    AfastarAdversarios(t, 4f);
                    w.Estado = EstadoJogo.Corrido; return;
                case EstadoJogo.SaidaDeBola:
                    // ADAPTAÇÃO: posições de saída — cada time no próprio campo; o cobrador no centro, o parceiro a 3 m ao lado,
                    // goleiros no gol; adversários fora do círculo (9,15 m × K).  restart_warp.cpp/kickoff.cpp não lidos [?].
                    foreach (var tt in new[] { w.A, w.B })
                    {
                        var lin = tt.Linha.ToList();
                        tt.GK.Pos = w.GolProprio(tt) + new Vector2(tt.S * 0.4f, 0);
                        if (tt == t) { lin[0].Pos = new Vector2(-tt.S * 0.3f, 0); if (lin.Count > 1) lin[1].Pos = new Vector2(-tt.S * 1.0f, 3f * w.K); }
                        else { for (int i = 0; i < lin.Count; i++) lin[i].Pos = new Vector2(-tt.S * 9.15f * w.K, (i == 0 ? -1 : 1) * 3f * w.K); }
                    }
                    cobrador = t.Linha.First(); break;
                default:   // Lateral / Escanteio
                    // quem cobra: no PES o cobrador fica em DAT_01a2ac54 e os demais recebem o papel de bola parada (+0x5eb) [O estrutura];
                    // ADAPTAÇÃO: o jogador de linha do time mais perto do ponto cobra; o outro faz apoio a 6–8 m (desmarque subtipo 4).
                    cobrador = t.Linha.OrderBy(j => D(j, w.PontoReposicao)).First();
                    cobrador.Pos = w.PontoReposicao;
                    AfastarAdversarios(t, 3f);
                    break;
            }
            // devolve o jogo: a bola fica com o cobrador e a IA de portador decide (passe curto quase sempre:
            // ninguém a < 2,5 m e alvos dentro de 22–28 m) [O regra do passe]
            w.Motor.ColocarBola(cobrador.Pos + new Vector2(cobrador.Time.S * 0.35f, 0)); w.Motor.DarPosse(cobrador);
            w.Estado = EstadoJogo.Corrido;
        }

        // ADAPTAÇÃO: falta na pelada = tiro livre indireto no local, cobrado pelo time que sofreu,
        // com o mesmo fluxo da lateral (cobrador = jogador de linha mais perto).  O PES decide falta no
        // código do árbitro (game\demo\foul\*.cpp), não lido [?].
        void MarcarFalta(Jogador infrator, Jogador vitima)
        {
            if (w.Motor != null) w.Motor.Est.Faltas++;
            w.TimeQueRepoe = vitima.Time;
            w.PontoReposicao = w.Bola.Pos;
            w.Estado = EstadoJogo.Lateral;   // reaproveita o fluxo de bola parada
            foreach (var j in w.Todos) { j.Estado = EstadoJog.Livre; j.QuadrosNoEstado = 0; }
        }

        void AfastarAdversarios(Time t, float raio)
        {
            foreach (var o in w.Adv(t).Linha)
                if (Vector2.Distance(o.Pos, w.PontoReposicao) < raio * w.K)
                    o.Pos = w.PontoReposicao + (o.Pos - w.PontoReposicao).normalized * raio * w.K;
        }

        void Mudar(Jogador j, EstadoJog e) { if (j.Estado != e) { j.Estado = e; j.QuadrosNoEstado = 0; } }
    }
}
