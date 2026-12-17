# 26/11/2026 (P04 SOLA DO APOIO, 5a mudanca - PREPARADA, nao aplicada). Sobre o commit 2aee45cb1 (v3 + v4).
# Uso: python -I aplicar_sola_apoio_v5.py [--desfazer] [--arquivo <caminho>]   (so com a trava; editor FECHADO ou play=False conferido)
# CAUSA PROVADA (medidas/sola_apoio_v4_vila_quadros.csv, Digo): chao certo (inst24_1_tri_pedra, chao_var 0), conta da pele = malha assada
# (pele_menos_malha 0,0 mm, escala 1,0000), pe direito PLANO exato (+0,5 mm, pontos_menos_malha 0,0); o pe esquerdo, apoiado na PONTA
# (incl -40 graus, dedos dobrados), tem os pontos 3,2...6,8 mm ACIMA do vertice mais baixo da malha (ponto mais perto a 6,3 mm): os
# vertices de baixo da sola na dobra dos dedos nao sao extremos em nenhuma direcao do leque (pe rigido em repouso), entao nao sao escolhidos.
# CORRECAO: alem do leque, a FAIXA de baixo inteira da sola (vertices ate SOLA_FAIXA acima do mais baixo de cada grupo, ponta e calcanhar),
# usada so em quem esta a menos de SOLA_PERTO_M da camera (onde o milimetro se ve); longe continua o leque (custo). Nada gira.
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
ALVO = sys.argv[sys.argv.index("--arquivo") + 1] if "--arquivo" in sys.argv else REAL

TROCAS = [
    # campos
    ("""        readonly PontoSola[][] pontosSola = new PontoSola[2][];
""",
     """        readonly PontoSola[][] pontosSola = new PontoSola[2][];
        // 26/11/2026 (P04 SOLA DO APOIO, Digo): perto da câmera, o leque + a FAIXA de baixo inteira da sola (pé apoiado na ponta, dedos dobrados:
        // o vértice mais baixo fica na dobra e não é extremo de nenhuma direção do leque — pontos 3,2…6,8 mm acima da malha no Digo).
        readonly PontoSola[][] pontosPerto = new PontoSola[2][]; bool solaPerto; float proxPerto;
        /// <summary>m da câmera até onde vale a faixa inteira da sola; m de altura da faixa acima do vértice mais baixo; teto de pontos por pé e por malha.</summary>
        public static float SOLA_PERTO_M = 20f, SOLA_FAIXA = 0.02f; public static int SOLA_FAIXA_MAX = 400;
"""),
    # montagem: zera
    ("""            pontosSola[0] = pontosSola[1] = null;
            if (anim == null || anim.avatar == null || !anim.avatar.isHuman) return;""",
     """            pontosSola[0] = pontosSola[1] = null; pontosPerto[0] = pontosPerto[1] = null;
            if (anim == null || anim.avatar == null || !anim.avatar.isHuman) return;"""),
    ("""            var listas = new[] { new System.Collections.Generic.List<PontoSola>(), new System.Collections.Generic.List<PontoSola>() };
""",
     """            var listas = new[] { new System.Collections.Generic.List<PontoSola>(), new System.Collections.Generic.List<PontoSola>() };
            var listasPerto = new[] { new System.Collections.Generic.List<PontoSola>(), new System.Collections.Generic.List<PontoSola>() };
"""),
    # montagem: leque + faixa
    ("""                    foreach (int j in escolhidos)
                    {
                        var w = bw[ix[j]]; var v = vs[ix[j]]; var q = new PontoSola { ponta = ehPonta[w.boneIndex0] };""",
     """                    // a faixa de baixo inteira de cada grupo (só usada perto da câmera); acima do teto, um a cada "passoF"
                    var todos = new System.Collections.Generic.HashSet<int>(escolhidos);
                    for (int g = 0; g < 2; g++)
                    {
                        float yMinG = float.PositiveInfinity; int nF = 0;
                        for (int j = 0; j < mo.Count; j++) if (gp[j] == (g == 1) && mo[j].y < yMinG) yMinG = mo[j].y;
                        if (float.IsInfinity(yMinG)) continue;
                        for (int j = 0; j < mo.Count; j++) if (gp[j] == (g == 1) && mo[j].y <= yMinG + SOLA_FAIXA) nF++;
                        int passoF = Mathf.Max(1, Mathf.CeilToInt(nF / (float)Mathf.Max(1, SOLA_FAIXA_MAX / 2))), cF = 0;
                        for (int j = 0; j < mo.Count; j++) if (gp[j] == (g == 1) && mo[j].y <= yMinG + SOLA_FAIXA && (cF++ % passoF) == 0) todos.Add(j);
                    }
                    foreach (int j in todos)
                    {
                        var w = bw[ix[j]]; var v = vs[ix[j]]; var q = new PontoSola { ponta = ehPonta[w.boneIndex0] };"""),
    ("""                        listas[k].Add(q);
""",
     """                        listasPerto[k].Add(q); if (escolhidos.Contains(j)) listas[k].Add(q);
"""),
    ("""                pontosSola[k] = listas[k].ToArray(); ossosSola[k] = ossos[k].ToArray(); linhaYSola[k] = new Vector4[ossosSola[k].Length];""",
     """                pontosSola[k] = listas[k].ToArray(); pontosPerto[k] = listasPerto[k].ToArray(); ossosSola[k] = ossos[k].ToArray(); linhaYSola[k] = new Vector4[ossosSola[k].Length];"""),
    ("""            if (pontosSola[0] == null || pontosSola[1] == null) pontosSola[0] = pontosSola[1] = null;   // só vale com os DOIS pés medidos""",
     """            if (pontosSola[0] == null || pontosSola[1] == null) { pontosSola[0] = pontosSola[1] = null; pontosPerto[0] = pontosPerto[1] = null; }   // só vale com os DOIS pés medidos"""),
    # uso
    ("""            if (pontosSola[0] == null || pontosSola[1] == null) return float.MaxValue;
            float menor = float.MaxValue; folgaPeMalha[0] = folgaPeMalha[1] = float.MaxValue;""",
     """            if (pontosSola[0] == null || pontosSola[1] == null) return float.MaxValue;
            if (Time.time >= proxPerto)   // 26/11 (Digo): perto da câmera vale a faixa inteira da sola
            {
                proxPerto = Time.time + 0.5f; var camS = Camera.main;
                solaPerto = camS != null && (camS.transform.position - transform.position).sqrMagnitude < SOLA_PERTO_M * SOLA_PERTO_M;
            }
            float menor = float.MaxValue; folgaPeMalha[0] = folgaPeMalha[1] = float.MaxValue;"""),
    ("""                var ps = pontosSola[k];
""",
     """                var ps = solaPerto && pontosPerto[k] != null ? pontosPerto[k] : pontosSola[k];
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
        copia = os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_v5' if desfazer else '_antes_v5'}.cs")
        shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} v5: {len(TROCAS)} trechos em {ALVO}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
