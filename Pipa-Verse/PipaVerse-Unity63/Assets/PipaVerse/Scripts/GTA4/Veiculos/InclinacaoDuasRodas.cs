using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// VEI-15: inclinação, empinar e "stoppie" de moto/bicicleta (bloco "!" do handling.dat). Só a CONTA — não cria pose nem
    /// animação: devolve os ângulos para quem já anima a bike (Pedalar.cs / Bicicleta.cs / futura moto) aplicar no QUADRO da bike.
    ///  • inclinação física φ = atan(v²/(R·g)) = atan(v·ω/g), limitada a MaxLean (BMX ≈ 40°, moto de entrega 30–35°);
    ///  • o corpo acompanha até FullAnimLean (38°) — <see cref="InclinacaoCorpo"/>; acima disso só a bike inclina;
    ///  • empinar: torque LeanBackForce enquanto segura, estabilização puxando para WheelieAng (35°); stoppie até StoppieAng (−40°);
    ///  • no ar: esterço invertido e fraco (InAirSteer); freio com 70% na frente (BrakeBias da moto).
    /// </summary>
    [System.Serializable]
    public class InclinacaoDuasRodas
    {
        public FichaVeiculo ficha;
        [Tooltip("Suavização da inclinação (s)")] public float suavizar = 0.15f;
        [Tooltip("Ganho do torque de empinar (rad/s² por unidade de LeanBackForce)")] public float ganhoEmpinar = 1.2f;

        public float Inclinacao { get; private set; }          // graus, + = para a direita
        public float InclinacaoCorpo { get; private set; }     // graus, limitado a FullAnimLean
        public float Arfagem { get; private set; }             // graus, + = empinando (roda da frente no ar), − = stoppie
        float arfV;

        public InclinacaoDuasRodas(FichaVeiculo f) { ficha = f; }

        /// <summary>
        /// Atualiza com a velocidade (m/s), a guinada (rad/s, + = direita), o comando de empinar (−1 stoppie … +1 empinar),
        /// se está freando a frente e se está no chão.
        /// </summary>
        public void Atualizar(float v, float guinada, float empinar, bool noChao, float dt)
        {
            if (ficha == null || dt <= 0f) return;
            float alvo = noChao ? Mathf.Atan(v * guinada / FichaVeiculo.G) * Mathf.Rad2Deg : Inclinacao;
            alvo = Mathf.Clamp(alvo, -ficha.inclinacaoMax, ficha.inclinacaoMax);
            Inclinacao = Mathf.Lerp(Inclinacao, alvo, 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, suavizar)));
            InclinacaoCorpo = Mathf.Clamp(Inclinacao, -ficha.inclinacaoAnimTotal, ficha.inclinacaoAnimTotal);

            // empinar/stoppie: torque do comando contra a gravidade; estabilização puxa para o ângulo-limite
            float torque = 0f;
            if (empinar > 0f) torque = empinar * ficha.forcaInclinarTras * ganhoEmpinar;
            else if (empinar < 0f) torque = empinar * ficha.forcaInclinarFrente * ganhoEmpinar;
            float retorno = -Arfagem * Mathf.Deg2Rad * 6f;                                         // gravidade: volta para o chão
            if (Arfagem > ficha.anguloEmpinar) retorno -= (Arfagem - ficha.anguloEmpinar) * Mathf.Deg2Rad * 20f * ficha.estabEmpinar;
            if (Arfagem < ficha.anguloStoppie) retorno -= (Arfagem - ficha.anguloStoppie) * Mathf.Deg2Rad * 20f * ficha.estabStoppie;
            if (!noChao) { torque = 0f; retorno = 0f; }
            arfV += (torque + retorno) * dt; arfV *= Mathf.Exp(-dt * 3f);
            Arfagem += arfV * Mathf.Rad2Deg * dt;
            if (noChao && Arfagem < 0f && empinar >= 0f) { Arfagem = Mathf.MoveTowards(Arfagem, 0f, 90f * dt); }
            Arfagem = Mathf.Clamp(Arfagem, ficha.anguloStoppie, ficha.anguloEmpinar + 10f);
        }

        /// <summary>Esterço no ar: invertido e fraco (InAirSteer), para girar o corpo.</summary>
        public float EstercoNoAr(float volante) => -volante * ficha.estercoNoAr;

        /// <summary>Divide uma força de freio entre frente/trás (BrakeBias da moto ≈ 0,7).</summary>
        public void DividirFreio(float total, out float frente, out float tras) { frente = total * ficha.freioFrente; tras = total - frente; }
    }
}
