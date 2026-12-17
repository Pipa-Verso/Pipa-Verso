# 26/11/2026 (P04 SOLA DO APOIO, v6b - PREPARADA, nao aplicada). Sobre o estado de PesNoChaoNpc.cs no commit 2ceeafd46 (v5), SEM a v6.
# Uso: python -I aplicar_sola_apoio_v6b.py [--desfazer] [--arquivo <caminho>]   (so com a trava; editor FECHADO ou play=False conferido)
# E a v6 (chao pelo raio sob o ponto mais baixo da sola de cada grupo) com duas correcoes de causa provada:
# (a) BALCAO - medidas/sola_apoio_v6_pelada_quadros.csv, Vendedor da Reelo Bikes Vila, t 10,07 e 10,20: os dois pes 134-170 mm acima do
#     piso, chao sob a sola = Collider_Loja_Balcao_Caixa_Object_6 (0,3197). O raio da v6 usava ChaoSemMovel, que parte 0,6 m ACIMA do ponto
#     (PesNoChaoNpc.cs: "var de = p + Vector3.up * 0.6f", em ChaoSemMovel) e so deixa passar banco/mesa/lixeira pelo nome: sob a borda do
#     balcao ele acha o balcao. Agora o raio sob a sola parte SOLA_RAIO_ACIMA (15 cm) acima do ponto.
# (b) BORDA DE GUIA/DEGRAU PARADO - medidas/sola_apoio_v6_loja_quadros.csv, Morador da cidade 38, pe D (196 quadros, -5,0 mm): chao 0,011
#     sob o tornozelo (sarjeta) e 0,160 sob a ponta (guia); o vertice do calcanhar que entra esta sobre a guia (0,160). Em FolgaDaMalha,
#     quando os dois chaos diferem mais que RAMPA_MAX, cada ponto usa SO o chao do grupo dele ("ps[i].ponta ? chPonta : chPe"): o calcanhar
#     que ainda esta sobre a guia e conferido contra a sarjeta. Agora, com o corpo PARADO, todos os pontos do pe sao conferidos contra o
#     chao MAIS ALTO dos dois (o pe apoia na guia). Andando continua como era (subir degrau). Nada gira: so a altura do quadril.
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
ALVO = sys.argv[sys.argv.index("--arquivo") + 1] if "--arquivo" in sys.argv else REAL

# as trocas da v6, lidas do proprio arquivo dela (uma fonte so)
_ns = {"__file__": os.path.join(AQUI, "aplicar_sola_apoio_v6.py")}
_src = open(_ns["__file__"], encoding="utf-8").read().split("\ndef main")[0]
_argv = sys.argv; sys.argv = [_argv[0]]
exec(compile(_src, _ns["__file__"], "exec"), _ns)
sys.argv = _argv
V6 = _ns["TROCAS"]


def _troca(txt, a, b):
    assert txt.count(a) == 1, (txt.count(a), a[:70])
    return txt.replace(a, b)


d1 = V6[1][1]
d1 = _troca(d1, "                chaoY[i] = ChaoSemMovel(p);\n", "                chaoY[i] = ChaoSobSola(p);\n")
d1 = _troca(d1, "        /// <summary>Posição no mundo de um ponto da sola do pé k, pela conta da pele, na pose de agora.</summary>\n",
            """        /// <summary>m acima do ponto da sola de onde o raio do chão parte. 26/11/2026: com os 0,6 m do <see cref="ChaoSemMovel"/> o raio sob a
        /// borda do balcão achava o balcão (Vendedor da Reelo Bikes Vila 134–170 mm no ar em 2 quadros, sola_apoio_v6_pelada_quadros.csv).</summary>
        public static float SOLA_RAIO_ACIMA = 0.15f;

        /// <summary>Chão (y) embaixo de um ponto da SOLA: raio que parte SOLA_RAIO_ACIMA acima dele; móvel acima da base não é chão. NaN sem chão.</summary>
        float ChaoSobSola(Vector3 p)
        {
            var de = p + Vector3.up * SOLA_RAIO_ACIMA; float falta = SOLA_RAIO_ACIMA + 60f;
            for (int k = 0; k < 4; k++)
            {
                if (!Physics.Raycast(de, Vector3.down, out var h, falta, MascaraChao, QueryTriggerInteraction.Ignore)) return float.NaN;
                if (h.point.y - transform.position.y <= MOVEL_ACIMA || !Movel(h.collider)) return h.point.y;
                falta -= h.distance + 0.01f; de = h.point + Vector3.down * 0.01f;
            }
            return float.NaN;
        }

        /// <summary>Posição no mundo de um ponto da sola do pé k, pela conta da pele, na pose de agora.</summary>
""")
d2 = V6[2][1]
d2 = _troca(d2, "                bool rampa = Mathf.Abs(chPonta - chPe) <= RAMPA_MAX && sB - sA > 0.2f;\n",
            """                bool rampa = Mathf.Abs(chPonta - chPe) <= RAMPA_MAX && sB - sA > 0.2f;
                // 26/11/2026 (Morador 38 parado na borda da guia, calcanhar 5 mm dentro dela): PARADO sobre um degrau, o pé apoia no chão mais alto
                bool degrauParado = Mathf.Abs(chPonta - chPe) > RAMPA_MAX && vBaseQ < DEGRAU_PARADO_V; float chAlto = Mathf.Max(chPe, chPonta);
""")
d2 = _troca(d2, "                    float ch = rampa ? chPe + (chPonta - chPe) * Mathf.Clamp01((ps[i].s - sA) / (sB - sA)) : ps[i].ponta ? chPonta : chPe;\n",
            "                    float ch = rampa ? chPe + (chPonta - chPe) * Mathf.Clamp01((ps[i].s - sA) / (sB - sA)) : degrauParado ? chAlto : ps[i].ponta ? chPonta : chPe;\n")
d1 = _troca(d1, "        public static float SOLA_TROCA_PONTO = 0.001f;\n",
            """        public static float SOLA_TROCA_PONTO = 0.001f;
        /// <summary>m/s do corpo abaixo dos quais quem está sobre uma borda (guia, degrau) apoia o pé inteiro no chão mais alto.</summary>
        public static float DEGRAU_PARADO_V = 0.1f;
        /// <summary>m: o raio sob a sola só aceita CHÃO — superfície mais que isto acima do chão sob o osso (balcão, móvel, skate) não vale; fica o raio do osso.</summary>
        public static float SOLA_SO_CHAO = 0.08f;
""")
# (c) ordem do coordenador 02:55: o raio sob a sola so aceita CHAO (ate 8 cm acima do chao sob o osso do pe / da ponta); senao, o raio do osso
d2 = _troca(d2, "                if (float.IsNaN(chPe)) chPe = chPonta; if (float.IsNaN(chPonta)) chPonta = chPe; if (float.IsNaN(chPe)) continue;\n",
            """                float chOssoPe = ChaoDoRaio(k == 0 ? peE : peD, k), chOssoPonta = ChaoDoRaio(k == 0 ? dedoE : dedoD, 2 + k);
                if (float.IsNaN(chPe) || (!float.IsNaN(chOssoPe) && chPe - chOssoPe > SOLA_SO_CHAO)) chPe = chOssoPe;
                if (float.IsNaN(chPonta) || (!float.IsNaN(chOssoPonta) && chPonta - chOssoPonta > SOLA_SO_CHAO)) chPonta = chOssoPonta;
                if (float.IsNaN(chPe)) chPe = chPonta; if (float.IsNaN(chPonta)) chPonta = chPe; if (float.IsNaN(chPe)) continue;
""")
TROCAS = [V6[0], (V6[1][0], d1), (V6[2][0], d2)]


def main():
    desfazer = "--desfazer" in sys.argv
    with open(ALVO, encoding="utf-8", newline="") as f:
        s = f.read()
    crlf = "\r\n" in s
    t = s.replace("\r\n", "\n")
    if not desfazer and V6[1][1] in t:
        print("ABORTA: a v6 esta aplicada neste arquivo; desfaca-a antes (aplicar_sola_apoio_v6.py --desfazer) ou use aplicar_sola_apoio_v6_para_v6b.py")
        return 1
    for antes, depois in TROCAS:
        a, d = (depois, antes) if desfazer else (antes, depois)
        if t.count(a) != 1:
            print(f"ABORTA: trecho aparece {t.count(a)}x (esperado 1): {a.strip()[:90]!r}")
            return 1
        t = t.replace(a, d)
    if os.path.normcase(os.path.abspath(ALVO)) == os.path.normcase(os.path.abspath(REAL)):   # ensaio em copia nao gera copia datada
        copia = os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_v6b' if desfazer else '_antes_v6b'}.cs")
        shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} v6b: {len(TROCAS)} trechos em {ALVO}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
