using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// VEI-10: a lataria escorrega. CAR_METAL atrito 0,2, CAR_PLASTIC/vidro 0,4, elasticidade 0,1, combinação pelo MÍNIMO —
    /// carro que bate de lado no muro raspa e desliza, não gruda nem gira preso. PED = 0 (gente encostada não é arrastada).
    /// Põe o material em todos os colisores (não-trigger, não-WheelCollider) do veículo ao iniciar.
    /// Colisor com "parachoque"/"bumper"/"vidro"/"glass" no nome recebe o de plástico.
    /// </summary>
    [DisallowMultipleComponent]
    public class LatariaVeiculo : MonoBehaviour
    {
        [Tooltip("CAR_METAL: atrito dinâmico 0,2")] public float atritoMetal = 0.2f;
        [Tooltip("Atrito estático do metal (0,25 sugerido)")] public float atritoMetalEstatico = 0.25f;
        [Tooltip("CAR_PLASTIC / vidro: 0,4")] public float atritoPlastico = 0.4f;
        [Tooltip("Elasticidade 0,1: quase não quica")] public float elasticidade = 0.1f;

        static PhysicsMaterial metal, plastico, pedestre;

        /// <summary>Material "Lataria" (0,2/0,25, quica 0,1, combinação Mínimo).</summary>
        public static PhysicsMaterial Metal => metal ??= Criar("Lataria_GTA4", 0.2f, 0.25f, 0.1f);
        /// <summary>Para-choque/vidro (0,4).</summary>
        public static PhysicsMaterial Plastico => plastico ??= Criar("Parachoque_GTA4", 0.4f, 0.4f, 0.1f);
        /// <summary>VEI-10 "PED" 0,0: para o colisor do jogador/NPC encostado no carro.</summary>
        public static PhysicsMaterial Pedestre => pedestre ??= Criar("Pedestre_GTA4", 0f, 0f, 0f);

        static PhysicsMaterial Criar(string n, float din, float est, float q) => new PhysicsMaterial(n)
        {
            dynamicFriction = din, staticFriction = est, bounciness = q,
            frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum
        };

        void Awake() { Aplicar(); }

        public void Aplicar()
        {
            var m = (atritoMetal == 0.2f && atritoMetalEstatico == 0.25f && elasticidade == 0.1f) ? Metal : Criar("Lataria_GTA4_custom", atritoMetal, atritoMetalEstatico, elasticidade);
            var p = atritoPlastico == 0.4f ? Plastico : Criar("Parachoque_GTA4_custom", atritoPlastico, atritoPlastico, elasticidade);
            foreach (var c in GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger || c is WheelCollider) continue;
                var n = c.name.ToLowerInvariant();
                c.sharedMaterial = (n.Contains("parachoque") || n.Contains("bumper") || n.Contains("vidro") || n.Contains("glass")) ? p : m;
            }
        }
    }

    /// <summary>
    /// EXE-14: constantes de gravidade e atrito de rolagem do GTA IV. g = 9,8 (0x00f3c340); resistência de rolagem
    /// F = coef·g·massa·escala com piso 0,1 (FUN_00b44dd0), e a velocidade é levada a zero SEM inverter o sinal
    /// (evita o "treme-treme" de roda parada). Serve ao carro, à BMX e ao skate.
    /// </summary>
    public static class FisicaRolagem
    {
        public const float G = 9.8f;               // EXE-14 (Unity usa 9,81: diferença irrelevante; Physics.gravity fica como está)
        public const float Piso = 0.1f;            // EXE-14: piso do resultado (2,0 com a flag)

        /// <summary>Força de rolagem (N) = coef·g·massa·escala, nunca abaixo do piso.</summary>
        public static float Forca(float coef, float massa, float escala = 1f) => Mathf.Max(Piso, coef * G * massa * escala);

        /// <summary>Aplica a desaceleração a (m/s²) em v durante dt, parando em zero sem inverter o sinal.</summary>
        public static float Frear(float v, float a, float dt)
        {
            float dv = a * dt;
            return Mathf.Abs(v) <= dv ? 0f : v - Mathf.Sign(v) * dv;
        }
    }
}
