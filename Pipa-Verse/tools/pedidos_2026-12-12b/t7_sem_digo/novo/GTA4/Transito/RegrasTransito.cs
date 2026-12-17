using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// TRA-14: regras que o GTA IV deixa no código (exe cifrado) — proposta coerente com os dados extraídos, para validar em Play.
    ///  1. Semáforo de 2 fases: verde 20 s / amarelo 3 s / vermelho total 2 s; pedestre atravessa no vermelho total + fase oposta.
    ///     (o Semaforos atual usa 12 / 3 / 1,5 em constantes — ver alteração 4.3 do relatório para ler daqui.)
    ///  2. Troca de faixa só em trecho com ≥ 2 faixas no mesmo sentido (RedeViariaInfo.paralelas), a mais de 30 m do próximo
    ///     cruzamento, com folga de 2 s à frente e 1,5 s atrás na faixa-alvo, duração 2–3 s (senoide lateral, a ≤ 2,5 m/s²).
    ///  3. Nascer/sumir fora do frustum e a mais de 80–120 m (ParametrosSpawn, ReguladorTransito).
    /// Distância de seguimento: o Motorista já usa 3 m + 1,2 s·v (mantida — <see cref="TempoSeguimento"/>).
    /// </summary>
    public static class RegrasTransito
    {
        // 23/11/2026 (P06, Eduardo: trânsito fluido, nada de fila parada perto da Arena): verde 20 → 9 s e todos-vermelhos 2 → 1,5 s.
        // Espera máxima no vermelho = TVerde + TAmarelo + 2·TVermelhoTotal: 27 s → 15 s (com 28 carros a fila é de 1–3 carros).
        public static float TVerde = 9f, TAmarelo = 3f, TVermelhoTotal = 1.5f;
        public static float TrocaDistCruzamento = 30f, TrocaFolgaFrente = 2f, TrocaFolgaTras = 1.5f;
        public static Vector2 TrocaDuracao = new Vector2(2f, 3f);
        public static float TrocaALateral = 2.5f;              // = TrafegoCidade.ALateral
        public static float TempoSeguimento = 1.2f, FolgaParado = 3f;
        public static float ChanceTrocaSemMotivo = 0.002f;     // por avaliação (≈ 1 a cada 50 s a 10 Hz): ninguém fica trocando à toa

        public static float Ciclo => 2f * (TVerde + TAmarelo + TVermelhoTotal);

        /// <summary>Cor do grupo (0 = mesma linha, 1 = transversal) no tempo t com a fase do cruzamento — mesma lógica do Semaforos.
        /// 0 = verde, 1 = amarelo, 2 = vermelho (mesma ordem de Semaforos.Cor).</summary>
        public static int Estado(float t, float fase, int grupo)
        {
            float x = Mathf.Repeat(t + fase + (grupo == 1 ? TVerde + TAmarelo + TVermelhoTotal : 0f), Ciclo);
            return x < TVerde ? 0 : x < TVerde + TAmarelo ? 1 : 2;
        }

        /// <summary>
        /// TRA-14 (1) / TaskComplexMoveCrossRoadAtTrafficLights: pedestre pode atravessar a rua do grupo <paramref name="grupoDaRua"/>
        /// no cruzamento <paramref name="no"/> quando os carros dela estão no vermelho (vermelho total ou fase da transversal).
        /// Cruzamento sem semáforo: sempre (o pedestre olha antes — Ambient.dat RoadCross: espera 0,5 s).
        /// </summary>
        public static bool PedestrePodeAtravessar(int no, int grupoDaRua)
        {
            var s = Semaforos.Instancia; if (s == null) return true;
            return s.Estado(no, grupoDaRua) == Semaforos.Cor.Vermelho;
        }

        static readonly List<Motorista> viz = new List<Motorista>();

        /// <summary>
        /// TRA-14 (2): avalia se o motorista pode/quer trocar para uma faixa paralela agora.
        /// Motivo: o da frente na mesma faixa está mais devagar (ultrapassar) ou, raramente, sem motivo.
        /// Devolve a faixa-alvo e a distância equivalente nela (s). A execução (trocar o trecho do plano com a senoide lateral)
        /// é a alteração 4.2 do relatório dentro do Motorista (o plano dele é privado).
        /// </summary>
        public static bool AvaliarTroca(Motorista m, float vAlvo, System.Random rnd, out TrafegoCidade.Trecho alvo, out float sAlvo)
        {
            alvo = null; sAlvo = 0f;
            var rede = RedeViariaInfo.Instancia; var tr = TrafegoCidade.Instancia;
            var atual = m.Atual;
            if (rede == null || !rede.Pronto || tr == null || atual == null || atual.conexao) return false;
            var info = rede.De(atual); if (info == null || info.paralelas.Count == 0) return false;
            if (atual.L - m.s < TrocaDistCruzamento) return false;                                 // longe do próximo cruzamento
            tr.Vizinhos(m.pos, viz);
            // motivo: carro mais lento à frente na minha faixa, a menos de 3 s
            bool motivo = rnd.NextDouble() < ChanceTrocaSemMotivo;
            foreach (var o in viz)
                if (o != m && o.Atual == atual && o.s > m.s && o.s - m.s < Mathf.Max(12f, 3f * m.v) && o.v < vAlvo - 1.5f) { motivo = true; break; }
            if (!motivo) return false;
            foreach (var p in info.paralelas)
            {
                // posição equivalente na faixa paralela (projeção do meu ponto)
                float s = Projetar(p, m.pos);
                if (s < 5f || p.L - s < TrocaDistCruzamento) continue;
                bool livre = true;
                foreach (var o in viz)
                {
                    if (o == m || o.Atual != p) continue;
                    float d = o.s - s;
                    if (d >= 0f && d < 5f + TrocaFolgaFrente * m.v) { livre = false; break; }                    // 2 s à frente
                    if (d < 0f && -d < 5f + TrocaFolgaTras * Mathf.Max(o.v, 1f)) { livre = false; break; }        // 1,5 s atrás
                }
                if (livre) { alvo = p; sAlvo = s; return true; }
            }
            return false;
        }

        /// <summary>Distância ao longo de t do ponto de t mais perto de p.</summary>
        public static float Projetar(TrafegoCidade.Trecho t, Vector3 p)
        {
            float melhor = float.MaxValue, sOut = 0f;
            for (int k = 1; k < t.p.Length; k++)
            {
                var a = t.p[k - 1]; var ab = t.p[k] - a; float L2 = Mathf.Max(1e-4f, ab.sqrMagnitude);
                float u = Mathf.Clamp01(Vector3.Dot(p - a, ab) / L2); float d = (a + ab * u - p).sqrMagnitude;
                if (d < melhor) { melhor = d; sOut = t.s[k - 1] + u * (t.s[k] - t.s[k - 1]); }
            }
            return sOut;
        }

        /// <summary>Deslocamento lateral (m) da troca em andamento: senoide de 0 a <paramref name="largura"/> em <paramref name="dur"/> s.
        /// A aceleração lateral máxima de uma senoide é largura·(π/dur)²/2 — com 3,5 m em 2,5 s ≈ 2,8 m/s²; a duração cresce até caber.</summary>
        public static float Lateral(float t, float dur, float largura) => largura * 0.5f * (1f - Mathf.Cos(Mathf.PI * Mathf.Clamp01(t / dur)));
        public static float DuracaoPara(float largura) => Mathf.Clamp(Mathf.PI * Mathf.Sqrt(largura / (2f * TrocaALateral)), TrocaDuracao.x, TrocaDuracao.y + 1f);
    }
}
