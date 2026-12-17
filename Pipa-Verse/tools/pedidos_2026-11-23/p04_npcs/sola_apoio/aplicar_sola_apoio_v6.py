# 26/11/2026 (P04 SOLA DO APOIO, 6a mudanca - PREPARADA, nao aplicada). Sobre o commit 2ceeafd46 (v3 + v4 + v5).
# Uso: python -I aplicar_sola_apoio_v6.py [--desfazer] [--arquivo <caminho>]   (so com a trava; editor FECHADO ou play=False conferido)
# CAUSA PROVADA (medidas/sola_apoio_v5_loja_quadros.csv, Crianca na amarelinha 1, pe E, 23 de 237 quadros a -1,1 mm): o chao sob o OSSO do pe
# e sob o OSSO da ponta e 3,0249; sob o vertice do calcanhar que entra e 3,0264 (1,5 mm mais alto). O jogo lanca o raio do chao sob os OSSOS
# (ChaoDoRaio, PesNoChaoNpc.cs:153, chamado em FolgaDaMalha) e nao sob a sola. O mesmo mecanismo na Empinador_Alice (medidas/
# sola_apoio_v5_pelada.csv: -13,2 mm em 11 quadros, chao saltando 119 mm sob o pe para o objeto Skate_BMX_Azul_inicio): o raio sob o osso
# nao ve o objeto que esta sob a borda da sola.
# CORRECAO: em FolgaDaMalha, o chao do calcanhar e o da ponta passam a ser os do raio lancado sob o PONTO MAIS BAIXO da sola de cada grupo
# (o mesmo numero de raios: 2 por pe; o ponto so troca quando outro fica mais de 1 mm abaixo, para o raio guardado continuar valendo com
# o NPC parado). Nada gira. So o trecho de quem esta em pe ou andando.
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
ALVO = sys.argv[sys.argv.index("--arquivo") + 1] if "--arquivo" in sys.argv else REAL

TROCAS = [
    ("""readonly Vector3[] raioDe = new Vector3[4]; readonly float[] chaoY = new float[4]; readonly int[] raioQuadro = { -999, -999, -999, -999 };""",
     """readonly Vector3[] raioDe = new Vector3[8]; readonly float[] chaoY = new float[8]; readonly int[] raioQuadro = { -999, -999, -999, -999, -999, -999, -999, -999 };   // 26/11 (P04): 4…7 = raios sob a SOLA (calcanhar E/D, ponta E/D)"""),
    ("""        /// <summary>Folga (m) do vértice mais baixo do calçado (os dois pés) ao chão, na pose que está nos ossos AGORA; MaxValue = sem pontos
""",
     """        // ---- 26/11/2026 (P04 SOLA DO APOIO, Criança na amarelinha 1 e Empinador_Alice): o chão é o de BAIXO DA SOLA, não o de baixo do osso.
        // Medido (sola_apoio_v5_loja_quadros.csv): chão 3,0249 sob o osso do pé e sob o da ponta × 3,0264 sob o vértice do calcanhar que
        // entrava 1,1 mm; e (sola_apoio_v5_pelada.csv) a Alice com a borda da sola sobre um objeto de 119 mm que o raio do osso não via.
        float[] ySola = new float[64]; readonly int[] iCalcAnt = { -1, -1 }, iPontaAnt = { -1, -1 };
        /// <summary>m: um ponto só toma o lugar do ponto mais baixo anterior se ficar mais que isto abaixo dele (o raio guardado continua valendo parado).</summary>
        public static float SOLA_TROCA_PONTO = 0.001f;

        /// <summary>Chão (y) embaixo do ponto p, pelo raio guardado nº i (4…7); NaN sem chão. Mesma guarda do <see cref="ChaoDoRaio"/>.</summary>
        float ChaoDoRaioEm(Vector3 p, int i)
        {
            int q = Time.frameCount;
            if (q - raioQuadro[i] > IdadeMax || Mathf.Abs(p.x - raioDe[i].x) > Tolerancia || Mathf.Abs(p.z - raioDe[i].z) > Tolerancia || Mathf.Abs(p.y - raioDe[i].y) > Tolerancia)
            {
                raioDe[i] = p; raioQuadro[i] = q;
                chaoY[i] = ChaoSemMovel(p);
            }
            return chaoY[i];
        }

        /// <summary>Posição no mundo de um ponto da sola do pé k, pela conta da pele, na pose de agora.</summary>
        Vector3 PontoNoMundo(int k, PontoSola q)
        {
            var os = ossosSola[k]; Vector3 w = Vector3.zero;
            if (q.w0 > 0f) w += q.w0 * os[q.i0].localToWorldMatrix.MultiplyPoint3x4(q.p0);
            if (q.w1 > 0f) w += q.w1 * os[q.i1].localToWorldMatrix.MultiplyPoint3x4(q.p1);
            if (q.w2 > 0f) w += q.w2 * os[q.i2].localToWorldMatrix.MultiplyPoint3x4(q.p2);
            if (q.w3 > 0f) w += q.w3 * os[q.i3].localToWorldMatrix.MultiplyPoint3x4(q.p3);
            return w;
        }

        /// <summary>Folga (m) do vértice mais baixo do calçado (os dois pés) ao chão, na pose que está nos ossos AGORA; MaxValue = sem pontos
"""),
    ("""                float chPe = ChaoDoRaio(k == 0 ? peE : peD, k), chPonta = ChaoDoRaio(k == 0 ? dedoE : dedoD, 2 + k);
                if (float.IsNaN(chPe)) chPe = chPonta; if (float.IsNaN(chPonta)) chPonta = chPe; if (float.IsNaN(chPe)) continue;
                bool rampa = Mathf.Abs(chPonta - chPe) <= RAMPA_MAX;
                var ps = solaPerto && pontosPerto[k] != null ? pontosPerto[k] : pontosSola[k];
                for (int i = 0; i < ps.Length; i++)
                {
                    float y = 0f; Vector4 l;
                    if (ps[i].w0 > 0f) { l = ly[ps[i].i0]; y += ps[i].w0 * (l.x * ps[i].p0.x + l.y * ps[i].p0.y + l.z * ps[i].p0.z + l.w); }
                    if (ps[i].w1 > 0f) { l = ly[ps[i].i1]; y += ps[i].w1 * (l.x * ps[i].p1.x + l.y * ps[i].p1.y + l.z * ps[i].p1.z + l.w); }
                    if (ps[i].w2 > 0f) { l = ly[ps[i].i2]; y += ps[i].w2 * (l.x * ps[i].p2.x + l.y * ps[i].p2.y + l.z * ps[i].p2.z + l.w); }
                    if (ps[i].w3 > 0f) { l = ly[ps[i].i3]; y += ps[i].w3 * (l.x * ps[i].p3.x + l.y * ps[i].p3.y + l.z * ps[i].p3.z + l.w); }
                    float ch = rampa ? chPe + (chPonta - chPe) * ps[i].s : ps[i].ponta ? chPonta : chPe;
                    float f = y - ch; if (f < menor) menor = f; if (f < folgaPeMalha[k]) folgaPeMalha[k] = f;
                }
""",
     """                var ps = solaPerto && pontosPerto[k] != null ? pontosPerto[k] : pontosSola[k];
                if (ySola.Length < ps.Length) ySola = new float[ps.Length];
                int iCalc = -1, iPonta = -1;
                for (int i = 0; i < ps.Length; i++)
                {
                    float y = 0f; Vector4 l;
                    if (ps[i].w0 > 0f) { l = ly[ps[i].i0]; y += ps[i].w0 * (l.x * ps[i].p0.x + l.y * ps[i].p0.y + l.z * ps[i].p0.z + l.w); }
                    if (ps[i].w1 > 0f) { l = ly[ps[i].i1]; y += ps[i].w1 * (l.x * ps[i].p1.x + l.y * ps[i].p1.y + l.z * ps[i].p1.z + l.w); }
                    if (ps[i].w2 > 0f) { l = ly[ps[i].i2]; y += ps[i].w2 * (l.x * ps[i].p2.x + l.y * ps[i].p2.y + l.z * ps[i].p2.z + l.w); }
                    if (ps[i].w3 > 0f) { l = ly[ps[i].i3]; y += ps[i].w3 * (l.x * ps[i].p3.x + l.y * ps[i].p3.y + l.z * ps[i].p3.z + l.w); }
                    ySola[i] = y;
                    if (ps[i].ponta) { if (iPonta < 0 || y < ySola[iPonta]) iPonta = i; } else { if (iCalc < 0 || y < ySola[iCalc]) iCalc = i; }
                }
                // o ponto do raio só troca quando outro fica SOLA_TROCA_PONTO abaixo do anterior (parado, o raio guardado continua valendo)
                int a0 = iCalcAnt[k], a1 = iPontaAnt[k];
                if (iCalc >= 0 && a0 >= 0 && a0 < ps.Length && !ps[a0].ponta && ySola[a0] <= ySola[iCalc] + SOLA_TROCA_PONTO) iCalc = a0;
                if (iPonta >= 0 && a1 >= 0 && a1 < ps.Length && ps[a1].ponta && ySola[a1] <= ySola[iPonta] + SOLA_TROCA_PONTO) iPonta = a1;
                iCalcAnt[k] = iCalc; iPontaAnt[k] = iPonta;
                // 26/11/2026 (P04): o chão de cada grupo é o do raio sob o ponto MAIS BAIXO da sola dele (antes: sob o osso do pé / da ponta)
                float chPe = iCalc >= 0 ? ChaoDoRaioEm(PontoNoMundo(k, ps[iCalc]), 4 + k) : float.NaN, chPonta = iPonta >= 0 ? ChaoDoRaioEm(PontoNoMundo(k, ps[iPonta]), 6 + k) : float.NaN;
                if (float.IsNaN(chPe)) chPe = chPonta; if (float.IsNaN(chPonta)) chPonta = chPe; if (float.IsNaN(chPe)) continue;
                float sA = iCalc >= 0 ? ps[iCalc].s : 0f, sB = iPonta >= 0 ? ps[iPonta].s : 1f;
                bool rampa = Mathf.Abs(chPonta - chPe) <= RAMPA_MAX && sB - sA > 0.2f;
                for (int i = 0; i < ps.Length; i++)
                {
                    float ch = rampa ? chPe + (chPonta - chPe) * Mathf.Clamp01((ps[i].s - sA) / (sB - sA)) : ps[i].ponta ? chPonta : chPe;
                    float f = ySola[i] - ch; if (f < menor) menor = f; if (f < folgaPeMalha[k]) folgaPeMalha[k] = f;
                }
"""),
]


def main():
    desfazer = "--desfazer" in sys.argv
    with open(ALVO, encoding="utf-8", newline="") as f:
        s = f.read()
    crlf = "\r\n" in s
    t = s.replace("\r\n", "\n")
    for antes, depois in TROCAS:
        a, d = (depois, antes) if desfazer else (antes, depois)
        if t.count(a) != 1:
            print(f"ABORTA: trecho aparece {t.count(a)}x (esperado 1): {a.strip()[:90]!r}")
            return 1
        t = t.replace(a, d)
    if os.path.normcase(os.path.abspath(ALVO)) == os.path.normcase(os.path.abspath(REAL)):   # ensaio em copia nao gera copia datada
        copia = os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_v6' if desfazer else '_antes_v6'}.cs")
        shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} v6: {len(TROCAS)} trechos em {ALVO}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
