namespace PipaVerse
{
    /// <summary>
    /// 07/12/2026 (Eduardo, reformulação do combate de pipa, itens 5, 6 e 9): a conta do corte, sem sorteio.
    /// <para>As duas linhas em contato gastam uma à outra ao mesmo tempo; a que chega a 1 primeiro arrebenta. Cada puxão válido
    /// de A (com as linhas encostadas) gasta a linha de B em
    /// <c>base × M(nA − nB) × eficiência[nA] / resistência[nB] × tensão × ângulo × velocidade</c>; sem puxar, só o atrito fraco
    /// (<see cref="Parametros.atritoPassivo"/> por segundo, com os mesmos fatores). Fora do contato o desgaste volta aos poucos.</para>
    /// <para>Uma linha nunca corta outra 3 ou mais níveis acima (M = 0). A perda de linha de quem foi cortado é 60% do trecho entre
    /// o ponto do corte e a pipa (<see cref="Perda"/>).</para>
    /// Classe pura (sem UnityEngine): testada em tools/pedidos_2026-12-07/combate_pipa/testes.
    /// </summary>
    public static class CorteLinhaCalculo
    {
        public const int NIVEL_MIN = 1, NIVEL_MAX = 10;

        [System.Serializable]
        public class Parametros
        {
            /// <summary>Desgaste de UM puxão perfeito (linha esticada, cruzando a 90°, na velocidade de referência), mesmo nível.
            /// 0,125 = 8 puxões.</summary>
            public float desgastePuxao = 0.125f;
            /// <summary>Multiplicador pela diferença (nível do atacante − nível do defensor): índice 0 = −3 ou menos … 6 = +3 ou mais.
            /// O −3 tem de ser 0 (impossível).</summary>
            public float[] multDiferenca = { 0f, 0.5f, 0.7f, 1f, 1.4f, 2f, 4f };
            /// <summary>Eficiência de corte de cada nível (índice 0 = nível 1). 1 = só a diferença decide.</summary>
            public float[] eficiencia = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
            /// <summary>Resistência de cada nível (índice 0 = nível 1).</summary>
            public float[] resistencia = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
            /// <summary>Fator da tensão: linha bamba (taut 0) gasta esta fração; esticada (1) gasta tudo.</summary>
            public float tensaoMin = 0.3f;
            /// <summary>Fator do ângulo = seno do ângulo entre as linhas, nunca menos que isto (quase paralelas).</summary>
            public float anguloMin = 0.2f;
            /// <summary>Velocidade (m/s) da linha correndo no contato que vale 1 (um puxão de ~0,35 m em ~0,15 s).</summary>
            public float vRef = 2.3f;
            /// <summary>Fator da velocidade entre estes limites.</summary>
            public float vFatorMin = 0.25f, vFatorMax = 1.5f;
            /// <summary>Desgaste por segundo sem puxar (atrito do vento, linhas roçando), nível igual e contato perfeito. Fraco de
            /// propósito: cruzar e não puxar não corta (~33 s).</summary>
            public float atritoPassivo = 0.03f;
            /// <summary>Desgaste que a linha recupera por segundo fora do contato.</summary>
            public float recuperacao = 0.15f;
            /// <summary>Fração do trecho corte → pipa perdida de vez (item 9: 60%).</summary>
            public float fracaoPerda = 0.6f;
        }

        static int Clamp(int v, int a, int b) => v < a ? a : (v > b ? b : v);
        static float Clamp(float v, float a, float b) => v < a ? a : (v > b ? b : v);

        /// <summary>Multiplicador de quem ataca com <paramref name="nAtac"/> sobre quem defende com <paramref name="nDef"/>.</summary>
        public static float Multiplicador(int nAtac, int nDef, Parametros p)
        {
            int d = Clamp(nAtac, NIVEL_MIN, NIVEL_MAX) - Clamp(nDef, NIVEL_MIN, NIVEL_MAX);
            if (d <= -3) return 0f;
            var t = p.multDiferenca;
            if (t == null || t.Length < 7) return d >= 0 ? 1f : 0.5f;
            return t[Clamp(d, -3, 3) + 3] < 0f ? 0f : t[Clamp(d, -3, 3) + 3];
        }

        /// <summary>A linha <paramref name="nAtac"/> consegue cortar a <paramref name="nDef"/>? (no máximo 2 níveis acima)</summary>
        public static bool PodeCortar(int nAtac, int nDef, Parametros p) => Multiplicador(nAtac, nDef, p) > 0f;

        static float Nivel(float[] t, int n) => t != null && t.Length >= NIVEL_MAX ? t[Clamp(n, NIVEL_MIN, NIVEL_MAX) - 1] : 1f;

        /// <summary>Fatores do contato (sem o nível): tensão do atacante (0..1), seno do ângulo entre as linhas, velocidade (m/s).</summary>
        public static float FatorContato(float tensao, float senAngulo, float vLinha, Parametros p)
        {
            float ft = p.tensaoMin + (1f - p.tensaoMin) * Clamp(tensao, 0f, 1f);
            float fa = Clamp(senAngulo < 0f ? -senAngulo : senAngulo, p.anguloMin, 1f);
            float fv = Clamp((vLinha < 0f ? -vLinha : vLinha) / (p.vRef > 0.01f ? p.vRef : 0.01f), p.vFatorMin, p.vFatorMax);
            return ft * fa * fv;
        }

        static float Base(int nAtac, int nDef, Parametros p)
        {
            float r = Nivel(p.resistencia, nDef);
            return Multiplicador(nAtac, nDef, p) * Nivel(p.eficiencia, nAtac) / (r > 0.01f ? r : 0.01f);
        }

        /// <summary>Desgaste que UM puxão de A causa na linha de B.</summary>
        public static float DesgastePuxao(int nAtac, int nDef, float tensao, float senAngulo, float vLinha, Parametros p)
            => p.desgastePuxao * Base(nAtac, nDef, p) * FatorContato(tensao, senAngulo, vLinha, p);

        /// <summary>Desgaste sem puxar, em <paramref name="dt"/> s de contato (velocidade não entra: é o atrito parado).</summary>
        public static float DesgastePassivo(float dt, int nAtac, int nDef, float tensao, float senAngulo, Parametros p)
            => p.atritoPassivo * dt * Base(nAtac, nDef, p) * (p.tensaoMin + (1f - p.tensaoMin) * Clamp(tensao, 0f, 1f))
               * Clamp(senAngulo < 0f ? -senAngulo : senAngulo, p.anguloMin, 1f);

        /// <summary>Desgaste depois de <paramref name="dt"/> s fora do contato.</summary>
        public static float Recuperar(float desgaste, float dt, Parametros p)
        {
            float d = desgaste - p.recuperacao * dt;
            return d < 0f ? 0f : d;
        }

        /// <summary>Item 9: metros perdidos de vez = 60% do trecho (pela linha, com a curva) entre o corte e a pipa.</summary>
        public static float Perda(float trechoCorteAPipa, Parametros p)
        {
            if (!(trechoCorteAPipa > 0f)) return 0f;   // também pega NaN
            return trechoCorteAPipa * Clamp(p.fracaoPerda, 0f, 1f);
        }

        /// <summary>Puxões perfeitos (contato ideal) que A precisa para cortar B a partir de desgaste 0 (int.MaxValue = impossível).</summary>
        public static int PuxoesParaCortar(int nAtac, int nDef, Parametros p)
        {
            float d = DesgastePuxao(nAtac, nDef, 1f, 1f, p.vRef, p);
            if (d <= 0f) return int.MaxValue;
            return (int)System.Math.Ceiling(1f / d - 1e-4f);
        }
    }
}
