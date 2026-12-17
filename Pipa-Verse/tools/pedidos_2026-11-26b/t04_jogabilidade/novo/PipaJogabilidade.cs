using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 26/11/2026 (T04, jogabilidade nova da pipa do jogador — PDF "PipaVerse-Analise-e-Prompt-Jogabilidade"): o que muda no voo e no
    /// desenho da pipa quando <see cref="voo"/> está preenchido (só a pipa do jogador; as dos NPCs ficam exatamente como eram).
    /// <list type="bullet">
    /// <item>Curva com entrada, meio e recuperação: o giro do bico não salta para o pedido, cresce em <c>entradaCurva</c> s e morre em
    /// <c>recuperacaoCurva</c> s (inércia de giro).</item>
    /// <item>Puxada (clique esquerdo) com entrada e tranco: a força cresce em <c>entradaPuxada</c> s passando um pouco do normal no meio
    /// (a "dibicada") e assenta.</item>
    /// <item>A pipa inclina de lado nas curvas (giro do bico medido) e empina na puxada — só no desenho; a física é a mesma.</item>
    /// <item>Linha: barriga pela conta da linha de verdade — folga (comprimento a mais que a corda: h = √(3·s·folga/8), parábola de
    /// mesmo comprimento) e peso sob tensão (h = w·s²/8T) —, perpendicular à corda, empurrada pelo vento, suavizada (sem tremer).
    /// É a MESMA lista de pontos que o corte usa (<see cref="PontoNaLinha"/>/<see cref="PontosLinha"/>): desenhada = colisão.</item>
    /// </list>
    /// </summary>
    public partial class Pipa
    {
        /// <summary>Ajustes da jogabilidade nova (nulo = pipa de NPC, comportamento antigo).</summary>
        public AjustesPipaJogador voo;

        float giroBicoSuave, puxadaRampa, inclinacaoVista, empinoVista, headingVisAnt = float.NaN;
        float barrigaVista = -1f;
        Vector3 barrigaDirVista;

        /// <summary>Giro do bico agora (rad/s) com a inércia da curva (sem <see cref="voo"/> = o pedido, como sempre).</summary>
        float GiroComInercia(float pedido, float dt)
        {
            if (voo == null) return pedido;
            // crescendo ou invertendo = entrada; voltando para zero = recuperação
            bool entra = Mathf.Abs(pedido) >= Mathf.Abs(giroBicoSuave) || pedido * giroBicoSuave < 0f;
            float tau = Mathf.Max(0.01f, entra ? voo.entradaCurva : voo.recuperacaoCurva);
            giroBicoSuave += (pedido - giroBicoSuave) * (1f - Mathf.Exp(-dt / tau));
            return giroBicoSuave;
        }

        /// <summary>
        /// Linha frouxa responde menos (sem tensão a mão não conduz o bico): 1 esticada … <c>respostaFrouxa</c> frouxa. Sem
        /// <see cref="voo"/> = 1 (NPC como sempre).
        /// </summary>
        float RespostaPelaTensao(float tautAgora) => voo == null ? 1f : Mathf.Lerp(Mathf.Clamp01(voo.respostaFrouxa), 1f, Mathf.Clamp01(tautAgora));

        /// <summary>Fator (0..~1,2) da força da puxada: cresce em <c>entradaPuxada</c> s com o tranco no meio (sem <see cref="voo"/> = 1).</summary>
        float FatorPuxada(bool baixando, float dt)
        {
            if (voo == null) return 1f;
            float tau = Mathf.Max(0.01f, baixando ? voo.entradaPuxada : voo.entradaPuxada * 0.6f);
            puxadaRampa += ((baixando ? 1f : 0f) - puxadaRampa) * (1f - Mathf.Exp(-dt / tau));
            return puxadaRampa + voo.trancoPuxada * 4f * puxadaRampa * (1f - puxadaRampa) * (baixando ? 1f : 0f);
        }

        /// <summary>Inclinação de lado (giro do bico) e empino (puxada) por cima da rotação do corpo da pipa. Só desenho.</summary>
        Quaternion InclinarVisual(Quaternion rot, float dt)
        {
            if (voo == null || dt <= 0f) return rot;
            float giro = float.IsNaN(headingVisAnt) ? 0f : Tri.Wrap(heading - headingVisAnt) / dt;
            headingVisAnt = heading;
            if (state != EstadoPipa.Voando) giro = 0f;
            float k = 1f - Mathf.Exp(-Mathf.Max(0.1f, voo.respostaInclinacao) * dt);
            float alvo = Mathf.Clamp(giro * voo.inclinacaoPorGiro, -voo.inclinacaoMax, voo.inclinacaoMax);
            inclinacaoVista += (alvo - inclinacaoVista) * k;
            empinoVista += (puxadaRampa * voo.empinarNaPuxada - empinoVista) * k;
            var lado = rot * Vector3.right;
            return Quaternion.AngleAxis(inclinacaoVista, nose) * Quaternion.AngleAxis(-empinoVista, lado) * rot;
        }

        /// <summary>
        /// Linha da mão até a pipa pela conta (só com <see cref="voo"/>): barriga h perpendicular à corda (gravidade + vento), curva mais
        /// perto da pipa quando há folga, h suavizado. Preenche <see cref="linePts"/> (a mesma que o corte usa).
        /// </summary>
        void LinhaCalculada(float dt)
        {
            var corda = position - anchor;
            float s = corda.magnitude;
            if (s < 1e-3f) { for (int i = 0; i <= 32; i++) linePts[i] = anchor; return; }
            var c = corda / s;
            float folga = Mathf.Max(0f, lineLength - s);
            // parábola de comprimento lineLength sobre a corda s: L ≈ s + 8h²/(3s)  ⇒  h = √(3·s·folga/8)
            float hFolga = Mathf.Sqrt(3f * s * folga / 8f);
            // linha esticada ainda faz barriga pelo próprio peso: h = w·s²/(8·T)
            float T = Mathf.Max(tension, 0.3f);
            float hPeso = Mathf.Max(0f, voo.pesoLinha) * s * s / (8f * T);
            float h = Mathf.Min(Mathf.Sqrt(hFolga * hFolga + hPeso * hPeso), s * 0.35f);
            float k = barrigaVista < 0f ? 1f : 1f - Mathf.Exp(-Mathf.Max(0.1f, voo.suavizarBarriga) * dt);
            barrigaVista = barrigaVista < 0f ? h : barrigaVista + (h - barrigaVista) * k;
            // direção da barriga: a gravidade perpendicular à corda + o vento perpendicular à corda (a linha vai para o lado do vento)
            var baixo = Vector3.down - c * Vector3.Dot(Vector3.down, c);
            var w = windField.Amostra(Vector3.Lerp(anchor, position, 0.5f));
            var wp = w - c * Vector3.Dot(w, c);
            float wm = w.magnitude;
            var dirAlvo = baixo + (wm > 0.1f ? wp / Mathf.Max(1f, wm) : Vector3.zero) * voo.ventoNaLinha;
            if (dirAlvo.sqrMagnitude < 1e-6f) dirAlvo = Vector3.Cross(c, Vector3.right);
            dirAlvo.Normalize();
            barrigaDirVista = barrigaDirVista.sqrMagnitude < 1e-6f ? dirAlvo : Vector3.Slerp(barrigaDirVista, dirAlvo, k).normalized;
            // tira o que ficou na direção da corda (a direção suavizada pode atrasar um pouco em relação à corda nova)
            var dir = barrigaDirVista - c * Vector3.Dot(barrigaDirVista, c);
            if (dir.sqrMagnitude < 1e-6f) dir = dirAlvo;
            dir.Normalize();
            float assim = voo.curvaPertoDaPipa * Mathf.Clamp01(folga / Mathf.Max(0.5f, 0.1f * s));
            for (int i = 0; i <= 32; i++)
            {
                float t = i / 32f;
                float f = 4f * t * (1f - t) * (1f + assim * (2f * t - 1f));
                linePts[i] = anchor + corda * t + dir * (barrigaVista * f);
            }
        }

        readonly Vector3[] coladaPts = new Vector3[33];

        /// <summary>
        /// Desenho da linha preso na pinça da mão NESTE quadro (a mão anda no LateUpdate, depois do passo fixo): o começo da linha
        /// desenhada vai até <paramref name="mao"/> e o deslocamento some ao longo da linha (cúbico: na pipa é zero). Só desenho; o
        /// deslocamento é de milímetros a poucos centímetros perto da mão, longe de qualquer outra linha.
        /// </summary>
        public void ColarNaMao(Vector3 mao)
        {
            if (voo == null || !vistaOk || EngateEm != null || (state != EstadoPipa.Voando && state != EstadoPipa.Caida)) return;
            var delta = mao - vistaPts[0];
            float d2 = delta.sqrMagnitude;
            if (d2 < 1e-10f || d2 > 0.25f) return;
            for (int i = 0; i < 33; i++)
            {
                float u = 1f - i / 32f;
                coladaPts[i] = vistaPts[i] + delta * (u * u * u);
            }
            lineObj.SetPositions(coladaPts);
        }

        /// <summary>Rabiola desenhada com a malha de fitas do Blender (só a pipa do jogador; nulo = volta aos laços).</summary>
        public void UsarFitasRabiola(Mesh malha, Material material, AjustesPipaJogador aj) => rabiola.UsarFitas(malha, material, aj);
    }
}
