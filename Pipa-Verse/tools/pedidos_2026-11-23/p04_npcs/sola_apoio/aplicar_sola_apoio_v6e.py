# 26/11/2026 (P04 SOLA DO APOIO, v6e - PREPARADA, nao aplicada). Sobre o commit 594f18f8c (v6c). So Avatar/PesNoChaoNpc.cs.
# Uso: python -I aplicar_sola_apoio_v6e.py [--desfazer] [--arquivo <caminho>]
# E a v6d refeita em PARTES independentes, cada uma com a sua chave estatica, TODAS DESLIGADAS no codigo (quem liga e o Play, e depois a
# decisao por parte - decidir_v6e.py - grava o padrao de cada chave). O Play 12 (medidas/sola_apoio_v6d_*.csv, rodada2.log 07:01-07:04) mostrou:
#  [A] faixa da sola para todos: SOLA_PERTO_M (valor; 20 no codigo, 60 no Play). Malandro -1,2 -> fora da lista de pe dentro.
#  [B] UmaContaPorQuadro: 24.539 e 36.849 contas puladas nas janelas ligadas. O custo pelo ProfilerRecorder nao serviu para julgar: o total dos
#      LateUpdate com os pes DESLIGADOS variou de 12,40 para 10,54 ms entre as duas medidas (a base mexe mais que a diferenca). Por isso a
#      v6e traz um CRONOMETRO PROPRIO (MedirCusto): tempo do LateUpdate, do AjustarDepoisDaPose e do passo final, e contas da sola por quadro.
#  [C] DescerNoFinal: 0 descidas no Play 12 (nao foi ela que afundou ninguem). Agora NUNCA desce sobre escada/degrau (chao dos dois pes ou
#      do calcanhar e da ponta com mais de 3 cm de diferenca, ou pe sobre degrau de cima).
#  [D] ContornoDoPe: o Morador da cidade 04 no clipe 16_carrinho ficou a -87 mm (sola_apoio_v6d_vilaagora_quadros.csv:7479): o passo final VIU
#      -119,5 mm com o contorno (coluna folga_apos_limitador) e NAO subiu porque a subida passava do teto SUBIR_MAX = 0,12 m
#      ("if (sobe > SUBIR_MAX) return;" em SubirSeEntrou). Agora o contorno so entra no passo final, so com o corpo deitado/caido (pescoco a
#      menos de 45 cm acima do quadril, ou clipe de carrinho/queda), e ai o teto e SUBIR_MAX_DEITADO = 0,35 m.
#  [E] LevantarNoDegrau: so 4 pernas levantadas na janela; o Empinador_Biel subindo a Escada_1462 ficou a -138 e -112 mm com o pe do passo
#      (:5873, :6445), como no Play 11 sem a v6d - nao piorou nem consertou. O raio que procurava o degrau partia 15 cm acima do bico; com o
#      bico 14-15 cm dentro do degrau ele nasce dentro do degrau e nao acha o tampo. Agora o degrau e procurado por um raio que parte 60 cm
#      acima (so andando), e a perna sobe NA HORA (desce a 1,5 m/s).
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
ALVO = sys.argv[sys.argv.index("--arquivo") + 1] if "--arquivo" in sys.argv else REAL

_ns = {"__file__": os.path.join(AQUI, "aplicar_sola_apoio_v6d.py")}
_src = open(_ns["__file__"], encoding="utf-8").read().split("\ndef main")[0]
_argv = sys.argv; sys.argv = [_argv[0]]
exec(compile(_src, _ns["__file__"], "exec"), _ns)
sys.argv = _argv
DEGRAU, PASSO = [list(x) for x in _ns["DEGRAU"]], [list(x) for x in _ns["PASSO"]]


def T(txt, a, b):
    assert txt.count(a) == 1, (txt.count(a), a[:80])
    return txt.replace(a, b)


# ---------------- [E] degrau: raio alto para achar o degrau; sobe na hora; chave desligada no codigo
d = DEGRAU[1][1]
d = T(d, """                if (iCalc >= 0 && !float.IsNaN(chPe) && !float.IsNaN(chOssoPe) && chPe - chOssoPe > SOLA_SO_CHAO && chPe - chOssoPe <= DEGRAU_PE_MAX) degrauPen[k] = Mathf.Max(degrauPen[k], chPe - ySola[iCalc]);
                if (iPonta >= 0 && !float.IsNaN(chPonta) && !float.IsNaN(chOssoPonta) && chPonta - chOssoPonta > SOLA_SO_CHAO && chPonta - chOssoPonta <= DEGRAU_PE_MAX) degrauPen[k] = Mathf.Max(degrauPen[k], chPonta - ySola[iPonta]);
""", """                if (LevantarNoDegrau && vBaseQ > DEGRAU_PE_V)   // v6e: o degrau é procurado por um raio que parte 60 cm acima do ponto (o de 15 cm nascia dentro do degrau)
                {
                    if (iCalc >= 0 && !float.IsNaN(chOssoPe)) { float cd = ChaoDoRaioAlto(PontoNoMundo(k, ps[iCalc]), 8 + k), dz = cd - chOssoPe; if (!float.IsNaN(cd) && dz > SOLA_SO_CHAO && dz <= DEGRAU_PE_MAX) degrauPen[k] = Mathf.Max(degrauPen[k], cd - ySola[iCalc]); }
                    if (iPonta >= 0 && !float.IsNaN(chOssoPonta)) { float cd = ChaoDoRaioAlto(PontoNoMundo(k, ps[iPonta]), 10 + k), dz = cd - chOssoPonta; if (!float.IsNaN(cd) && dz > SOLA_SO_CHAO && dz <= DEGRAU_PE_MAX) degrauPen[k] = Mathf.Max(degrauPen[k], cd - ySola[iPonta]); }
                }
""")
DEGRAU[1][1] = d
d = DEGRAU[3][1]
d = T(d, "        public static bool LevantarNoDegrau = true;", "        public static bool LevantarNoDegrau = false;")
d = T(d, "                    degrauSobe[k] = Mathf.MoveTowards(degrauSobe[k], alvo, DEGRAU_PE_VEL * Time.deltaTime);",
      "                    degrauSobe[k] = alvo > degrauSobe[k] ? alvo : Mathf.MoveTowards(degrauSobe[k], alvo, DEGRAU_PE_VEL * Time.deltaTime);   // v6e: sobe na hora, desce aos poucos")
d = T(d, "        void LevantarPeNoDegrau()\n", """        /// <summary>Chão (y) embaixo de p por um raio que parte 0,6 m acima (acha o tampo do degrau de cima mesmo com o bico dentro dele); raio guardado nº i (8…11).</summary>
        float ChaoDoRaioAlto(Vector3 p, int i)
        {
            int q = Time.frameCount;
            if (q - raioQuadro[i] > IdadeMax || Mathf.Abs(p.x - raioDe[i].x) > Tolerancia || Mathf.Abs(p.z - raioDe[i].z) > Tolerancia || Mathf.Abs(p.y - raioDe[i].y) > Tolerancia)
            {
                raioDe[i] = p; raioQuadro[i] = q;
                chaoY[i] = ChaoSemMovel(p);
            }
            return chaoY[i];
        }

        void LevantarPeNoDegrau()
""")
DEGRAU[3][1] = d
RAIOS = [("""readonly Vector3[] raioDe = new Vector3[8]; readonly float[] chaoY = new float[8]; readonly int[] raioQuadro = { -999, -999, -999, -999, -999, -999, -999, -999 };""",
          """readonly Vector3[] raioDe = new Vector3[12]; readonly float[] chaoY = new float[12]; readonly int[] raioQuadro = { -999, -999, -999, -999, -999, -999, -999, -999, -999, -999, -999, -999 };   /* v6e: 8…11 = raio alto do degrau */""")]

# ---------------- [B] [C] [D] passo final: chaves desligadas; contorno so deitado e so no passo final; nunca desce em degrau
p = PASSO[2][1]
p = T(p, "                    if (ps[i].cont && !ContornoDoPe) { ySola[i] = float.MaxValue; continue; }   // v6d: contorno desligado pela chave",
      "                    if (ps[i].cont && !usarContorno) { ySola[i] = float.MaxValue; continue; }   // v6e: o contorno só entra no passo final, com o corpo deitado")
PASSO[2][1] = p
p = PASSO[6][1]
p = T(p, "        public static bool UmaContaPorQuadro = true, ContornoDoPe = true, DescerNoFinal = true;",
      "        public static bool UmaContaPorQuadro = false, ContornoDoPe = false, DescerNoFinal = false;\n"
      "        /// <summary>m: subida máxima do passo final com o corpo deitado/caído (carrinho do PES: a lateral do tênis fica até 12 cm dentro).</summary>\n"
      "        public static float SUBIR_MAX_DEITADO = 0.35f;\n"
      "        bool usarContorno; Transform pescocoV6e; bool buscouPescoco; readonly float[] chaoPeAlto = new float[2], chaoPeBaixo = new float[2];")
p = T(p, """            float f = FolgaDaMalha(); if (f == float.MaxValue) return;
            FolgaAposLimitador = FolgaFinal = f;
            float sobe = FOLGA_ALVO - f;
            if (sobe > 0.0002f)
            {
                quadrosNoAr = 0; pesoDescer = 0f; if (sobe > SUBIR_MAX) return;""",
      """            usarContorno = ContornoDoPe && Deitado();   // v6e [D]: a lateral do calçado só conta com o corpo deitado/caído
            float f = FolgaDaMalha(); bool comContorno = usarContorno; usarContorno = false; if (f == float.MaxValue) return;
            FolgaAposLimitador = FolgaFinal = f;
            float sobe = FOLGA_ALVO - f;
            if (sobe > 0.0002f)
            {
                quadrosNoAr = 0; pesoDescer = 0f; if (sobe > (comContorno ? SUBIR_MAX_DEITADO : SUBIR_MAX)) return;""")
p = T(p, "                if (!pes && !correndoQ && quadroAjuste == Time.frameCount && !float.IsNaN(FolgaAposAjuste) && FolgaAposAjuste <= FOLGA_ALVO + 0.001f) { desce = -sobe; quadrosNoAr = 0; pesoDescer = 0f; }",
      "                bool degrau = SobreDegrau();   // v6e [C]: NUNCA desce sobre escada/degrau\n"
      "                if (degrau) { quadrosNoAr = 0; pesoDescer = 0f; }\n"
      "                else if (!pes && !correndoQ && quadroAjuste == Time.frameCount && !float.IsNaN(FolgaAposAjuste) && FolgaAposAjuste <= FOLGA_ALVO + 0.001f) { desce = -sobe; quadrosNoAr = 0; pesoDescer = 0f; }")
p = T(p, "        bool TocandoPes()\n", """        /// <summary>v6e [C]: um pé sobre degrau/guia — o chão dos dois pés, ou do calcanhar e da ponta do mesmo pé, difere mais de 3 cm, ou há degrau de cima sob a sola.</summary>
        bool SobreDegrau()
        {
            if (degrauPen[0] > 0f || degrauPen[1] > 0f) return true;
            if (chaoPeAlto[0] - chaoPeBaixo[0] > 0.03f || chaoPeAlto[1] - chaoPeBaixo[1] > 0.03f) return true;
            return Mathf.Abs(chaoPeAlto[0] - chaoPeAlto[1]) > 0.03f;
        }

        /// <summary>v6e [D]: corpo deitado/caído — pescoço a menos de 45 cm acima do quadril, ou clipe do PES de carrinho/queda.</summary>
        bool Deitado()
        {
            if (!buscouPescoco) { buscouPescoco = true; pescocoV6e = anim.GetBoneTransform(HumanBodyBones.Neck); }
            if (pescocoV6e != null && pescocoV6e.position.y - quadril.position.y < 0.45f) return true;
            if (!TocandoPes() || tocPes.Atual == null) return false;
            var c = ((tocPes.Atual.pasta ?? "") + "/" + (tocPes.Atual.nome ?? "")).ToLowerInvariant();
            return c.Contains("carrinho") || c.Contains("queda") || c.Contains("caid") || c.Contains("desliz") || c.Contains("deit");
        }

        bool TocandoPes()
""")
PASSO[6][1] = p
CHAO_PE = [("""                float sA = iCalc >= 0 ? ps[iCalc].s : 0f, sB = iPonta >= 0 ? ps[iPonta].s : 1f;
""",
            """                chaoPeAlto[k] = Mathf.Max(chPe, chPonta); chaoPeBaixo[k] = Mathf.Min(chPe, chPonta);   // v6e [C]: para saber se o pé está sobre degrau
                float sA = iCalc >= 0 ? ps[iCalc].s : 0f, sB = iPonta >= 0 ? ps[iPonta].s : 1f;
""")]

# ---------------- cronometro proprio (custo medido de verdade e contas da sola por quadro)
CRONO = [
    ("""        void LateUpdate()
        {
            if (anim == null || quadril == null)
""",
     """        // ---- 26/11/2026 (P04 v6e): CRONÔMETRO PRÓPRIO do ajuste dos pés (o Profiler só expõe o total dos LateUpdate, e a base varia mais que a diferença).
        /// <summary>Chave: true = soma em TicksPes o tempo do LateUpdate, do AjustarDepoisDaPose e do passo final, e conta as chamadas.</summary>
        public static bool MedirCusto = false;
        /// <summary>Para o medidor: ticks do Stopwatch gastos (todos os NPCs), chamadas dos três pontos de entrada e contas da sola (FolgaDaMalha).</summary>
        public static long TicksPes; public static int ChamadasPes, ChamadasFolga;

        void LateUpdate()
        {
            if (!MedirCusto) { LateUpdateReal(); return; }
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); LateUpdateReal(); TicksPes += System.Diagnostics.Stopwatch.GetTimestamp() - t0; ChamadasPes++;
        }

        void LateUpdateReal()
        {
            if (anim == null || quadril == null)
"""),
    ("""        public void AjustarDepoisDaPose(Transform quadrilPose)
        {
""",
     """        public void AjustarDepoisDaPose(Transform quadrilPose)
        {
            if (!MedirCusto) { AjustarDepoisDaPoseReal(quadrilPose); return; }
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); AjustarDepoisDaPoseReal(quadrilPose); TicksPes += System.Diagnostics.Stopwatch.GetTimestamp() - t0; ChamadasPes++;
        }

        void AjustarDepoisDaPoseReal(Transform quadrilPose)
        {
"""),
    ("""            if (pontosSola[0] == null || pontosSola[1] == null) return float.MaxValue;
            if (Time.time >= proxPerto)""",
     """            if (pontosSola[0] == null || pontosSola[1] == null) return float.MaxValue;
            ChamadasFolga++;   // v6e: contas da sola (para o medidor)
            if (Time.time >= proxPerto)"""),
]
p = PASSO[6][1]
p = T(p, """        public void SubirSeEntrou()
        {
            if (anim == null || quadril == null || solaPe < 0f || suspenso || pesoDeitado > 0f || !anim.gameObject.activeInHierarchy) return;
            // v6d: o LateUpdate pulou""",
      """        public void SubirSeEntrou()
        {
            if (!MedirCusto) { SubirSeEntrouReal(); return; }
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); SubirSeEntrouReal(); TicksPes += System.Diagnostics.Stopwatch.GetTimestamp() - t0; ChamadasPes++;
        }

        void SubirSeEntrouReal()
        {
            PassoFinalDoCorpo();
            if (PernaSobeNaBorda && anim != null && quadril != null && solaPe >= 0f && !suspenso && pesoDeitado <= 0f && anim.gameObject.activeInHierarchy) SubirPernasNaBorda();
        }

        // ---- 26/11/2026 (P04 v6e [G]): pé dentro da BORDA do degrau em que ele pisa (Empinador_Bento correndo na Escada_1464, calcanhar 4,4 mm
        // dentro do tampo: sola_apoio_v6d_vilaagora_quadros.csv:1238 — o chão sob o osso e sob o vértice é o MESMO degrau, 6,1875, e varia 35 mm
        // sob o pé; a [E] não cobre porque não há degrau de CIMA). No passo final, só quando o pé está em borda (chão variando mais de 1 cm
        // sob os pés), até BORDA_PONTOS pontos da sola de cada pé são conferidos contra o chão lido SOB CADA UM (raio próprio); se algum
        // está mais de 1 mm dentro, a PERNA sobe por IK o que falta (o corpo não mexe). Joelho > 140° ou tornozelo fora de −35…+20° = desfaz.
        /// <summary>Chave da parte [G]; contador para o medidor; pontos da sola conferidos por pé.</summary>
        public static bool PernaSobeNaBorda = false; public static int PernasSubidasNaBorda; public static int BORDA_PONTOS = 12;

        void SubirPernasNaBorda()
        {
            if (pontosSola[0] == null || pontosSola[1] == null) return;
            bool borda = degrauPen[0] > 0f || degrauPen[1] > 0f || chaoPeAlto[0] - chaoPeBaixo[0] > 0.01f || chaoPeAlto[1] - chaoPeBaixo[1] > 0.01f || Mathf.Abs(chaoPeAlto[0] - chaoPeAlto[1]) > 0.01f;
            if (!borda) return;
            for (int k = 0; k < 2; k++)
            {
                var ps = pontosSola[k]; int passo = Mathf.Max(1, ps.Length / Mathf.Max(1, BORDA_PONTOS)); float pen = 0f;
                for (int j = 0; j < ossosSola[k].Length; j++) if (ossosSola[k][j] == null) return;
                for (int i = 0; i < ps.Length; i += passo)
                {
                    if (ps[i].cont) continue;
                    var w = PontoNoMundo(k, ps[i]); float ch = ChaoSemMovel(w); if (float.IsNaN(ch)) continue;
                    float dentro = ch - w.y; if (dentro > pen && dentro <= DEGRAU_PE_MAX) pen = dentro;
                }
                if (pen <= 0.001f) continue;
                var pe = k == 0 ? peE : peD; var dedo = k == 0 ? dedoE : dedoD;
                var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                if (pe == null || coxa == null || joelho == null) continue;
                Quaternion rc = coxa.rotation, rj = joelho.rotation, rp = pe.rotation;
                var fora = joelho.position - (coxa.position + pe.position) * 0.5f;
                var dica = joelho.position + (fora.sqrMagnitude > 1e-6f ? fora.normalized : transform.forward) * 0.3f;
                IK.DoisOssos(coxa, joelho, pe, pe.position + Vector3.up * (pen + FOLGA_ALVO), dica, 1f);
                pe.rotation = rp;
                bool foraDaLei = Vector3.Angle(joelho.position - coxa.position, pe.position - joelho.position) > 140f;
                if (!foraDaLei && dedo != null && neutroTz != null && !float.IsNaN(neutroTz[k]))
                {
                    float rel = Vector3.Angle(pe.position - joelho.position, dedo.position - pe.position) - neutroTz[k];
                    foraDaLei = rel > TZ_CIMA + 1f || rel < TZ_BAIXO - 1f;
                }
                if (foraDaLei) { coxa.rotation = rc; joelho.rotation = rj; pe.rotation = rp; continue; }
                PernasSubidasNaBorda++;
            }
        }

        void PassoFinalDoCorpo()
        {
            if (anim == null || quadril == null || solaPe < 0f || suspenso || pesoDeitado > 0f || !anim.gameObject.activeInHierarchy) return;
            // v6d: o LateUpdate pulou""")
PASSO[6][1] = p

TROCAS = [tuple(x) for x in DEGRAU] + [tuple(x) for x in PASSO] + RAIOS + CHAO_PE + CRONO


def main():
    desfazer = "--desfazer" in sys.argv
    with open(ALVO, encoding="utf-8", newline="") as f:
        s = f.read()
    crlf = "\r\n" in s
    t = s.replace("\r\n", "\n")
    lista = list(reversed(TROCAS)) if desfazer else TROCAS
    for antes, depois in lista:
        a, d2 = (depois, antes) if desfazer else (antes, depois)
        if t.count(a) != 1:
            print(f"ABORTA: trecho aparece {t.count(a)}x (esperado 1): {a.strip()[:90]!r}")
            return 1
        t = t.replace(a, d2)
    if os.path.normcase(os.path.abspath(ALVO)) == os.path.normcase(os.path.abspath(REAL)):   # ensaio em copia nao gera copia datada
        copia = os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_v6e' if desfazer else '_antes_v6e'}.cs")
        shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} v6e: {len(TROCAS)} trechos em {ALVO}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
