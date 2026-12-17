# 26/11/2026 (P04 SOLA DO APOIO, 3a mudanca - causas provadas em medidas/sola_apoio_conf_*_quadros.csv). Sobre o commit 880557ae4.
# Uso: python -I aplicar_sola_apoio_v3.py [--desfazer] [--arquivo <caminho>]   (editor FECHADO ou play=False conferido por quem chama)
# (a) DIGO: a conta da pele reproduz a malha assada (0,0 mm) mas o vertice mais baixo (ponta do Tenis_Digo, dedos dobrados) nao estava entre
#     os pontos (ponto mais perto a 6,3 mm; pontos 0...9,9 mm acima). Os pontos passam a ser escolhidos SEPARADAMENTE para a ponta (osso Toe)
#     e para o calcanhar (osso Foot), com leque mais fino (-80...+40 graus de 10 em 10, rolar +-15).
# (b) MedirSolaNaMalha (so usada sem pontos): BakeMesh(true) devolve no espaco do renderer -> localToWorldMatrix (TRS sem escala erra em
#     avatar com escala != 1: Dono da oficina 18,1 mm, Crianca 7,4 mm - a mesma regra da memoria do gari e do censo dos bichos, ba082f21b).
# Troca de texto exato e unica; se um trecho nao bate, NADA e gravado. Copia datada em antes/ (so do arquivo do Assets).
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
ALVO = sys.argv[sys.argv.index("--arquivo") + 1] if "--arquivo" in sys.argv else REAL

TROCAS = [
    ("static readonly float[] SOLA_INCLINAR = { -40f, -25f, -12f, 0f, 12f, 25f }, SOLA_ROLAR = { -12f, 0f, 12f };",
     "static readonly float[] SOLA_INCLINAR = { -80f, -70f, -60f, -50f, -40f, -30f, -20f, -10f, 0f, 10f, 20f, 30f, 40f }, SOLA_ROLAR = { -15f, 0f, 15f };   // 26/11 (Digo): leque mais fino"),
    ("var mo = new System.Collections.Generic.List<Vector3>(); float zMin = float.PositiveInfinity, zMax = float.NegativeInfinity;",
     "var mo = new System.Collections.Generic.List<Vector3>(); var gp = new System.Collections.Generic.List<bool>();   // gp: o vértice é da PONTA (osso Toe)"),
    ("ix.Add(i); mo.Add(w); float z = Vector3.Dot(w, frente); if (z < zMin) zMin = z; if (z > zMax) zMax = z;",
     "ix.Add(i); mo.Add(w); gp.Add(ehPonta[b]);"),
    ("""                    var escolhidos = new System.Collections.Generic.HashSet<int>();
                    foreach (float th in SOLA_INCLINAR) foreach (float ph in SOLA_ROLAR)
                    {
                        var dir = Quaternion.AngleAxis(th, lateral) * Quaternion.AngleAxis(ph, frente) * Vector3.down; int melhor = -1; float mv = float.NegativeInfinity;
                        for (int j = 0; j < mo.Count; j++) { float v = Vector3.Dot(mo[j], dir); if (v > mv) { mv = v; melhor = j; } }
                        if (melhor >= 0) escolhidos.Add(melhor);
                    }
                    const int FAIXAS = 6; var baixo = new int[FAIXAS]; for (int j = 0; j < FAIXAS; j++) baixo[j] = -1;
                    for (int j = 0; j < mo.Count; j++)
                    {
                        int fx = Mathf.Clamp((int)((Vector3.Dot(mo[j], frente) - zMin) / Mathf.Max(1e-5f, zMax - zMin) * FAIXAS), 0, FAIXAS - 1);
                        if (baixo[fx] < 0 || mo[j].y < mo[baixo[fx]].y) baixo[fx] = j;
                    }
                    foreach (int j in baixo) if (j >= 0) escolhidos.Add(j);
""",
     """                    var escolhidos = new System.Collections.Generic.HashSet<int>();
                    // 26/11/2026 (P04 SOLA DO APOIO, Digo — medidas/sola_apoio_conf_vila_quadros.csv): a ponta dobra em relação ao pé; com um leque só
                    // para o pé inteiro o vértice mais baixo da ponta do tênis ficava de fora (pontos 0…9,9 mm acima da malha). g = 0 calcanhar, 1 ponta.
                    for (int g = 0; g < 2; g++)
                    {
                        float zMin = float.PositiveInfinity, zMax = float.NegativeInfinity; int nG = 0;
                        for (int j = 0; j < mo.Count; j++) { if (gp[j] != (g == 1)) continue; nG++; float z = Vector3.Dot(mo[j], frente); if (z < zMin) zMin = z; if (z > zMax) zMax = z; }
                        if (nG == 0) continue;
                        foreach (float th in SOLA_INCLINAR) foreach (float ph in SOLA_ROLAR)
                        {
                            var dir = Quaternion.AngleAxis(th, lateral) * Quaternion.AngleAxis(ph, frente) * Vector3.down; int melhor = -1; float mv = float.NegativeInfinity;
                            for (int j = 0; j < mo.Count; j++) { if (gp[j] != (g == 1)) continue; float v = Vector3.Dot(mo[j], dir); if (v > mv) { mv = v; melhor = j; } }
                            if (melhor >= 0) escolhidos.Add(melhor);
                        }
                        const int FAIXAS = 6; var baixo = new int[FAIXAS]; for (int j = 0; j < FAIXAS; j++) baixo[j] = -1;
                        for (int j = 0; j < mo.Count; j++)
                        {
                            if (gp[j] != (g == 1)) continue;
                            int fx = Mathf.Clamp((int)((Vector3.Dot(mo[j], frente) - zMin) / Mathf.Max(1e-5f, zMax - zMin) * FAIXAS), 0, FAIXAS - 1);
                            if (baixo[fx] < 0 || mo[j].y < mo[baixo[fx]].y) baixo[fx] = j;
                        }
                        foreach (int j in baixo) if (j >= 0) escolhidos.Add(j);
                    }
"""),
    ("r.BakeMesh(malhaSola, true); var M = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = malhaSola.vertices;",
     "r.BakeMesh(malhaSola, true); var M = r.transform.localToWorldMatrix; var vs = malhaSola.vertices;   // 26/11 (P04): BakeMesh(true) é no espaço do renderer (com TRS sem escala errava 7–18 mm em avatar com escala ≠ 1)"),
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
        copia = os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_v3' if desfazer else '_antes_v3'}.cs")
        shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} v3: {len(TROCAS)} trechos em {ALVO}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
