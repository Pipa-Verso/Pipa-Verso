using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// 24/11/2026 (P10, memória do Play no editor): INTERRUPTOR DE TESTE, desligado por padrão. Com <see cref="RaioCriacao"/> = 0
    /// (o padrão) nada muda no jogo. Com um raio em metros, os sistemas que o consultam (<see cref="ForaDoRaio"/>) deixam de criar na
    /// entrada da cidade o que fica além desse raio do jogador — hoje só os empinadores (Demo/Missao.CriarEmpinador): um teste na
    /// praça não precisa das crianças da Vila e da Laje Nova. NÃO é para o jogo do Eduardo nem para build: é para as rodadas curtas
    /// de teste dos agentes caberem na memória. Liga-se sem gravar arquivo do jogo:
    /// no editor, <c>SessionState "PipaVerse.TesteLeve.Raio"</c> (tools/ue/rs/p10_leve.cs) antes de entrar em Play; ou
    /// <c>-raio-criacao N</c> na linha de comando.
    /// </summary>
    /// <example><code>if (PipaVerse.Mundo.TesteLeve.ForaDoRaio(pos)) return;   // não cria este</code></example>
    public static class TesteLeve
    {
        /// <summary>Raio (m) em volta do jogador dentro do qual a entrada da cidade cria as coisas; 0 = sem limite (jogo normal).</summary>
        public static float RaioCriacao;
        /// <summary>Quantas criações foram puladas nesta sessão (conferência do teste).</summary>
        public static int Pulados;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            Pulados = 0; RaioCriacao = 0f;
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-raio-criacao");
            if (i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) RaioCriacao = Mathf.Max(0f, v);
#if UNITY_EDITOR
            float s = UnityEditor.SessionState.GetFloat("PipaVerse.TesteLeve.Raio", 0f);
            if (s > 0f) RaioCriacao = s;
#endif
            if (RaioCriacao > 0f) Debug.Log($"[TesteLeve] criação na entrada limitada a {RaioCriacao:F0} m do jogador (SÓ TESTE)");
        }

        /// <summary>
        /// true quando o interruptor está ligado, o jogador já existe e <paramref name="p"/> fica além do raio. Sem jogador
        /// (ainda não nasceu) devolve false: na dúvida cria, como o jogo normal.
        /// </summary>
        public static bool ForaDoRaio(Vector3 p)
        {
            if (RaioCriacao <= 0f) return false;
            var j = Jogador.Atual; if (j == null) return false;
            var d = j.transform.position - p; d.y = 0f;
            if (d.sqrMagnitude <= RaioCriacao * RaioCriacao) return false;
            Pulados++; return true;
        }
    }
}
