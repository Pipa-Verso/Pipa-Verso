using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// 26/11/2026 (T08b, Eduardo: "temos que deixar mais difícil de cair do skate e da bike, porque só de encostar nas placas e nos
    /// carros tá caindo muito fácil"). Carro do trânsito que ENCOSTA no jogador montado (bike ou skate) não derruba: só é atropelamento
    /// se o carro se aproxima dele a VelAtropela m/s ou mais. A conta é a velocidade RELATIVA ao longo do movimento do carro
    /// (o sentido em que o para-choque varre a pessoa): fechamento = |V carro| − (V jogador · direção do carro).
    /// Exemplo: carro a 8,3 m/s (rua local, 30 km/h) e bike a 4,5 m/s no mesmo sentido → 3,8 m/s: encostou, não cai (o carro para
    /// encostado, como já fazia abaixo de 2 m/s). O mesmo carro contra a bike parada → 8,3 m/s: atropela.
    /// Jogador a pé e moradores: nada muda (devolve false).
    /// </summary>
    public static class EncostoMontado
    {
        /// <summary>m/s (21,6 km/h). Abaixo disto o carro só encosta no jogador de bike/skate. Ajustável em tempo de execução.</summary>
        public static float VelAtropela = 6f;
        /// <summary>Medição: encostos que não derrubaram e a última velocidade de fechamento calculada (m/s).</summary>
        public static int Encostos; public static float UltimoFechamento = -1f;

        /// <summary>true = a pessoa é o jogador montado em bike/skate e o carro (velocidade vCarro, m/s, mundo) só encostou.</summary>
        public static bool SoEncostou(GameObject pessoa, Vector3 vCarro)
        {
            if (pessoa == null) return false;
            var j = pessoa.GetComponentInParent<PipaVerse.Jogador>(); if (j == null) return false;
            var pd = j.GetComponent<PipaVerse.Pedalar>(); var sk = j.GetComponent<PipaVerse.Skate>();
            Vector3 vj;
            if (pd != null && pd.Ativo) vj = Tri.Frente(j.facing) * pd.Velocidade;           // Pedalar: facing = yaw, anda por Frente(yaw)·v
            else if (sk != null && sk.Ativo)
            {
                // skate: o corpo vai de lado no shape (facing = yaw − 90°, e no fakie +180°) → vale o movimento real do Move
                var cc = j.GetComponent<CharacterController>(); vj = cc != null ? cc.velocity : Vector3.zero;
            }
            else return false;
            var vc = vCarro; vc.y = 0f; vj.y = 0f;
            float vcm = vc.magnitude;
            float fech = vcm > 1e-3f ? vcm - Vector3.Dot(vj, vc / vcm) : 0f;
            UltimoFechamento = fech;
            if (fech >= VelAtropela) return false;
            Encostos++;
            return true;
        }
    }
}
