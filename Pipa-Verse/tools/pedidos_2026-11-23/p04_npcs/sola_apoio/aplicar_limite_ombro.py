# 26/11/2026 (P04, parte [F] - PREPARADA, nao aplicada): adução do ombro dos NPCs dentro da Biomecanica. So Avatar/LimitePernasNpc.cs.
# Uso: python -I aplicar_limite_ombro.py [--desfazer] [--arquivo <caminho>]
# CAUSA: Moradora alegre, Right_ombro_abd -34,4 graus em 1 quadro (limite -30...180; medidas/biomecanica_v6d_agora.txt) e -37,3...-33,7 em 2
# quadros a 01:37 (biomecanica_solav4.txt). Na janela em que saiu do limite ela tocava clipes do PES, entre eles os de goleiro
# (20_goleiro_reposicao_mao, 28_goleiro_bola_na_mao, 18_goleiro_encaixe: sola_apoio_v6d_vilaagora_quadros.csv, coluna clipe_pes); na janela
# "antes" (sem PES) deu 0 fora. Quem escreve o braco e o FutebolPES/TocadorPES.cs (ordem 20500). O limitador dos NPCs (LimitePernasNpc.cs,
# ordem 20600) so limita o ombro PARA TRAS (Ombro(): OMBRO_TRAS = -55); a adução (braco cruzando na frente do peito) nao tem limite.
# CORRECAO: depois do Ombro(), com a chave LimiteBracosNpc, o braco que passa de OMBRO_ADU (-29 graus, 1 de margem) volta ao limite girando
# so o braco no ombro, na mesma medida da classe Biomecanica (asin(braco . fora do peito)). Chave DESLIGADA no codigo.
import sys, os, shutil, datetime
AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/LimitePernasNpc.cs"
ALVO = sys.argv[sys.argv.index("--arquivo") + 1] if "--arquivo" in sys.argv else REAL
TROCAS = [
    ("""                Ombro();
""", """                Ombro();
                if (LimiteBracosNpc) OmbroAbd();   // 26/11/2026 (P04 [F]): adução do ombro dentro da Biomecanica
"""),
    ("""        /// <summary>Ombro: braço para trás do tronco até −55°""",
     """        /// <summary>26/11/2026 (P04 [F]): chave do limite de ADUÇÃO do ombro dos NPCs (braço cruzando na frente do peito). Medido: Moradora alegre
        /// no clipe de goleiro do PES, Right_ombro_abd −34,4…−37,3° (lei −30…180).</summary>
        public static bool LimiteBracosNpc = false;
        /// <summary>Graus: adução máxima do ombro (lei −30; 1° de margem). Contador para o medidor.</summary>
        public static float OMBRO_ADU = -29f; public static int CorrecoesOmbroAbd;

        /// <summary>Adução do ombro (asin(braço · fora do peito), a medida da classe Biomecanica): o braço volta a OMBRO_ADU girando só no ombro.</summary>
        void OmbroAbd()
        {
            if (peito == null) return;
            var raiz = an.transform.rotation;
            var d = (Quaternion.Inverse(raiz) * peito.rotation) * Quaternion.Inverse(peito0);
            Vector3 direita = raiz * (d * direita0);
            for (int k = 0; k < 2; k++)
            {
                Transform ba = braco[2 * k], an2 = braco[2 * k + 1]; if (ba == null || an2 == null) continue;
                var a = (an2.position - ba.position).normalized; var fora = k == 0 ? direita : -direita;   // braco[0..1] = direito, [2..3] = esquerdo
                float c = Vector3.Dot(a, fora), lim = Mathf.Sin(OMBRO_ADU * Mathf.Deg2Rad); if (c >= lim) continue;
                var perp = a - fora * c; if (perp.sqrMagnitude < 1e-8f) continue;
                var nova = (perp.normalized * Mathf.Sqrt(1f - lim * lim) + fora * lim).normalized;
                ba.rotation = Quaternion.FromToRotation(a, nova) * ba.rotation; CorrecoesOmbroAbd++;
            }
        }

        /// <summary>Ombro: braço para trás do tronco até −55°"""),
]
def main():
    desfazer = "--desfazer" in sys.argv
    s = open(ALVO, encoding="utf-8", newline="").read(); crlf = "\r\n" in s; t = s.replace("\r\n", "\n")
    for antes, depois in TROCAS:
        a, d = (depois, antes) if desfazer else (antes, depois)
        if t.count(a) != 1:
            print(f"ABORTA: trecho aparece {t.count(a)}x (esperado 1): {a.strip()[:90]!r}"); return 1
        t = t.replace(a, d)
    if os.path.normcase(os.path.abspath(ALVO)) == os.path.normcase(os.path.abspath(REAL)):
        shutil.copy2(ALVO, os.path.join(AQUI, "..", "antes", f"LimitePernasNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_F' if desfazer else '_antes_F'}.cs"))
    open(ALVO, "w", encoding="utf-8", newline="").write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} [F] ombro: {len(TROCAS)} trechos em {ALVO}"); return 0
if __name__ == "__main__":
    sys.exit(main())
