using System;
using UnityEngine;

namespace PipaVerse.FutebolPES
{
    /// <summary>
    /// Mapa ação → ID do clipe do PES (relatorios/movimentos.md §9 + INDICE.md de 15/10), SEM nada do Unity além de Vector2/Mathf:
    /// a PeladaPES usa no jogo e o teste .NET (tools/futebol_pes_unity/teste_net) usa para listar todo ID pedido.
    /// Ângulos no plano da IA (graus, 0 = +x); ângulo positivo = para a DIREITA de quem olha (ez = cima × ex no Unity).
    /// O lado esquerdo é sempre o mesmo clipe espelhado (motion+0x14).
    /// </summary>
    public static class SeletorClipesPES
    {
        public struct Pedido
        {
            public int id; public bool espelho; public float vel;
            /// <summary>Quadro (30 fps) imposto pelo motor (condução: CondutorPES.QClipe/2); &lt; 0 = o tocador anda sozinho.</summary>
            public float quadroMotor;
            public static Pedido Nenhum => new Pedido { id = -1, quadroMotor = -1f };
        }

        static float Ang(Vector2 de, Vector2 para) => Mathf.Atan2(para.y - de.y, para.x - de.x) * Mathf.Rad2Deg;
        /// <summary>true se o ponto está à esquerda de quem olha na direção 'frente' (graus) — usa o clipe espelhado.</summary>
        public static bool AEsquerda(float frente, Vector2 de, Vector2 ponto) => Mathf.DeltaAngle(frente, Ang(de, ponto)) < 0f;

        static int PorVelocidade(float v, int a, int b, int c, int d) => v <= 1.52f ? a : v <= 3.16f ? b : v <= 4.80f ? c : d;

        /// <summary>
        /// Chute/passe (FUN_00fbb6e0 / FUN_01004e70 / FUN_00fc2d90; INDICE.md: chute de frente 0xEE). angMira = |mira − corpo|.
        /// Bola acima de 1 m → cabeceio 0xB0/0xB1/0xB2 (FUN_00f85930, ângulo 46°/67°).
        /// </summary>
        /// <summary>Velocidade (m/s) acima da qual o chute de frente usa o clipe com passada 0xF8 (03/11/2026).</summary>
        public static float ChuteComPassadaAcima = 3.16f;

        public static int Golpe(Ordem o, float vel, float alturaBola, float angMira, float dist)
        {
            if (alturaBola > 1.0f) return angMira < 46f ? 0x0B0 : angMira < 67f ? 0x0B1 : 0x0B2;
            switch (o)
            {
                case Ordem.Chute: case Ordem.ChuteVoleio:
                    // 03/11/2026 (Eduardo: chutar correndo): de frente para o gol e correndo, o chute com passada (0xF8) em vez do de
                    // frente parado (0xEE) — o corpo não "para" para chutar. [ADAPTAÇÃO]; float.MaxValue desliga.
                    if (angMira <= 22f) return vel > ChuteComPassadaAcima && alturaBola <= 0.5f ? 0x0F8 : 0x0EE;
                    if (angMira <= 67f) return 0x0F7;
                    if (dist > 20f) return 0x2EC;
                    if (dist < 8f) return vel < 2.34f ? 0x0D0 : 0x304;
                    return vel <= 4.8f ? 0x30A : 0x0F8;
                case Ordem.Cavadinha: return angMira < 84f ? 0x20B : 0x295;
                case Ordem.Afastar: case Ordem.EnfiadaAlta: return vel <= 4f ? 0x00A : 0x30A;
                default: return vel < 3.16f ? 0x790 : angMira < 107f ? 0x2AF : 0x681;
            }
        }

        public static int Golpe(Jogador j, Mundo w, Ordem o)
        {
            Vector2 bp = w.Bola.Pos; float angMira = 0f, dist = 0f;
            if (o == Ordem.Chute || o == Ordem.ChuteVoleio || o == Ordem.Cavadinha)
            { var g = w.GolAdv(j.Time); dist = Vector2.Distance(bp, g); angMira = Mathf.Abs(Mathf.DeltaAngle(j.Frente, Ang(bp, g))); }
            else if (j.AlvoJog != null)
            { dist = Vector2.Distance(bp, j.AlvoJog.Pos); angMira = Mathf.Abs(Mathf.DeltaAngle(j.Frente, Ang(bp, j.AlvoJog.Pos))); }
            return Golpe(o, j.Speed, w.Bola.Altura, angMira, dist);
        }

        /// <summary>Carrinho (FUN_00f61050): lento/rápido (0xA00) × longe/perto; atributo Defesa &lt; 60 → versão 0x3xx.</summary>
        public static int Carrinho(float vel, float distBola, int defesa)
        {
            bool bom = defesa >= 60, rapido = vel >= 2.34f, longe = distBola > 1.5f;
            return rapido ? (longe ? (bom ? 0x62C : 0x35E) : (bom ? 0x62B : 0x35D)) : (longe ? (bom ? 0x630 : 0x302) : (bom ? 0x62F : 0x359));
        }

        /// <summary>
        /// Goleiro (FUN_00ed3740 encaixe / FUN_00ed5140 ponte: "menor erro da mão"). lado = distância lateral da bola (m), h = altura (m),
        /// k = altura do goleiro / 1,80. Bola a mais de 1 m para o lado → ponte; senão encaixe.
        /// </summary>
        public static int Defesa(float lado, float h, float k)
        {
            (int id, float mao)[] lista = lado > 1.0f
                ? new[] { (0x06A, 2.50f), (0x743, 2.27f), (0x61B, 2.08f), (0x6A2, 1.77f), (0x39A, 1.49f), (0x0FE, 1.22f), (0x5D5, 1.20f) }
                : new[] { (0x4BB, 2.61f), (0x706, 2.3f), (0x2A7, 1.8f), (0x23E, 1.4f), (0x241, 0.3f) };
            int melhor = lista[0].id; float erro = float.MaxValue;
            foreach (var (id, mao) in lista) { float e = Mathf.Abs(mao * k - Mathf.Max(h, 0.3f)); if (e < erro) { erro = e; melhor = id; } }
            return melhor;
        }

        public static Pedido DefesaPrevista(Jogador gk, Mundo w, int quadros)
        {
            Vector2 b = w.Bola.Prevista(Mathf.Max(quadros, 0)); float h = w.Bola.AlturaPrevista(Mathf.Max(quadros, 0));
            float rel = Mathf.DeltaAngle(gk.Frente, Ang(gk.Pos, b)) * Mathf.Deg2Rad, d = Vector2.Distance(gk.Pos, b);
            return new Pedido { id = Defesa(Mathf.Abs(Mathf.Sin(rel)) * d, h, gk.F.AlturaCm / 180f), espelho = rel < 0f, quadroMotor = -1f };
        }

        /// <summary>Reposição com a mão (FUN_00f161f0): rolando 0x5D1 / por cima 0x5B1.</summary>
        public static int Reposicao(bool alta) => alta ? 0x5B1 : 0x5D1;

        /// <summary>Comemorar (corridas do pacote 1) / lamentar (0x8D3; goleiro 0x8CB) — FUN_008d9f10.</summary>
        public static int Gol(bool festa, bool goleiro, int k) => festa ? new[] { 0xA39, 0xA15, 0xA16, 0xA3A }[k % 4] : (goleiro ? 0x8CB : 0x8D3);

        /// <summary>
        /// Com a bola nos pés: o clipe é o do PRÓPRIO CondutorPES (0x73D/0x33/0x3C3 condução, 0x774/0x76D sprint, 0x1DD toque do sprint,
        /// 0x19 parado), no quadro dele (QClipe a 60 Hz). Proteger de costas 0x75F com o adversário a menos de 0,5 m.
        /// Recepção alta em andamento: o clipe aéreo que o motor escolheu (ClipeRecepcao).
        /// </summary>
        public static Pedido ComBola(Jogador j, Mundo w)
        {
            var c = j.Cond;
            if (c != null && c.EmRecepcao && c.ClipeRecepcao > 0)
                return new Pedido { id = c.ClipeRecepcao, espelho = AEsquerda(j.Frente, j.Pos, w.Bola.Pos), quadroMotor = -1f };
            float dAdv = float.MaxValue; foreach (var o in w.Adv(j.Time).Js) dAdv = Mathf.Min(dAdv, Vector2.Distance(o.Pos, j.Pos));
            if ((j.Ordem == Ordem.Proteger || j.Ordem == Ordem.Girar) && dAdv < 0.5f) return new Pedido { id = 0x75F, quadroMotor = -1f };
            if (c == null) return new Pedido { id = 0x73D, quadroMotor = -1f, vel = j.Speed };
            return new Pedido { id = c.Clipe, espelho = j.F.PePreferido == 1, quadroMotor = c.QClipe / 2f, vel = j.Speed };
        }

        /// <summary>
        /// Sem a bola (FUN_00fee100 / FUN_00fecc50): parado → 0x019 base atenta (0x1A7 marcando perto ou goleiro; 0x1BF com a bola parada);
        /// de lado → 0x6A6/0x360/0x35F/0x1A5; de costas → 0x401/0x7F6/0x3DF/0x002; para a frente → LocomocaoPES.ClipePorFaixa
        /// (andar 0x6AB, trote 0x60F, corrida 0x6A5, sprint 0x606, frear 0x25E/0x217/0x74A/0x1E7).
        /// </summary>
        public static Pedido SemBola(Jogador j, Mundo w)
        {
            float vel = j.Speed;
            if (vel < 0.35f)
            {
                if (w.Estado != EstadoJogo.Corrido && !j.EhGoleiro) return new Pedido { id = 0x1BF, quadroMotor = -1f };
                bool agachado = j.EhGoleiro || (j.Estado == EstadoJog.Pressao && w.Bola.Dono != null && Vector2.Distance(w.Bola.Dono.Pos, j.Pos) < 3f);
                return new Pedido { id = agachado ? 0x1A7 : 0x019, quadroMotor = -1f };
            }
            float rel = Mathf.DeltaAngle(j.Frente, Mathf.Atan2(j.Vel.y, j.Vel.x) * Mathf.Rad2Deg);
            if (Mathf.Abs(rel) > 130f) return new Pedido { id = PorVelocidade(vel, 0x401, 0x7F6, 0x3DF, 0x002), vel = vel, quadroMotor = -1f };
            if (Mathf.Abs(rel) > 50f) return new Pedido { id = PorVelocidade(vel, 0x6A6, 0x360, 0x35F, 0x1A5), espelho = rel < 0f, vel = vel, quadroMotor = -1f };
            int alvo = j.VelAlvoU >= 0 ? j.VelAlvoU : j.Passo switch { 0 => 0x600, 1 => 0xD80, 2 => (j.FM != null ? j.FM.Corrida() : 0x1100), _ => (j.FM != null ? j.FM.Sprint() : 0x1800) };
            return new Pedido { id = LocomocaoPES.ClipePorFaixa(alvo, j.V, 2), vel = vel, quadroMotor = -1f };
        }

        /// <summary>Goleiro com a bola na mão: 0x158 parado; andando, a locomoção normal.</summary>
        public static Pedido GoleiroComBola(Jogador j, Mundo w) => j.Speed < 0.3f ? new Pedido { id = 0x158, quadroMotor = -1f } : SemBola(j, w);

        /// <summary>Quem perdeu a disputa (FUN_00f30ce0): desequilíbrio 0x6E6.</summary>
        public const int PerdeuDisputa = 0x6E6;
        public const int PedirBola = 0x185;
        public const int SoltarBola = 0x5D2;
    }
}
