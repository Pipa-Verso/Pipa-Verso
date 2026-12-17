# Gera ue/rs/t02_prova_montar16.cs = t02_prova_montar15.cs (mesmos limites e medidas) com saída em rodada16_montar/, o giro da clavícula
# (Pedalar.CorrecaoOmbroGraus) no log e prova inválida se o Play não tem a rodada16.
import sys
src = open(r"D:/Pipa Verse/Pipa-Verse/tools/ue/rs/t02_prova_montar15.cs", encoding="utf-8").read()
def tr(a, b, n=1):
    global src
    c = src.count(a)
    if c != n: sys.exit(f"TRECHO {c}x: {a[:90]!r}")
    src = src.replace(a, b)
tr("rodada15_montar/", "rodada16_montar/", 2)
tr("// 16/11/2026 (t02 — RODADA 15 = prova", "// 16/11/2026 (t02 — RODADA 16: igual à prova15 + giro da clavícula no log). Base: RODADA 15 = prova")
tr('$" | IK mão {ped.CorrecaoMaoMm:F1} mm {ped.CorrecaoMaoGraus:F1}°"', '$" | IK mão {ped.CorrecaoMaoMm:F1} mm {ped.CorrecaoMaoGraus:F1}° clavícula {ped.CorrecaoOmbroGraus:F1}°"')
tr("corrMaoGMax = Mathf.Max(corrMaoGMax, ped.CorrecaoMaoGraus); }", "corrMaoGMax = Mathf.Max(corrMaoGMax, ped.CorrecaoMaoGraus); ombroMax = Mathf.Max(ombroMax, ped.CorrecaoOmbroGraus); }")
tr("static float corrMaoMax, corrMaoGMax;", "static float corrMaoMax, corrMaoGMax, ombroMax;")
tr("corrMaoMax = 0f; corrMaoGMax = 0f;", "corrMaoMax = 0f; corrMaoGMax = 0f; ombroMax = 0f;")
tr('GetProperty("CorrecaoMaoMm") == null) { Fim("PROVA INVÁLIDA: o Pedalar.cs deste Play não tem a rodada15', 'GetProperty("CorrecaoOmbroGraus") == null) { Fim("PROVA INVÁLIDA: o Pedalar.cs deste Play não tem a rodada16')
tr('return "INVÁLIDA: sem rodada15"', 'return "INVÁLIDA: sem rodada16"')
tr("IK das mãos no montar: até {corrMaoMax:F1} mm / {corrMaoGMax:F1}°", "IK das mãos no montar: até {corrMaoMax:F1} mm / {corrMaoGMax:F1}°, clavícula até {ombroMax:F1}° [≤ 12]")
tr("=== t02 prova15 do MONTAR", "=== t02 prova16 do MONTAR")
open(r"D:/Pipa Verse/Pipa-Verse/tools/ue/rs/t02_prova_montar16.cs", "w", encoding="utf-8").write(src)
print("ok ue/rs/t02_prova_montar16.cs")
