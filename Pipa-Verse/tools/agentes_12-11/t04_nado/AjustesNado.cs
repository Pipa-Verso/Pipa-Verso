using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 12/11/2026 (Eduardo, tarefa 4, vídeo "Nado lento": "Para nadar, está muito lento. Nossa senhora, muito lento."):
    /// velocidades do nado na superfície (<see cref="Jogador"/>, crawl nadar_APROVADA) e do nado submerso (<see cref="Mergulho"/>,
    /// nadar_submerso_APROVADA), num lugar só. Antes: superfície 1,3 m/s (Shift 1,9) e submerso ~0,81 m/s (sem Shift).
    /// Os padrões abaixo valem se não houver o arquivo opcional Resources/ajustes_nado.json (mesmos nomes de campo; só os campos
    /// presentes mudam).
    /// SEM DESLIZAR: a animação roda no ritmo da velocidade. O crawl aprovado (42 quadros, 1,4 s) leva a mão, debaixo d'água, de
    /// 0,46 m à frente do ombro até 0,38 m atrás (0,84 m por braçada, 2 braçadas por ciclo) — com a mão "presa" na água o corpo anda
    /// 1,68 m por ciclo = 1,2 m/s no ritmo 1 (escala do corpo 1). A braçada de peito submersa (36 quadros, 1,2 s) anda
    /// <see cref="passadaSubmerso"/> m por ciclo.
    /// </summary>
    [System.Serializable]
    public class AjustesNado
    {
        // ---------------------------------------------------------------- superfície (crawl)
        /// <summary>Nado normal na superfície (m/s). Perto de uma corrida leve a pé (andar 2,0 / correr 5,2).</summary>
        public float superficie = 2.6f;
        /// <summary>Nado com Shift (m/s).</summary>
        public float superficieSprint = 3.5f;
        /// <summary>Aceleração na água (m/s²) com direção / frenagem sem direção.</summary>
        public float aceleracao = 4.5f, frenagem = 2.6f;
        /// <summary>Velocidade (m/s) em que o crawl aprovado roda no ritmo 1 sem a mão escorregar na água (escala do corpo 1).</summary>
        public float naturalCrawl = 1.2f;
        /// <summary>Limites do ritmo da animação do crawl.</summary>
        public float ritmoMin = 0.7f, ritmoMax = 3.2f;

        // ---------------------------------------------------------------- submerso (braçada de peito)
        /// <summary>Nado submerso normal (m/s).</summary>
        public float submerso = 1.6f;
        /// <summary>Nado submerso com Shift (m/s).</summary>
        public float submersoSprint = 2.2f;
        /// <summary>Distância (m) por ciclo de braçada de peito (1,2 s no ritmo 1). Antes: 0,97 m (0,81 m/s × 1,2 s).</summary>
        public float passadaSubmerso = 1.3f;

        static AjustesNado atual;
        /// <summary>Os ajustes do jogo (carregados uma vez, do Resources, na primeira leitura).</summary>
        public static AjustesNado Atual => atual ?? (atual = Carregar());

        public static AjustesNado Carregar()
        {
            var padrao = new AjustesNado();
            var ta = Resources.Load<TextAsset>("ajustes_nado");
            if (ta != null) { try { JsonUtility.FromJsonOverwrite(ta.text, padrao); } catch (System.Exception e) { Debug.LogWarning("ajustes_nado.json: " + e.Message); } }
            return padrao;
        }
    }
}
