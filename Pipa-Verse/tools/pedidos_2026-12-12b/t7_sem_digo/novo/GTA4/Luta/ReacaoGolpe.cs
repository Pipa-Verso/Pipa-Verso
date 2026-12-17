using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>Qual reação a vítima deve tocar (LUT-09) e com que tempos (LUT-10).</summary>
    public struct InfoReacao
    {
        public Quadrante quadrante;
        public AlturaImpacto altura;
        public bool preferirRagdoll;     // LUT-09/22: golpe na perna da IA (abaixo de −0,31) ou no chão
        public float blendEntrada;       // LUT-10: 0 (BlendIn 1000 = corte seco)
        public float blendSaida;         // LUT-10: 0,4–0,5 s (BlendOut −2)
        public float velocidade;         // LUT-10: Hit_Hook ×1,2, Hit_Knee ×1,1, Shoved_F ×1,3
        public string nomeReacao;        // nome no estilo do IV (Hit_Jab, Hit_Right, Hit_Back, Hit_Lowblow...) para o gancho de animação
    }

    /// <summary>
    /// LUT-09 / LUT-10: reação pelo quadrante (ângulo do atacante em relação à frente da vítima) e pela altura do impacto.
    /// As animações de reação por quadrante NÃO existem ainda (precisa de animação, à mão no Blender): por enquanto o
    /// Pipa Verse usa reacao_cambalear/reacao_cair (ReacaoNpc) e o nome sai em <see cref="InfoReacao.nomeReacao"/>.
    /// </summary>
    public static class ReacaoGolpe
    {
        public const float ALTURA_BARRIGA = -0.09f;   // −0,09…2,0 = alta; −2,0…−0,09 = barriga (relativo ao peito)
        public const float ALTURA_PERNAS = -0.31f;    // abaixo: Hit_ai_legs_NM (PreferRagdoll) contra IA

        /// <summary>Ângulo (0–360) do atacante medido a partir da frente da vítima, no sentido horário visto de cima.</summary>
        public static float Angulo(Transform vitima, Vector3 atacante)
        {
            var d = atacante - vitima.position; d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) return 0f;
            var f = vitima.forward; f.y = 0f;
            float a = Vector3.SignedAngle(f, d, Vector3.up);
            return a < 0f ? a + 360f : a;
        }

        public static Quadrante QuadranteDe(float angulo360)
        {
            if (angulo360 < 45f || angulo360 >= 315f) return Quadrante.Frente;
            if (angulo360 < 135f) return Quadrante.Direita;
            if (angulo360 < 225f) return Quadrante.Costas;
            return Quadrante.Esquerda;
        }

        /// <summary>'alturaRel' = altura do ponto de impacto − altura do peito da vítima (m).</summary>
        public static InfoReacao Calcular(Transform vitima, Vector3 atacante, float alturaRel, ResultadoLuta golpe, bool vitimaEhIA, bool vitimaNoChao)
        {
            var info = new InfoReacao { quadrante = QuadranteDe(Angulo(vitima, atacante)), blendEntrada = 0f, blendSaida = RitmoLuta.SaidaReacao, velocidade = 1f };
            if (vitimaNoChao) info.altura = AlturaImpacto.Chao;
            else if (alturaRel >= ALTURA_BARRIGA) info.altura = AlturaImpacto.Alta;
            else if (alturaRel >= ALTURA_PERNAS || !vitimaEhIA) info.altura = AlturaImpacto.Barriga;
            else info.altura = AlturaImpacto.Pernas;
            info.preferirRagdoll = info.altura == AlturaImpacto.Pernas || info.altura == AlturaImpacto.Chao || (golpe != null && golpe.derrubar);
            if (golpe != null)
            {
                if (golpe.som == SomGolpe.Gancho) info.velocidade = 1.2f;
                else if (golpe.som == SomGolpe.Joelho) info.velocidade = 1.1f;
                else if (golpe.som == SomGolpe.Empurrao) info.velocidade = 1.3f;
                if (golpe.som == SomGolpe.Taco || golpe.som == SomGolpe.Faca) info.blendEntrada = 1f / 32f;   // IA com faca/taco: blend-in 32
            }
            info.velocidade *= RitmoLuta.VelocidadeReacao;   // 03/11 RitmoLuta
            info.nomeReacao = Nome(info, golpe);
            return info;
        }

        static string Nome(InfoReacao i, ResultadoLuta g)
        {
            if (i.altura == AlturaImpacto.Chao) return "Hit_ground";
            if (i.altura == AlturaImpacto.Pernas) return "Hit_ai_legs_NM";
            switch (i.quadrante)
            {
                case Quadrante.Frente: return i.altura == AlturaImpacto.Barriga ? "Hit_Lowblow" : "Hit_" + (g != null ? g.nome : "Jab");
                case Quadrante.Direita: return i.altura == AlturaImpacto.Barriga ? "Hit_Side_Right_Lo" : "Hit_Right";
                case Quadrante.Costas: return "Hit_Back";
                default: return i.altura == AlturaImpacto.Barriga ? "Hit_Side_Left_Lo" : "Hit_Left";
            }
        }
    }
}
