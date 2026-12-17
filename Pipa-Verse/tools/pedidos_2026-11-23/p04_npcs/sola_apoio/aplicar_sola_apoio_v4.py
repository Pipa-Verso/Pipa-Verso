# 26/11/2026 (P04 SOLA DO APOIO, 4a mudanca - causa provada). Sobre a v3 (aplicar_sola_apoio_v3.py).
# Uso: python -I aplicar_sola_apoio_v4.py [--desfazer] [--raiz <pasta Scripts>]   (editor FECHADO ou play=False conferido por quem chama)
# CAUSA (medidas/sola_apoio_v3antes_vilasemlim.csv x _vila.csv + codigo): os 6 da pelada ficam com o pe de apoio a -12...-30 mm COM e SEM
# o limitador de juntas. Quem escreve a pose deles e o FutebolPES/TocadorPES.cs (ordem 20500, linha 193: poe o quadril do clipe do PES),
# DEPOIS do PesNoChaoNpc (10050): a altura dos pes nunca e refeita. O LimitePernasNpc (20600) tambem mexe nas pernas depois.
# CORRECAO: um ultimo passo (SolaDepoisDeTudo, ordem 20700) que SO SOBE o quadril quando algum ponto da sola ficou abaixo do chao depois de
# tudo (nunca desce: pulo e chute do clipe continuam; nenhuma junta gira).
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
RAIZ = sys.argv[sys.argv.index("--raiz") + 1] if "--raiz" in sys.argv else REAL
ALVO = RAIZ + "/Avatar/PesNoChaoNpc.cs"
NOVO = RAIZ + "/Avatar/SolaDepoisDeTudo.cs"

NOVO_TXT = """using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// 26/11/2026 (P04 SOLA DO APOIO, LEI "nada entra em nada"): último passo do quadro para a sola dos NPCs humanos.
    /// O PesNoChaoNpc (10050) põe o pé de apoio no chão, mas há quem escreva a pose DEPOIS dele: o TocadorPES da pelada (20500, põe o
    /// quadril do clipe do PES) e o limitador de juntas LimitePernasNpc (20600). Medido em 26/11 (sola_apoio_v3antes_vila*.csv): os 6 da
    /// pelada com o pé de apoio a −12…−30 mm, com e sem o limitador. Aqui, depois de todos, o PesNoChaoNpc confere os pontos da sola na pose
    /// final e, se algum ficou abaixo do chão, SOBE o quadril o que falta (nunca desce; nenhuma junta gira). Quem cria: PesNoChaoNpc.Usar.
    /// </summary>
    [DefaultExecutionOrder(20700)]
    public class SolaDepoisDeTudo : MonoBehaviour
    {
        /// <summary>O ajuste de pés deste morador.</summary>
        [System.NonSerialized] public PesNoChaoNpc pes;

        void LateUpdate()
        {
            if (pes != null && pes.isActiveAndEnabled) pes.SubirSeEntrou();
        }
    }
}
"""

TROCAS = [
    ("""            pontosSola[0] = pontosSola[1] = null; smrPe = null; correcaoMalha = 0f;   // 25/11/2026 (P04 SOLA DO APOIO): avatar novo, sola nova
""",
     """            pontosSola[0] = pontosSola[1] = null; smrPe = null; correcaoMalha = 0f;   // 25/11/2026 (P04 SOLA DO APOIO): avatar novo, sola nova
            // 26/11/2026 (P04 SOLA DO APOIO): depois do TocadorPES (20500) e do limitador de juntas (20600), a sola é conferida de novo — SolaDepoisDeTudo.cs
            { var sd = GetComponent<SolaDepoisDeTudo>(); if (sd == null) sd = gameObject.AddComponent<SolaDepoisDeTudo>(); sd.pes = this; }
"""),
    ("""        // ---- 25/11/2026 (P04 SOLA DO APOIO): PARADO, os DOIS pés no chão.
""",
     """        // ---- 26/11/2026 (P04 SOLA DO APOIO): depois de TUDO (SolaDepoisDeTudo, ordem 20700), a sola não fica dentro do chão.
        /// <summary>m: subida máxima deste passo (acima disso é degrau/escada/pose que não é de apoio: não mexe).</summary>
        public static float SUBIR_MAX = 0.12f;
        /// <summary>Para a conferência: quantas vezes (todos os avatares) o último passo subiu um corpo.</summary>
        public static int SubidasFinais;
        /// <summary>Na pose FINAL do quadro, se algum ponto da sola ficou abaixo do chão, sobe o quadril o que falta. Só sobe; nenhuma junta gira.</summary>
        public void SubirSeEntrou()
        {
            if (anim == null || quadril == null || solaPe < 0f || suspenso || pesoDeitado > 0f || !anim.gameObject.activeInHierarchy) return;
            float f = FolgaDaMalha(); if (f == float.MaxValue) return;
            float sobe = FOLGA_ALVO - f; if (sobe <= 0.0002f || sobe > SUBIR_MAX) return;
            quadril.position += Vector3.up * sobe; SubidasFinais++;
            if (quadrilDeixado.HasValue) { quadrilDeixado = quadril.localPosition; rotDeixada = quadril.localRotation; }   // a marca do "Animator não escreveu" acompanha
        }

        // ---- 25/11/2026 (P04 SOLA DO APOIO): PARADO, os DOIS pés no chão.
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
    if os.path.normcase(os.path.abspath(RAIZ)) == os.path.normcase(os.path.abspath(REAL)):   # ensaio em copia nao gera copia datada
        copia = os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_v4' if desfazer else '_antes_v4'}.cs")
        shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    if desfazer:
        for x in (NOVO, NOVO + ".meta"):
            if os.path.exists(x):
                os.remove(x)
    else:
        with open(NOVO, "w", encoding="utf-8", newline="") as f:
            f.write(NOVO_TXT.replace("\n", "\r\n") if crlf else NOVO_TXT)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} v4: {len(TROCAS)} trechos em {ALVO} + {'apagado' if desfazer else 'criado'} {NOVO}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
