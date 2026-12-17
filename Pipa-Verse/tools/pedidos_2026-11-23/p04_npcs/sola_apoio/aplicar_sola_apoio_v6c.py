# 26/11/2026 (P04 SOLA DO APOIO, v6c - PREPARADA, nao aplicada). Sobre o commit a778f4fef (v6b + trava andando).
# Uso: python -I aplicar_sola_apoio_v6c.py [--desfazer] [--arquivo <caminho>]   (so com a trava; editor FECHADO ou play=False conferido)
# CAUSA PROVADA (medidas/sola_apoio_v6b_pelada_quadros.csv:5346, Empinador_Biel andando numa RAMPA, pe E, ponta, -3,9 mm): o chao sob o
# osso do pe e -0,0301, sob o osso da ponta -0,0055 e sob o vertice da ponta que entra -0,0004. O chao sobe 24,6 mm do tornozelo ate o osso
# da ponta; o bico do tenis fica uns 20 % alem do osso da ponta, onde o chao ja subiu mais ~5 mm (-0,0055 + 0,2 x 24,6 = -0,0006, o medido).
# Em FolgaDaMalha o chao de cada ponto e interpolado entre os dois raios do pe, mas PRESO entre eles (Mathf.Clamp01) e a posicao "s" de cada
# ponto ao longo do pe tambem e presa em 0...1 na montagem: do bico para a frente e do calcanhar para tras o chao nao acompanha a rampa.
# CORRECAO: em rampa (diferenca <= RAMPA_MAX entre os dois raios) o chao e EXTRAPOLADO ate SOLA_RAMPA_FORA (75 % do pe) alem dos raios;
# "s" passa a guardar a posicao real do ponto (-0,75...1,75). Degrau continua como era. Nada gira.
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
ALVO = sys.argv[sys.argv.index("--arquivo") + 1] if "--arquivo" in sys.argv else REAL

TROCAS = [
    ("""                        q.s = Mathf.Clamp01(Vector3.Dot(mo[j] - pePos, frente) / Mathf.Max(0.01f, comp));""",
     """                        q.s = Mathf.Clamp(Vector3.Dot(mo[j] - pePos, frente) / Mathf.Max(0.01f, comp), -SOLA_RAMPA_FORA, 1f + SOLA_RAMPA_FORA);   // 26/11 (v6c): a posição real ao longo do pé"""),
    ("""                    float ch = rampa ? chPe + (chPonta - chPe) * Mathf.Clamp01((ps[i].s - sA) / (sB - sA)) : degrauParado ? chAlto : ps[i].ponta ? chPonta : chPe;""",
     """                    // 26/11/2026 (v6c, Biel na rampa: bico do tênis 3,9 mm dentro): em rampa o chão segue além dos dois raios (até SOLA_RAMPA_FORA do pé)
                    float ch = rampa ? chPe + (chPonta - chPe) * Mathf.Clamp((ps[i].s - sA) / (sB - sA), -SOLA_RAMPA_FORA, 1f + SOLA_RAMPA_FORA) : degrauParado ? chAlto : ps[i].ponta ? chPonta : chPe;"""),
    ("""        public static float SOLA_SO_CHAO = 0.08f;
""",
     """        public static float SOLA_SO_CHAO = 0.08f;
        /// <summary>Fração do comprimento do pé até onde o chão de uma RAMPA é extrapolado além dos dois raios (bico do calçado, trás do calcanhar).</summary>
        public static float SOLA_RAMPA_FORA = 0.75f;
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
        copia = os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_v6c' if desfazer else '_antes_v6c'}.cs")
        shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} v6c: {len(TROCAS)} trechos em {ALVO}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
