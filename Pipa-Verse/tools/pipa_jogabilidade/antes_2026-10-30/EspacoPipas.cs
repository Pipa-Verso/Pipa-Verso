using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// 21/10/2026 (Eduardo: "Precisa espalhar mais essas pipas pelo céu, elas não podem ficar muito perto umas das outras."):
    /// escolhe onde cada pipa da molecada fica no céu (alcance a favor do vento, altura e desvio de lado do Rival).
    /// Turma (crianças juntas num lugar de empinar): o céu é planejado de uma vez, como a molecada faz de verdade — quem está mais
    /// à frente (a favor do vento) empina mais baixo, quem está mais atrás sobe mais (as linhas de trás passam por cima), e dentro
    /// de cada altura as pipas abrem em leque na mesma ordem das crianças (as linhas não se cruzam). Depois molas espalham as
    /// pipas (pipa com pipa, pipa com linha, linha com linha) e uma busca local ajusta quem ainda ficou abaixo de algum mínimo.
    /// Solto na rua: escolhe sozinho, longe de tudo que já está no céu.
    /// Mínimos do plano: DIST_PLANO entre pipas, PIPA_LINHA_PLANO de pipa até linha de outra, LINHAS_PLANO entre linhas
    /// (esticadas ou com barriga) e, perto das mãos, PERTO_MAO_PLANO × distância entre as mãos; linha e pipa livres de prédio,
    /// laje, poste e estátua (colisores da cena), de árvore (dados da FlorestaReelo, que não dependem dos colisores de tronco
    /// criados perto da câmera) e dos cabos da rede elétrica (malhas de RedeEletrica, que não têm colisor).
    /// Tudo roda aos poucos (PlanejarCeu, alguns ms por quadro) numa corrotina do Missao.
    /// Classe estática (não é MonoBehaviour).
    /// </summary>
    public static class EspacoPipas
    {
        // ------------------------------------------------------------------ o que vale NO AR (medido em tools/ue/rs/t17_medir3.cs)
        /// <summary>Distância mínima (m) entre duas pipas no ar, com vaivém e rajada (o pedido: 12–15 m).</summary>
        public const float DIST_MIN = 12f;
        /// <summary>Distância mínima (m) entre duas linhas no ar (com a barriga), a partir de LINHA_PERTO_MAO m das mãos. Perto das
        /// mãos as linhas ficam a ≥ 0,5 × a distância entre as mãos (nunca se cruzam).</summary>
        public const float LINHAS_MIN = 2f;
        /// <summary>Nos primeiros metros a linha sai da mão da criança; duas crianças lado a lado ficam a ≥ 2,2 m.</summary>
        public const float LINHA_PERTO_MAO = 8f;

        // ------------------------------------------------------------------ planejamento (o lugar de cada pipa, com folga para o voo)
        /// <summary>Mínimo entre os lugares de duas pipas (m). No ar cada pipa balança ~1,5 m do lugar (vaivém + rajada, as vizinhas
        /// quase juntas — FaseOnda): fica ≥ DIST_MIN. 22/10/2026: era 19,5 m e, com a linha até 135 m, as turmas grandes subiam
        /// para 60–130 m e ±99 m de lado (do chão o céu parecia vazio).</summary>
        public const float DIST_PLANO = 15.5f;
        /// <summary>Mínimo entre o lugar de uma pipa e a linha de outra (m).</summary>
        public const float PIPA_LINHA_PLANO = 5.5f;
        /// <summary>Mínimo entre duas linhas (m), esticadas ou com barriga, a partir de LINHA_PERTO_MAO m das mãos.</summary>
        public const float LINHAS_PLANO = 3.5f;
        /// <summary>Perto das mãos: as linhas nunca se aproximam mais que esta fração da distância entre as mãos.</summary>
        public const float PERTO_MAO_PLANO = 0.55f;
        /// <summary>As molas espalham mais que o mínimo (folga para o voo): DIST_PLANO × 1,1 entre pipas, PIPA_LINHA_PLANO × 1,4 de
        /// pipa até linha. Quem fica abaixo de algum mínimo (folga &lt; 1) passa pela busca local.</summary>
        const float MOLA_PIPAS = 1.1f, MOLA_LINHA = 1.4f, MOLA_LINHAS = 1.7f;
        /// <summary>Folga aceita no plano (1 = todos os mínimos acima).</summary>
        public const float FOLGA_MINIMA = 1f;
        /// <summary>Linha sobrando (m) usada para desenhar a barriga no planejamento (no ar a molecada deixa SOBRA_LINHA).</summary>
        const float SOBRA_PLANO = 1.6f;

        // ------------------------------------------------------------------ jeito de empinar da molecada (Rival)
        /// <summary>assistStrength da pipa da molecada empinando. O Rival usa 6 (a pipa escorregava até 30 m do lugar dela e
        /// encostava na do vizinho); caçando continua 25. Com 30 a pipa fica em média a 0,8 m do lugar e ainda balança ~2,9 m
        /// (vaivém + rajada) e gira o bico ~70° — medido em tools/ue/rs/t17_medir3.cs (MOVIMENTO), sequência de quadros em
        /// tools/agentes_21-10/T17_pipas_espalhadas/v3/provas.</summary>
        public const float FIRMEZA = 30f;
        /// <summary>Linha sobrando (m) que a molecada deixa no ar (Rival.sobraLinha; o padrão do Rival é 3 m). Pipa empinando puxa e a
        /// linha fica esticada, só com a barriguinha do peso — com 3 m sobrando a linha de 70 m caía 7 m no meio.</summary>
        public const float SOBRA_LINHA = 1f;
        /// <summary>Linha usada no lugar escolhido (m). 22/10/2026: até 90 m (era 135) — a pipa fica grande e a linha visível do chão.</summary>
        public const float LINHA_USO_MIN = 30f, LINHA_USO_MAX = 90f;
        /// <summary>Altura do lugar acima da mão (m): pipa bem visível de onde a turma está (como na Captura 115740) e acima dos
        /// telhados; no ar o vaivém leva até ~3 m acima (teto ~70 m).</summary>
        public const float ALTURA_MIN = 20f, ALTURA_MAX = 64f;
        /// <summary>Linha no carretel das crianças (m): o lugar mais longe (90) + vaivém (3,5) + sobra (1) &lt; 100 — a pipa nunca
        /// fica presa no fim do carretel.</summary>
        public const float LINHA_NPC = 100f;
        /// <summary>Janela do vento: ângulo da linha com o chão e para o lado (graus) que uma pipa de verdade aceita.</summary>
        const float ELEV_MIN = 24f, ELEV_MAX = 76f, LADO_MAX = 55f;

        /// <summary>Lugar de uma pipa no céu. <c>vazia</c> = criança ainda sem lugar (PlanejarCeu preenche); é ignorada.</summary>
        public struct Ocupada { public Vector3 mao, alvo; public bool vazia; }

        /// <summary>O mesmo "lado" do Rival (Tri.Cruz(up, vento)).</summary>
        public static Vector3 Lado(Vector3 aFavor) => Tri.Cruz(Vector3.up, aFavor).normalized;

        /// <summary>Ponto do céu onde o Rival segura a pipa (sem o vaivém).</summary>
        public static Vector3 Alvo(Vector3 mao, Vector3 aFavor, float alcance, float altura, float desvio)
            => mao + aFavor * alcance + Lado(aFavor) * desvio + Vector3.up * altura;

        /// <summary>Fase do vaivém do Rival: uma onda de vento larga passando pelo céu — pipas a 20 m uma da outra balançam quase juntas
        /// (diferença de ~0,1 rad), longe uma da outra o balanço desencontra.</summary>
        public static float FaseOnda(Vector3 alvo, Vector3 aFavor) => Vector3.Dot(alvo, aFavor) * 0.006f + Vector3.Dot(alvo, Lado(aFavor)) * 0.005f;

        /// <summary>Lugar dentro da janela do vento (linha 30–90 m, 24°–76° do chão, até 55° para o lado, 20–64 m acima da mão)?</summary>
        public static bool NaJanela(Vector3 mao, Vector3 alvo, Vector3 aFavor)
        {
            var r = alvo - mao; float L = r.magnitude;
            if (L < LINHA_USO_MIN || L > LINHA_USO_MAX) return false;
            float fr = Vector3.Dot(r, aFavor), la = Vector3.Dot(r, Lado(aFavor)), hz = Mathf.Sqrt(fr * fr + la * la);
            float el = Mathf.Atan2(r.y, hz) * Mathf.Rad2Deg, az = Mathf.Abs(Mathf.Atan2(la, fr)) * Mathf.Rad2Deg;
            return fr > 0f && el >= ELEV_MIN && el <= ELEV_MAX && az <= LADO_MAX && r.y >= ALTURA_MIN && r.y <= ALTURA_MAX;
        }

        /// <summary>O ponto mais perto de <paramref name="p"/> dentro da janela do vento desta criança (com folga de 3 m/2°), acima
        /// da inclinação mínima livre dela (medida a −30°, 0° e +30° para o lado; interpolada).</summary>
        static Vector3 NaJanelaPerto(Vector3 mao, Vector3 p, Vector3 aFavor, float elE, float elC, float elD)
        {
            var lado = Lado(aFavor); var r = p - mao;
            float fr = Vector3.Dot(r, aFavor), la = Vector3.Dot(r, lado), hz = Mathf.Sqrt(fr * fr + la * la);
            float L = Mathf.Clamp(r.magnitude, LINHA_USO_MIN + 3f, LINHA_USO_MAX - 3f);
            float az = Mathf.Clamp(Mathf.Atan2(la, Mathf.Max(fr, 0.01f)) * Mathf.Rad2Deg, -(LADO_MAX - 2f), LADO_MAX - 2f);
            float elMin = az < 0f ? Mathf.Lerp(elC, elE, Mathf.Min(1f, -az / 30f)) : Mathf.Lerp(elC, elD, Mathf.Min(1f, az / 30f));
            float el = Mathf.Clamp(Mathf.Atan2(r.y, hz) * Mathf.Rad2Deg, Mathf.Max(ELEV_MIN + 2f, elMin + 2f), ELEV_MAX - 2f);
            float e = el * Mathf.Deg2Rad, a = az * Mathf.Deg2Rad;
            // altura dentro de ALTURA_MIN..ALTURA_MAX (com 2 m de folga): mantém o ângulo e encurta/solta linha
            L = Mathf.Clamp(L, (ALTURA_MIN + 2f) / Mathf.Sin(e), (ALTURA_MAX - 2f) / Mathf.Sin(e));
            L = Mathf.Clamp(L, LINHA_USO_MIN + 3f, LINHA_USO_MAX - 3f);
            return Alvo(mao, aFavor, L * Mathf.Cos(e) * Mathf.Cos(a), L * Mathf.Sin(e), L * Mathf.Cos(e) * Mathf.Sin(a));
        }

        static void Decompor(Vector3 mao, Vector3 alvo, Vector3 aFavor, out float alcance, out float altura, out float desvio)
        {
            var r = alvo - mao; alcance = Vector3.Dot(r, aFavor); desvio = Vector3.Dot(r, Lado(aFavor)); altura = r.y;
        }

        // ================================================================== solto (uma criança sozinha)
        /// <summary>
        /// Ajusta alcance/altura/desvio desta pipa: fica com o jeito pedido se o lugar estiver livre; senão sorteia na janela do vento
        /// e fica com a posição mais folgada. Com <paramref name="substituir"/> ≥ 0 troca aquela entrada e a ignora; senão acrescenta.
        /// Devolve a folga (≥ 1 = todas as regras de planejamento respeitadas).
        /// </summary>
        public static float Escolher(Vector3 mao, Vector3 aFavor, List<Ocupada> ocupadas, int semente, ref float alcance, ref float altura, ref float desvio,
            int substituir = -1)
        {
            var r = new Escolha { alcance = alcance, altura = altura, desvio = desvio };
            var it = EscolherAosPoucos(mao, aFavor, ocupadas, semente, r, substituir, float.MaxValue);
            while (it.MoveNext()) { }
            alcance = r.alcance; altura = r.altura; desvio = r.desvio;
            return r.folga;
        }

        /// <summary>Jeito pedido (entra) e escolhido (sai) de um solto, e a folga do lugar escolhido.</summary>
        public sealed class Escolha { public float alcance, altura, desvio, folga; }

        /// <summary>Escolher aos poucos (devolve o controle a cada <paramref name="msPorQuadro"/> ms de conta).</summary>
        public static System.Collections.IEnumerator EscolherAosPoucos(Vector3 mao, Vector3 aFavor, List<Ocupada> ocupadas, int semente,
            Escolha r, int substituir, float msPorQuadro)
        {
            var fatia = System.Diagnostics.Stopwatch.StartNew();
            var perto = new List<Ocupada>();
            for (int i = 0; i < ocupadas.Count; i++)
                if (i != substituir && !ocupadas[i].vazia && (ocupadas[i].mao - mao).sqrMagnitude < 260f * 260f) perto.Add(ocupadas[i]);
            var rnd = new System.Random(semente * 7919 + 17);
            float melhor = -1f; var bAlvo = Alvo(mao, aFavor, r.alcance, r.altura, r.desvio);
            for (int t = 0; t <= 900; t++)
            {
                if (fatia.Elapsed.TotalMilliseconds > msPorQuadro) { yield return null; fatia.Restart(); }
                Vector3 alvo;
                if (t == 0) alvo = Alvo(mao, aFavor, r.alcance, r.altura, r.desvio);
                else
                {
                    float L = Mathf.Lerp(35f, 85f, (float)rnd.NextDouble());
                    float el = Mathf.Lerp(28f, 62f, (float)rnd.NextDouble()) * Mathf.Deg2Rad, az = ((float)rnd.NextDouble() * 2f - 1f) * 45f * Mathf.Deg2Rad;
                    alvo = Alvo(mao, aFavor, L * Mathf.Cos(el) * Mathf.Cos(az), L * Mathf.Sin(el), L * Mathf.Cos(el) * Mathf.Sin(az));
                }
                if (!NaJanela(mao, alvo, aFavor)) continue;
                float f = Folga(mao, alvo, perto, melhor);
                if (f > melhor && CeuLivre(mao, alvo)) { melhor = f; bAlvo = alvo; if (f >= 1.3f) break; }
            }
            float a1, a2, a3;
            Decompor(mao, bAlvo, aFavor, out a1, out a2, out a3);
            r.alcance = a1; r.altura = a2; r.desvio = a3; r.folga = melhor;
            var nova = new Ocupada { mao = mao, alvo = bAlvo };
            if (substituir >= 0 && substituir < ocupadas.Count) ocupadas[substituir] = nova; else ocupadas.Add(nova);
        }

        /// <summary>Daqui (mão da criança) dá para empinar de verdade? Das 15 direções do meio da janela do vento (40°, 50° e 60° do
        /// chão; reto e 20°/40° para cada lado; linha de 65 m), pelo menos <paramref name="minimo"/> (turma 10; solto, que escolhe sozinho para onde soltar, 5) com a linha e a pipa
        /// livres de prédio, árvore e fio.
        /// Usado pelo Missao para não pôr criança empinando colada em parede, debaixo de laje ou de árvore.</summary>
        public static bool TemCeu(Vector3 mao, Vector3 aFavor, int minimo = 10)
        {
            int livres = 0, testadas = 0;
            for (int el = 40; el <= 60; el += 10)
                for (int az = -40; az <= 40; az += 20)
                {
                    float L = 65f, e = el * Mathf.Deg2Rad, a = az * Mathf.Deg2Rad; testadas++;
                    if (CeuLivre(mao, Alvo(mao, aFavor, L * Mathf.Cos(e) * Mathf.Cos(a), L * Mathf.Sin(e), L * Mathf.Cos(e) * Mathf.Sin(a)))) livres++;
                    if (livres >= minimo) return true;
                    if (livres + (15 - testadas) < minimo) return false;
                }
            return false;
        }

        // ================================================================== turma (crianças juntas num lugar de empinar)
        /// <summary>
        /// Lugares de uma TURMA inteira. 1) Camadas de altura (até 8 pipas por camada, no máximo 4 camadas, de ~25 m a ~60 m acima
        /// da mão): as crianças da frente (a favor do vento) ficam na camada mais baixa,
        /// as de trás nas mais altas (as linhas de trás sobem mais inclinadas e passam por cima). 2) Em cada camada as pipas ficam
        /// numa fileira atravessada ao vento, DIST_PLANO + 1 m uma da outra, desencontradas da camada de baixo (zigue-zague), e são
        /// dadas na mesma ordem de lado das crianças (as linhas abrem em leque sem se cruzar). 3) Busca local: a pipa mais apertada
        /// procura um lugar melhor por perto (nunca piora a menor folga da turma) até todas passarem nas regras com folga.
        /// Grava em <paramref name="ocupadas"/>[<paramref name="indices"/>[k]] e em <paramref name="saida"/>.
        /// Feito aos poucos: a cada <paramref name="msPorQuadro"/> ms de conta devolve o controle (yield) — o Missao roda numa
        /// corrotina, alguns ms por quadro, sem travar o jogo; a medição roda tudo de uma vez (Planejar).
        /// </summary>
        public static System.Collections.IEnumerator PlanejarAosPoucos(IList<Vector3> maos, IList<int> indices, Vector3 aFavor,
            List<Ocupada> ocupadas, int semente, Plano saida, float msPorQuadro)
        {
            int n = maos.Count;
            saida.alcance = new float[n]; saida.altura = new float[n]; saida.desvio = new float[n];
            var fatia = System.Diagnostics.Stopwatch.StartNew(); var relogio = System.Diagnostics.Stopwatch.StartNew(); long pausado = 0;
            if (n == 0) { saida.pronto = true; yield break; }
            var lado = Lado(aFavor);
            var w = new float[n]; var u = new float[n];
            float wF = float.MinValue, uC = 0f, yC = 0f, uMin = float.MaxValue, uMax = float.MinValue;
            for (int k = 0; k < n; k++)
            {
                w[k] = Vector3.Dot(maos[k], aFavor); u[k] = Vector3.Dot(maos[k], lado);
                wF = Mathf.Max(wF, w[k]); uC += u[k]; yC += maos[k].y; uMin = Mathf.Min(uMin, u[k]); uMax = Mathf.Max(uMax, u[k]);
            }
            uC /= n; yC /= n;
            float meiaTurma = (uMax - uMin) * 0.5f;
            // camadas: até 8 pipas por camada (22/10/2026: a turma grande abre em camadas e em leque, nunca sobe para 100 m+)
            int R = Mathf.Clamp(Mathf.CeilToInt(n / 8f), 1, 4);
            // a camada mais baixa fica acima do que tem em volta (casa, laje, poste): de cada criança, a menor inclinação com a linha
            // livre (a favor do vento e 30° para cada lado); vale a de 80% das crianças
            var minimas = new List<float>(); var elMinKid = new float[n, 3];
            for (int k = 0; k < n; k++)
            {
                if (fatia.Elapsed.TotalMilliseconds > msPorQuadro) { var p0 = relogio.ElapsedMilliseconds; yield return null; pausado += relogio.ElapsedMilliseconds - p0; fatia.Restart(); }
                for (int az = -30; az <= 30; az += 30)
                {
                    float el = 26f;
                    for (; el < 56f; el += 3f)
                    {
                        float e1 = el * Mathf.Deg2Rad, a1 = az * Mathf.Deg2Rad;
                        if (CeuLivre(maos[k], Alvo(maos[k], aFavor, 60f * Mathf.Cos(e1) * Mathf.Cos(a1), 60f * Mathf.Sin(e1), 60f * Mathf.Cos(e1) * Mathf.Sin(a1)))) break;
                    }
                    minimas.Add(el); elMinKid[k, az / 30 + 1] = el;
                }
            }
            minimas.Sort();
            saida.msEntorno = relogio.ElapsedMilliseconds - pausado;
            float eBaixa = Mathf.Clamp(minimas[Mathf.Min(minimas.Count - 1, (int)(minimas.Count * 0.8f))] + 2f, 28f, 46f), eAlta = Mathf.Max(eBaixa + 14f, 62f);
            var elev = new float[R];
            for (int r = 0; r < R; r++) elev[r] = R == 1 ? (eBaixa + eAlta) * 0.5f : Mathf.Lerp(eBaixa, eAlta, r / (float)(R - 1));
            // 22/10/2026: a altura de cada camada é fixa (pipa visível do chão onde a turma está): de ~25 m (a de baixo) a ~60 m (a de
            // cima), ~12 m entre camadas — com o zigue-zague de meia casa as vizinhas de camada ficam a ≥ DIST_PLANO
            float hBaixa = R == 1 ? 40f : R == 2 ? 31f : R == 3 ? 27f : 25f, hAlta = R == 1 ? 40f : R == 2 ? 50f : R == 3 ? 56f : 60f;
            const float S = DIST_PLANO + 1f;
            // camadas: da frente para trás
            var ordem = new List<int>(); for (int k = 0; k < n; k++) ordem.Add(k);
            ordem.Sort((a, b) => w[b].CompareTo(w[a]));
            var alvos = new Vector3[n];
            // quantas em cada camada: proporcional ao raio de chão dela (cos da inclinação) — a de baixo, mais longe, cabe mais
            var mCam = new int[R]; float somaC = 0f; for (int r = 0; r < R; r++) somaC += Mathf.Cos(elev[r] * Mathf.Deg2Rad);
            int dados = 0; var sobra = new float[R];
            for (int r = 0; r < R; r++) { float q = n * Mathf.Cos(elev[r] * Mathf.Deg2Rad) / somaC; mCam[r] = Mathf.FloorToInt(q); sobra[r] = q - mCam[r]; dados += mCam[r]; }
            while (dados < n) { int mr = 0; for (int r = 1; r < R; r++) if (sobra[r] > sobra[mr]) mr = r; mCam[mr]++; sobra[mr] = -1f; dados++; }
            int ini = 0;
            for (int r = 0; r < R; r++)
            {
                int m = mCam[r]; if (m == 0) continue;
                var camada = ordem.GetRange(ini, m); ini += m;
                camada.Sort((a, b) => u[a].CompareTo(u[b]));
                float e = elev[r] * Mathf.Deg2Rad, meia = (m - 1) * 0.5f * S + S * 0.25f;
                float H = R == 1 ? hBaixa : Mathf.Lerp(hBaixa, hAlta, r / (float)(R - 1));
                // longe o bastante para a pipa da ponta ficar dentro da janela do vento (≤ 48° para o lado da criança da ponta), e a
                // linha (com a altura da camada) até LINHA_USO_MAX − 5 m
                float rho = Mathf.Max(H / Mathf.Tan(e), (meia - meiaTurma) / Mathf.Tan(48f * Mathf.Deg2Rad));
                rho = Mathf.Min(rho, Mathf.Sqrt(Mathf.Max(1f, (LINHA_USO_MAX - 5f) * (LINHA_USO_MAX - 5f) - H * H)));
                float desl = R > 1 ? ((r & 1) == 0 ? -0.25f : 0.25f) * S : 0f;
                for (int j = 0; j < m; j++)
                {
                    float U = uC + (j - (m - 1) * 0.5f) * S + desl;
                    alvos[camada[j]] = aFavor * (wF + rho) + lado * U + Vector3.up * (yC + H);
                }
            }
            // os de fora (outras turmas/soltos já no céu) por perto
            var fora = new List<Ocupada>(); var dentro = new HashSet<int>(indices);
            var c0 = Vector3.zero; foreach (var mm in maos) c0 += mm; c0 /= n;
            for (int i = 0; i < ocupadas.Count; i++)
                if (!dentro.Contains(i) && !ocupadas[i].vazia && (ocupadas[i].mao - c0).sqrMagnitude < 320f * 320f) fora.Add(ocupadas[i]);
            // espalhar (como molas que se empurram): cada pipa a menos de DIST_PLANO × MOLA_PIPAS de outra, ou a menos de
            // PIPA_LINHA_PLANO × MOLA_LINHA da linha reta de outra, é empurrada para longe; depois volta para dentro da janela do vento e para cima do que tem em
            // volta (a inclinação mínima livre daquela criança, medida acima). Só distâncias retas: rápido. As linhas com barriga e
            // o cenário são conferidos depois, na busca.
            {
                var mov = new Vector3[n]; float dAlvo = DIST_PLANO * MOLA_PIPAS, dLinha = PIPA_LINHA_PLANO * MOLA_LINHA, dLinhas = LINHAS_PLANO * MOLA_LINHAS;
                for (int pas = 0; pas < 300; pas++)
                {
                    if (fatia.Elapsed.TotalMilliseconds > msPorQuadro) { var p0 = relogio.ElapsedMilliseconds; yield return null; pausado += relogio.ElapsedMilliseconds - p0; fatia.Restart(); }
                    float maior = 0f;
                    for (int k = 0; k < n; k++)
                    {
                        var F = Vector3.zero;
                        for (int j = 0; j < n + fora.Count; j++)
                        {
                            if (j == k) continue;
                            var pj = j < n ? alvos[j] : fora[j - n].alvo; var mj = j < n ? maos[j] : fora[j - n].mao;
                            var dv = alvos[k] - pj; float d = dv.magnitude;
                            if (d < dAlvo) F += (d > 1e-3f ? dv / d : new Vector3(k - j, 1f, j - k).normalized) * (dAlvo - d) * 0.5f;
                            // da linha reta da outra (e a outra pipa da minha linha)
                            var ab = pj - mj; float t = Mathf.Clamp01(Vector3.Dot(alvos[k] - mj, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                            var qv = alvos[k] - (mj + ab * t); float dq = qv.magnitude;
                            if (t > 0.05f && t < 0.97f && dq < dLinha) F += (dq > 1e-3f ? qv / dq : Vector3.up) * (dLinha - dq) * 0.5f;
                            // linha com linha (retas, a partir de LINHA_PERTO_MAO m das mãos): a pipa leva a linha junto — empurra a pipa
                            // na direção que afasta os pontos mais perto, mais forte quando o ponto fica perto da mão
                            var ak = alvos[k] - maos[k]; float lk = ak.magnitude, lj = ab.magnitude;
                            if (lk > LINHA_PERTO_MAO + 1f && lj > LINHA_PERTO_MAO + 1f)
                            {
                                var ik = maos[k] + ak * (LINHA_PERTO_MAO / lk); var ij = mj + ab * (LINHA_PERTO_MAO / lj);
                                PontosMaisPerto(ik, alvos[k], ij, pj, out var pk, out var pjj, out float tk);
                                var sep = pk - pjj; float dl = sep.magnitude;
                                if (dl < dLinhas) F += (dl > 1e-3f ? sep / dl : Vector3.up) * ((dLinhas - dl) * 0.5f / Mathf.Max(0.25f, tk));
                            }
                        }
                        mov[k] = Vector3.ClampMagnitude(F, 3f);
                        maior = Mathf.Max(maior, mov[k].magnitude);
                    }
                    for (int k = 0; k < n; k++) alvos[k] = NaJanelaPerto(maos[k], alvos[k] + mov[k], aFavor, elMinKid[k, 0], elMinKid[k, 1], elMinKid[k, 2]);
                    if (maior < 0.05f) break;
                }
            }
            saida.msMolas = relogio.ElapsedMilliseconds - pausado - saida.msEntorno;
            // lugar provisório (já espalhado pelas molas): quem chama pode usar enquanto a busca termina
            for (int k = 0; k < n; k++)
            {
                float a1, a2, a3;
                Decompor(maos[k], alvos[k], aFavor, out a1, out a2, out a3);
                saida.alcance[k] = a1; saida.altura[k] = a2; saida.desvio[k] = a3;
            }
            saida.provisorio = true;
            { var p0 = relogio.ElapsedMilliseconds; yield return null; pausado += relogio.ElapsedMilliseconds - p0; fatia.Restart(); }
            // folga de cada pipa (lugar fora da janela ou batendo em cenário = −1)
            var livre = new bool[n];
            for (int k = 0; k < n; k++)
            {
                if (fatia.Elapsed.TotalMilliseconds > msPorQuadro) { var p0 = relogio.ElapsedMilliseconds; yield return null; pausado += relogio.ElapsedMilliseconds - p0; fatia.Restart(); }
                livre[k] = NaJanela(maos[k], alvos[k], aFavor) && CeuLivre(maos[k], alvos[k]);
            }
            // folga de cada par (matriz) e de cada pipa contra os de fora; folga[k] = a menor delas
            var par = new float[n, n]; var foraF = new float[n]; var folga = new float[n];
            var linhas = new LinhaPlano[n]; for (int k = 0; k < n; k++) { linhas[k] = new LinhaPlano(); linhas[k].Definir(maos[k], alvos[k]); }
            var linhasFora = new LinhaPlano[fora.Count]; for (int i = 0; i < fora.Count; i++) { linhasFora[i] = new LinhaPlano(); linhasFora[i].Definir(fora[i].mao, fora[i].alvo); }
            float FolgaFora(LinhaPlano a, float corte)
            {
                float f = float.MaxValue;
                foreach (var o in linhasFora) { f = Mathf.Min(f, FolgaLinhas(a, o, corte)); if (f <= corte) return f; }
                return f;
            }
            for (int k = 0; k < n; k++)
            {
                if (fatia.Elapsed.TotalMilliseconds > msPorQuadro) { var p0 = relogio.ElapsedMilliseconds; yield return null; pausado += relogio.ElapsedMilliseconds - p0; fatia.Restart(); }
                foraF[k] = FolgaFora(linhas[k], -1f);
                for (int j = k + 1; j < n; j++) par[k, j] = par[j, k] = FolgaLinhas(linhas[k], linhas[j], -1f);
            }
            void Recalcular(int k)
            {
                float f = livre[k] ? foraF[k] : -1f;
                for (int j = 0; j < n; j++) if (j != k) f = Mathf.Min(f, par[k, j]);
                folga[k] = f;
            }
            for (int k = 0; k < n; k++) Recalcular(k);
            // folga de um lugar candidato para k (para cedo quando já não passa de "corte")
            var cand_ = new LinhaPlano();
            float FolgaCand(int k, Vector3 alvo, float corte)
            {
                for (int j = 0; j < n; j++)
                    if (j != k && Vector3.Distance(alvo, alvos[j]) / DIST_PLANO <= corte) return corte;
                cand_.Definir(maos[k], alvo);
                float f = FolgaFora(cand_, corte);
                for (int j = 0; j < n && f > corte; j++) if (j != k) f = Mathf.Min(f, FolgaLinhas(cand_, linhas[j], corte));
                return f;
            }
            // busca local: só para quem ficou abaixo da FOLGA_MINIMA (ou com cenário no caminho): a mais apertada procura lugar
            // melhor por perto ou em qualquer ponto da janela; nunca piora a menor folga da turma
            var rnd = new System.Random(semente * 104729 + 7);
            float Rr() => (float)rnd.NextDouble() * 2f - 1f;
            var travada = new int[n];
            int maxIt = 4 * n, semMelhora = 0; float melhorMin = float.MinValue;
            for (int it = 0; it < maxIt && semMelhora < 3 * n; it++)
            {
                if (fatia.Elapsed.TotalMilliseconds > msPorQuadro) { var p0 = relogio.ElapsedMilliseconds; yield return null; pausado += relogio.ElapsedMilliseconds - p0; fatia.Restart(); }
                int k = -1; float pior = float.MaxValue;
                for (int j = 0; j < n; j++) if (travada[j] < 3 && folga[j] < pior) { pior = folga[j]; k = j; }
                if (k < 0 || pior >= FOLGA_MINIMA) break;
                if (pior > melhorMin + 0.005f) { melhorMin = pior; semMelhora = 0; } else semMelhora++;
                bool melhorou = false;
                for (int t = 0; t < 36; t++)
                {
                    if (fatia.Elapsed.TotalMilliseconds > msPorQuadro) { var p1 = relogio.ElapsedMilliseconds; yield return null; pausado += relogio.ElapsedMilliseconds - p1; fatia.Restart(); }
                    float raio = t < 12 ? 4f : t < 24 ? 9f : 16f;
                    Vector3 cand;
                    if (t < 24) cand = alvos[k] + new Vector3(Rr(), Rr() * 0.7f, Rr()) * raio;
                    else
                    {   // longe do lugar atual: qualquer ponto da janela do vento desta criança
                        float L = Mathf.Lerp(LINHA_USO_MIN + 5f, LINHA_USO_MAX - 5f, (Rr() + 1f) * 0.5f);
                        float el = Mathf.Lerp(ELEV_MIN + 4f, ELEV_MAX - 2f, (Rr() + 1f) * 0.5f) * Mathf.Deg2Rad, az = Rr() * (LADO_MAX - 4f) * Mathf.Deg2Rad;
                        cand = Alvo(maos[k], aFavor, L * Mathf.Cos(el) * Mathf.Cos(az), L * Mathf.Sin(el), L * Mathf.Cos(el) * Mathf.Sin(az));
                    }
                    if (!NaJanela(maos[k], cand, aFavor)) continue;
                    float f = FolgaCand(k, cand, folga[k] + 0.005f);
                    if (f <= folga[k] + 0.005f) continue;
                    if (!CeuLivre(maos[k], cand)) continue;
                    alvos[k] = cand; livre[k] = true; melhorou = true; linhas[k].Definir(maos[k], cand);
                    foraF[k] = FolgaFora(linhas[k], -1f);
                    for (int j = 0; j < n; j++) if (j != k) par[k, j] = par[j, k] = FolgaLinhas(linhas[k], linhas[j], -1f);
                    Recalcular(k);
                    if (folga[k] >= FOLGA_MINIMA + 0.03f) break;
                }
                if (melhorou)
                {
                    for (int j = 0; j < n; j++) if (j != k) Recalcular(j);
                    for (int j = 0; j < n; j++) travada[j] = 0;
                }
                else travada[k]++;
            }
            saida.ruins = 0; saida.folgaMin = float.MaxValue;
            for (int k = 0; k < n; k++)
            {
                if (folga[k] < FOLGA_MINIMA) saida.ruins++;
                saida.folgaMin = Mathf.Min(saida.folgaMin, folga[k]);
                float a1, a2, a3;
                Decompor(maos[k], alvos[k], aFavor, out a1, out a2, out a3);
                saida.alcance[k] = a1; saida.altura[k] = a2; saida.desvio[k] = a3;
                ocupadas[indices[k]] = new Ocupada { mao = maos[k], alvo = alvos[k] };
            }
            saida.msConta = relogio.ElapsedMilliseconds - pausado;
            saida.pronto = true;
        }

        /// <summary>Resultado do planejamento de uma turma (na mesma ordem das mãos). ruins = quantas ficaram abaixo da FOLGA_MINIMA.</summary>
        public sealed class Plano
        {
            public float[] alcance, altura, desvio;
            /// <summary>Quantas ficaram com folga &lt; 1 e a menor folga da turma.</summary>
            public int ruins; public float folgaMin;
            /// <summary>Turma (grupo do Missao) deste plano.</summary>
            public int grupo;
            /// <summary>Tempo de conta (ms), sem contar os quadros de espera.</summary>
            public long msConta, msEntorno, msMolas;
            /// <summary>provisorio: já tem o lugar espalhado pelas molas (antes da busca); pronto: terminou.</summary>
            public bool provisorio, pronto;
        }

        /// <summary>
        /// O céu de TODOS os empinadores ainda "vazios" em <paramref name="ocupadas"/> (mesma ordem de <paramref name="grupoDe"/>),
        /// aos poucos: 1) de cada turma (grupos 0–3), o lugar já espalhado pelas molas (rápido) — todas as turmas recebem um lugar
        /// bom logo no começo; 2) a busca de cada turma até o fim; 3) os soltos (grupo 4+), um a um (Escolher), longe de tudo.
        /// <paramref name="alcance"/>/<paramref name="altura"/>/<paramref name="desvio"/> trazem o jeito atual de cada um e recebem
        /// o novo; <paramref name="aplicar"/>(k) avisa quando o lugar de k mudou. O Missao roda numa corrotina; a medição, de uma vez.
        /// </summary>
        public static System.Collections.IEnumerator PlanejarCeu(IList<int> grupoDe, List<Ocupada> ocupadas, Vector3 aFavor,
            float[] alcance, float[] altura, float[] desvio, float msPorQuadro, System.Action<int> aplicar, List<Plano> planos = null)
        {
            var turmas = new List<(List<int> idx, Plano p, System.Collections.IEnumerator it)>();
            for (int g = 0; g < 4; g++)
            {
                var maos = new List<Vector3>(); var idx = new List<int>();
                for (int k = 0; k < ocupadas.Count && k < grupoDe.Count; k++)
                    if (grupoDe[k] == g && ocupadas[k].vazia) { maos.Add(ocupadas[k].mao); idx.Add(k); }
                if (idx.Count == 0) continue;
                var p = new Plano { grupo = g };
                turmas.Add((idx, p, PlanejarAosPoucos(maos, idx, aFavor, ocupadas, g * 31 + 5, p, msPorQuadro)));
                planos?.Add(p);
            }
            void Passar((List<int> idx, Plano p, System.Collections.IEnumerator it) t)
            {
                for (int j = 0; j < t.idx.Count; j++)
                {
                    int k = t.idx[j]; alcance[k] = t.p.alcance[j]; altura[k] = t.p.altura[j]; desvio[k] = t.p.desvio[j];
                    aplicar?.Invoke(k);
                }
            }
            // 1) o lugar das molas de cada turma
            foreach (var t in turmas)
            {
                while (t.it.MoveNext()) { if (t.p.provisorio) break; yield return null; }
                Passar(t);
                yield return null;
            }
            // 2) a busca de cada turma até o fim
            foreach (var t in turmas)
            {
                while (t.it.MoveNext()) yield return null;
                Passar(t);
            }
            // 3) os soltos
            for (int k = 0; k < ocupadas.Count && k < grupoDe.Count; k++)
            {
                if (grupoDe[k] < 4 || !ocupadas[k].vazia) continue;
                var esc = new Escolha { alcance = alcance[k], altura = altura[k], desvio = desvio[k] };
                var it = EscolherAosPoucos(ocupadas[k].mao, aFavor, ocupadas, k, esc, k, msPorQuadro);
                while (it.MoveNext()) yield return null;
                alcance[k] = esc.alcance; altura[k] = esc.altura; desvio[k] = esc.desvio;
                aplicar?.Invoke(k);
                yield return null;
            }
        }

        /// <summary>Planejar tudo de uma vez (medição). Devolve quantas ficaram com folga &lt; 1.</summary>
        public static int Planejar(IList<Vector3> maos, IList<int> indices, Vector3 aFavor, List<Ocupada> ocupadas, int semente,
            float[] alcance, float[] altura, float[] desvio)
        {
            var p = new Plano();
            var it = PlanejarAosPoucos(maos, indices, aFavor, ocupadas, semente, p, float.MaxValue);
            while (it.MoveNext()) { }
            for (int k = 0; k < maos.Count; k++) { alcance[k] = p.alcance[k]; altura[k] = p.altura[k]; desvio[k] = p.desvio[k]; }
            UltimoPlano = p;
            return p.ruins;
        }

        /// <summary>Medição: o último plano feito por Planejar.</summary>
        public static Plano UltimoPlano;

        // ================================================================== regras
        /// <summary>Menor folga (razão distância/mínimo; ≥ 1 = livre) desta pipa contra as outras. Para cedo em ≤ <paramref name="corte"/>.</summary>
        public static float Folga(Vector3 mao, Vector3 alvo, List<Ocupada> outras, float corte = -1f)
        {
            float f = float.MaxValue;
            tmpA.Definir(mao, alvo);
            foreach (var o in outras)
            {
                float kk = Vector3.Distance(alvo, o.alvo) / DIST_PLANO;
                if (kk <= corte) return kk;
                tmpB.Definir(o.mao, o.alvo);
                f = Mathf.Min(f, FolgaLinhas(tmpA, tmpB, corte));
                if (f <= corte) return f;
            }
            return f;
        }

        /// <summary>Folga entre duas pipas (as duas direções: é simétrica).</summary>
        public static float FolgaPar(Vector3 maoA, Vector3 alvoA, Vector3 maoB, Vector3 alvoB, float corte = -1f)
        {
            tmpA.Definir(maoA, alvoA); tmpB.Definir(maoB, alvoB);
            return FolgaLinhas(tmpA, tmpB, corte);
        }

        const int SEG_CURVA = 8;
        /// <summary>Linha planejada: os pontos da curva esticada (sem sobra) e com a barriga de SOBRA_PLANO — no ar ela fica entre as
        /// duas. [0] mão, [1] a LINHA_PERTO_MAO m dela, depois SEG_CURVA trechos até a pipa.</summary>
        sealed class LinhaPlano
        {
            public Vector3 mao, alvo; public float barriga;
            public readonly Vector3[] c0 = new Vector3[SEG_CURVA + 2], c1 = new Vector3[SEG_CURVA + 2];
            public void Definir(Vector3 m, Vector3 a)
            {
                mao = m; alvo = a; barriga = Barriga(Vector3.Distance(m, a), SOBRA_PLANO);
                Curva(m, a, 0f, c0); Curva(m, a, SOBRA_PLANO, c1);
            }
        }
        static readonly LinhaPlano tmpA = new LinhaPlano(), tmpB = new LinhaPlano();

        /// <summary>Folga entre duas linhas planejadas: pipa-pipa, pipa até a linha da outra, linha-linha (longe das mãos) e perto
        /// das mãos. Para as linhas vale a pior combinação de esticada/com barriga de cada uma. Para cedo em ≤ <paramref name="corte"/>.</summary>
        static float FolgaLinhas(LinhaPlano A, LinhaPlano B, float corte)
        {
            float f = Vector3.Distance(A.alvo, B.alvo) / DIST_PLANO;
            if (f <= corte) return f;
            // linhas retas a mais de 20 m: com a barriga (≤ 8 m) nenhuma regra de linha chega perto
            if (DistSegSeg(A.mao, A.alvo, B.mao, B.alvo) > 20f) return f;
            f = Mathf.Min(f, Mathf.Min(DistPontoPoli(A.alvo, B.c0), DistPontoPoli(A.alvo, B.c1)) / PIPA_LINHA_PLANO);
            f = Mathf.Min(f, Mathf.Min(DistPontoPoli(B.alvo, A.c0), DistPontoPoli(B.alvo, A.c1)) / PIPA_LINHA_PLANO);
            if (f <= corte) return f;
            float lim = PERTO_MAO_PLANO * Mathf.Min(3f, Vector3.Distance(A.mao, B.mao)) + 0.01f;
            float longe = DistPolis(A.c0, B.c0, out float perto);
            f = Mathf.Min(f, Mathf.Min(longe / LINHAS_PLANO, perto / lim));
            if (f <= corte) return f;
            // as outras combinações só podem aproximar até a soma das barrigas
            if ((longe - A.barriga - B.barriga) / LINHAS_PLANO >= f) return f;
            for (int c = 1; c < 4 && f > corte; c++)
            {
                longe = DistPolis((c & 1) == 0 ? A.c0 : A.c1, (c & 2) == 0 ? B.c0 : B.c1, out perto);
                f = Mathf.Min(f, Mathf.Min(longe / LINHAS_PLANO, perto / lim));
            }
            return f;
        }

        /// <summary>Barriga (m) do meio da linha, a mesma conta do Pipa.AtualizarVisual (sobra = linha que sobra).</summary>
        public static float Barriga(float dist, float sobra) => Mathf.Min(dist * 0.35f, Mathf.Sqrt(Mathf.Max(0f, sobra) * dist) * 0.5f) + dist * 0.01f;

        /// <summary>Ponto da linha com barriga em t (0 = mão, 1 = pipa), como o Pipa desenha.</summary>
        public static Vector3 PontoCurva(Vector3 mao, Vector3 pipa, float t, float barriga)
        {
            var p = Vector3.Lerp(mao, pipa, t); p.y -= barriga * 4f * t * (1f - t); return p;
        }

        static readonly Vector3[] ca = new Vector3[SEG_CURVA + 2], cb = new Vector3[SEG_CURVA + 2];

        /// <summary>Pontos da linha: [0] mão, [1] a LINHA_PERTO_MAO m dela, depois SEG_CURVA trechos até a pipa.</summary>
        static void Curva(Vector3 mao, Vector3 pipa, float sobra, Vector3[] o)
        {
            float d = Vector3.Distance(mao, pipa), b = Barriga(d, sobra), t0 = Mathf.Min(0.5f, LINHA_PERTO_MAO / Mathf.Max(d, 0.01f));
            o[0] = mao;
            for (int i = 0; i <= SEG_CURVA; i++) o[i + 1] = PontoCurva(mao, pipa, Mathf.Lerp(t0, 1f, i / (float)SEG_CURVA), b);
        }

        /// <summary>Menor distância entre duas linhas (pontos de Curva) longe das mãos; em <paramref name="pertoMao"/> a menor
        /// envolvendo o trecho junto de alguma mão.</summary>
        static float DistPolis(Vector3[] a, Vector3[] b, out float pertoMao)
        {
            float m = float.MaxValue; pertoMao = float.MaxValue;
            for (int i = 0; i <= SEG_CURVA; i++) for (int j = 0; j <= SEG_CURVA; j++)
            {
                float d = DistSegSeg(a[i], a[i + 1], b[j], b[j + 1]);
                if (i == 0 || j == 0) { if (d < pertoMao) pertoMao = d; } else if (d < m) m = d;
            }
            return m;
        }

        static float DistPontoPoli(Vector3 p, Vector3[] c)
        {
            float m = float.MaxValue;
            for (int i = 0; i <= SEG_CURVA; i++) m = Mathf.Min(m, DistPontoSeg(p, c[i], c[i + 1]));
            return m;
        }

        /// <summary>Menor distância entre duas linhas com barriga a partir de LINHA_PERTO_MAO m de cada mão; em
        /// <paramref name="pertoMao"/> a menor envolvendo o trecho junto de alguma mão.</summary>
        public static float DistCurvas(Vector3 maoA, Vector3 pipaA, Vector3 maoB, Vector3 pipaB, float sobra, out float pertoMao)
        {
            Curva(maoA, pipaA, sobra, ca); Curva(maoB, pipaB, sobra, cb);
            return DistPolis(ca, cb, out pertoMao);
        }

        /// <summary>Distância de um ponto à linha (planejamento: a mais perto entre esticada e com barriga).</summary>
        public static float DistPontoCurva(Vector3 p, Vector3 mao, Vector3 pipa)
        {
            Curva(mao, pipa, 0f, ca); Curva(mao, pipa, SOBRA_PLANO, cb);
            return Mathf.Min(DistPontoPoli(p, ca), DistPontoPoli(p, cb));
        }

        // ================================================================== céu livre (prédio, laje, poste, árvore)
        /// <summary>Raio (m) do tubo em volta da linha na ponta da pipa (junto da mão ele tem 0,7 m).</summary>
        const float CEU_MARGEM = 2.5f;
        /// <summary>
        /// A linha (esticada e com barriga, da mão até a pipa, como um tubo de 0,25 m junto da mão (+6 cm por metro) até CEU_MARGEM m, porque
        /// no voo a pipa anda alguns metros e a linha vai junto) e a pipa (raio de 8 m: no voo ela anda até ~5 m do lugar) sem prédio, laje, poste, estátua nem árvore. Prédios e
        /// postes têm colisor fixo na cena; as árvores vêm dos dados da FlorestaReelo (caixa de cada árvore, copa inclusive), que
        /// valem desde o começo — os colisores de tronco da floresta só nascem perto da câmera.
        /// </summary>
        public static bool CeuLivre(Vector3 mao, Vector3 alvo)
        {
            var d = alvo - mao; float L = d.magnitude;
            if (L < 2f) return false;
            float b = Barriga(L, SOBRA_PLANO);
            // a linha como um tubo que engrossa da mão (0,25 m, +6 cm por metro) até CEU_MARGEM: no voo a pipa anda alguns metros para os
            // lados e a linha vai junto, mais longe da mão mais ela anda; testada esticada e com a barriga
            for (int c = 0; c < 2; c++)
            {
                float bc = c == 0 ? Barriga(L, 0f) : b;
                var ant = mao + d / L * 1.5f;
                for (int i = 1; i <= 10; i++)
                {
                    float t = i / 10f;
                    var q = PontoCurva(mao, alvo, t, bc);
                    if (i == 10) q += d / L * 1.5f;
                    float raio = Mathf.Min(CEU_MARGEM, 0.25f + 0.06f * L * (t - 0.1f));   // raio no começo do trecho: 0,25 m junto da mão, +6 cm por metro
                    var s = q - ant; float sl = s.magnitude;
                    if (sl > 1e-3f && Physics.CheckCapsule(ant, q, raio, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
                    if (ArvoreNoCaminho(ant, q, raio) || FioNoCaminho(ant, q, raio)) return false;
                    ant = q;
                }
            }
            if (Physics.CheckSphere(alvo, 8f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
            return !ArvoreNoCaminho(alvo - Vector3.up * 3f, alvo + Vector3.up * 3f, 8f) && !FioNoCaminho(alvo - Vector3.up * 3f, alvo + Vector3.up * 3f, 8f);
        }

        const float CEL_ARV = 40f;
        static Dictionary<Vector2Int, List<Bounds>> arvores;
        /// <summary>Topo (y) da árvore mais alta de cada célula: trecho de linha acima dele nem testa as árvores da célula.</summary>
        static Dictionary<Vector2Int, float> topoCelula;

        /// <summary>Caixas das árvores da FlorestaReelo (modelo de perto × matriz), numa grade de 40 m. Lidas uma vez.</summary>
        static void CarregarArvores()
        {
            arvores = new Dictionary<Vector2Int, List<Bounds>>(); topoCelula = new Dictionary<Vector2Int, float>();
            var f = Object.FindFirstObjectByType<FlorestaReelo>();
            if (f == null || f.Matrizes == null || f.Modelos == null) return;
            var bytes = f.Matrizes.bytes; int p = 0;
            var cantos = new Vector3[8];
            for (int q = 0; q < f.Modelos.Length && p + 4 <= bytes.Length; q++)
            {
                int n = System.BitConverter.ToInt32(bytes, p); p += 4;
                var malha = f.Modelos[q].Perto;
                var bl = malha != null ? malha.bounds : new Bounds(Vector3.up * 4f, Vector3.one * 8f);
                for (int i = 0; i < n && p + 64 <= bytes.Length; i++)
                {
                    var m = new Matrix4x4();
                    for (int k = 0; k < 16; k++) { m[k / 4, k % 4] = System.BitConverter.ToSingle(bytes, p); p += 4; }
                    var mn = bl.min; var mx = bl.max;
                    for (int c = 0; c < 8; c++) cantos[c] = m.MultiplyPoint3x4(new Vector3((c & 1) == 0 ? mn.x : mx.x, (c & 2) == 0 ? mn.y : mx.y, (c & 4) == 0 ? mn.z : mx.z));
                    var caixa = new Bounds(cantos[0], Vector3.zero);
                    for (int c = 1; c < 8; c++) caixa.Encapsulate(cantos[c]);
                    int x0 = Mathf.FloorToInt(caixa.min.x / CEL_ARV), x1 = Mathf.FloorToInt(caixa.max.x / CEL_ARV);
                    int z0 = Mathf.FloorToInt(caixa.min.z / CEL_ARV), z1 = Mathf.FloorToInt(caixa.max.z / CEL_ARV);
                    for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++)
                    {
                        var ch = new Vector2Int(x, z);
                        if (!arvores.TryGetValue(ch, out var lista)) arvores[ch] = lista = new List<Bounds>();
                        lista.Add(caixa);
                        topoCelula[ch] = Mathf.Max(topoCelula.TryGetValue(ch, out var tp) ? tp : float.MinValue, caixa.max.y);
                    }
                }
            }
        }

        /// <summary>Algum trecho do segmento a–b (engrossado de <paramref name="raio"/>) dentro da caixa de uma árvore?</summary>
        public static bool ArvoreNoCaminho(Vector3 a, Vector3 b, float raio)
        {
            if (arvores == null) CarregarArvores();
            if (arvores.Count == 0) return false;
            var s = b - a; float L = s.magnitude;
            var raioV = Vector3.one * (raio * 2f); float yMin = Mathf.Min(a.y, b.y) - raio;
            int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - raio) / CEL_ARV), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + raio) / CEL_ARV);
            int z0 = Mathf.FloorToInt((Mathf.Min(a.z, b.z) - raio) / CEL_ARV), z1 = Mathf.FloorToInt((Mathf.Max(a.z, b.z) + raio) / CEL_ARV);
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++)
            {
                var chv = new Vector2Int(x, z);
                if (!arvores.TryGetValue(chv, out var lista) || yMin > topoCelula[chv]) continue;
                foreach (var cx in lista)
                {
                    var g = cx; g.Expand(raioV);
                    if (g.Contains(a) || g.Contains(b)) return true;
                    if (L > 1e-4f && g.IntersectRay(new Ray(a, s / L), out float t) && t <= L) return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ fios da rede elétrica (sem colisor na cena)
        struct Fio { public Vector3 a, b; public float raio; }
        static Dictionary<Vector2Int, List<Fio>> fios;
        static int nFios;

        /// <summary>
        /// Os cabos da rede elétrica (ReeloCityBairros/RedeEletrica: RE_Fiacao, RE_Ramais, RE_Linha_Transmissao) não têm colisor:
        /// cada vão é uma malha. Cada vão vira uma linha de 8 trechos pelo meio do feixe de cabos (vértices em ordem ao longo do vão,
        /// média de cada fatia) com o raio do feixe, numa grade de 40 m. Lido uma vez.
        /// </summary>
        static void CarregarFios()
        {
            fios = new Dictionary<Vector2Int, List<Fio>>(); nFios = 0;
            var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
            if (rede == null) return;
            const int FATIAS = 8;
            var soma = new Vector3[FATIAS]; var cont = new int[FATIAS]; var meio = new Vector3[FATIAS];
            foreach (var mf in rede.GetComponentsInChildren<MeshFilter>(true))
            {
                var malha = mf.sharedMesh; if (malha == null || !malha.isReadable) continue;
                string cam = ""; for (var t = mf.transform; t != null && t != rede.transform; t = t.parent) cam += "/" + t.name.ToLowerInvariant();
                if (!(cam.Contains("fiac") || cam.Contains("ramai") || cam.Contains("linha_trans"))) continue;
                var vs = malha.vertices; if (vs.Length < 2) continue;
                var mat = mf.transform.localToWorldMatrix;
                for (int i = 0; i < vs.Length; i++) vs[i] = mat.MultiplyPoint3x4(vs[i]);
                // direção do vão: a maior extensão no chão (x/z)
                Vector3 mn = vs[0], mx = vs[0]; foreach (var v in vs) { mn = Vector3.Min(mn, v); mx = Vector3.Max(mx, v); }
                var dirs = new[] { new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 1).normalized, new Vector3(1, 0, -1).normalized };
                Vector3 dir = dirs[0]; float melhor = -1f, p0 = 0f, p1 = 0f;
                foreach (var dd in dirs)
                {
                    float a = float.MaxValue, b = float.MinValue; foreach (var v in vs) { float q = Vector3.Dot(v, dd); a = Mathf.Min(a, q); b = Mathf.Max(b, q); }
                    if (b - a > melhor) { melhor = b - a; dir = dd; p0 = a; p1 = b; }
                }
                if (melhor < 0.5f) continue;
                System.Array.Clear(soma, 0, FATIAS); System.Array.Clear(cont, 0, FATIAS);
                foreach (var v in vs) { int f = Mathf.Clamp((int)((Vector3.Dot(v, dir) - p0) / (p1 - p0) * FATIAS), 0, FATIAS - 1); soma[f] += v; cont[f]++; }
                int nm = 0; for (int f = 0; f < FATIAS; f++) if (cont[f] > 0) meio[nm++] = soma[f] / cont[f];
                if (nm < 2) continue;
                // raio do feixe: o vértice mais longe da linha do meio (+ 0,3 m)
                float raio = 0f;
                foreach (var v in vs) { float dm = float.MaxValue; for (int i = 0; i < nm - 1; i++) dm = Mathf.Min(dm, DistPontoSeg(v, meio[i], meio[i + 1])); raio = Mathf.Max(raio, dm); }
                raio = Mathf.Min(raio, 3f) + 0.3f;
                for (int i = 0; i < nm - 1; i++)
                {
                    var fio = new Fio { a = meio[i], b = meio[i + 1], raio = raio }; nFios++;
                    int x0 = Mathf.FloorToInt((Mathf.Min(fio.a.x, fio.b.x) - raio) / CEL_ARV), x1 = Mathf.FloorToInt((Mathf.Max(fio.a.x, fio.b.x) + raio) / CEL_ARV);
                    int z0 = Mathf.FloorToInt((Mathf.Min(fio.a.z, fio.b.z) - raio) / CEL_ARV), z1 = Mathf.FloorToInt((Mathf.Max(fio.a.z, fio.b.z) + raio) / CEL_ARV);
                    for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++)
                    {
                        var ch = new Vector2Int(x, z);
                        if (!fios.TryGetValue(ch, out var lista)) fios[ch] = lista = new List<Fio>();
                        lista.Add(fio);
                    }
                }
            }
        }

        /// <summary>O segmento a–b (engrossado de <paramref name="raio"/>) passa num cabo da rede elétrica?</summary>
        public static bool FioNoCaminho(Vector3 a, Vector3 b, float raio)
        {
            if (fios == null) CarregarFios();
            if (fios.Count == 0) return false;
            int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - raio) / CEL_ARV), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + raio) / CEL_ARV);
            int z0 = Mathf.FloorToInt((Mathf.Min(a.z, b.z) - raio) / CEL_ARV), z1 = Mathf.FloorToInt((Mathf.Max(a.z, b.z) + raio) / CEL_ARV);
            float yMin = Mathf.Min(a.y, b.y) - raio;
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++)
            {
                if (!fios.TryGetValue(new Vector2Int(x, z), out var lista)) continue;
                foreach (var f in lista)
                {
                    if (yMin > Mathf.Max(f.a.y, f.b.y) + f.raio) continue;
                    if (DistSegSeg(a, b, f.a, f.b) < raio + f.raio) return true;
                }
            }
            return false;
        }

        /// <summary>Quantos trechos de cabo foram lidos (para a medição).</summary>
        public static int FiosLidos() { if (fios == null) CarregarFios(); return nFios; }

        /// <summary>Quantas árvores foram lidas (para a medição).</summary>
        public static int ArvoresLidas()
        {
            if (arvores == null) CarregarArvores();
            var vistas = new HashSet<Bounds>(); foreach (var l in arvores.Values) foreach (var c in l) vistas.Add(c);
            return vistas.Count;
        }

        // ================================================================== geometria
        public static float DistPontoSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a; float l2 = ab.sqrMagnitude;
            float t = l2 > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2) : 0f;
            return Vector3.Distance(p, a + ab * t);
        }

        /// <summary>Menor distância entre os segmentos p1–q1 e p2–q2.</summary>
        /// <summary>Pontos mais perto entre os segmentos p1–q1 e p2–q2 (<paramref name="t1"/>: 0 em p1, 1 em q1).</summary>
        static void PontosMaisPerto(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out Vector3 a, out Vector3 b, out float t1)
        {
            var d1 = q1 - p1; var d2 = q2 - p2; var r = p1 - p2;
            float aa = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r), s, t;
            if (aa <= 1e-8f) { s = 0f; t = e > 1e-8f ? Mathf.Clamp01(f / e) : 0f; }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e <= 1e-8f) { t = 0f; s = Mathf.Clamp01(-c / aa); }
                else
                {
                    float bb = Vector3.Dot(d1, d2), den = aa * e - bb * bb;
                    s = den > 1e-8f ? Mathf.Clamp01((bb * f - c * e) / den) : 0f;
                    t = (bb * s + f) / e;
                    if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / aa); }
                    else if (t > 1f) { t = 1f; s = Mathf.Clamp01((bb - c) / aa); }
                }
            }
            a = p1 + d1 * s; b = p2 + d2 * t; t1 = s;
        }

        public static float DistSegSeg(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
        {
            var d1 = q1 - p1; var d2 = q2 - p2; var r = p1 - p2;
            float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r);
            float s, t;
            if (a <= 1e-8f && e <= 1e-8f) return r.magnitude;
            if (a <= 1e-8f) { s = 0f; t = Mathf.Clamp01(f / e); }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e <= 1e-8f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                else
                {
                    float b = Vector3.Dot(d1, d2), den = a * e - b * b;
                    s = den > 1e-8f ? Mathf.Clamp01((b * f - c * e) / den) : 0f;
                    t = (b * s + f) / e;
                    if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                    else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
                }
            }
            return Vector3.Distance(p1 + d1 * s, p2 + d2 * t);
        }
    }
}
