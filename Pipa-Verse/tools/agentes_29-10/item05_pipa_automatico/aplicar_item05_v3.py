# Item 5 v3 (30/10): so valores do PilotoAutomatico (Play mostrou oscilacao de ~10 graus, ciclo ~20 s, depois do clique)
import sys, io, os
p = os.path.join(sys.argv[1], "Pipa.cs"); s = io.open(p, encoding="utf-8", newline="").read()
for a, b in [("AUTO_VEL = 5f, AUTO_SEGURA = 1.6f;", "AUTO_VEL = 8f, AUTO_SEGURA = 3.5f;"),
             ("const float AUTO_INT = 0.35f, AUTO_INT_MAX = 12f;", "const float AUTO_INT = 0.5f, AUTO_INT_MAX = 12f, AUTO_VOLTA = 2.5f;"),
             ("float voltar = Mathf.Clamp(erro * 1.2f + integAuto * AUTO_INT, -AUTO_VEL, AUTO_VEL);", "float voltar = Mathf.Clamp(erro * AUTO_VOLTA + integAuto * AUTO_INT, -AUTO_VEL, AUTO_VEL);")]:
    if s.count(a) != 1: print("ancora:", a); sys.exit(1)
    s = s.replace(a, b)
io.open(p, "w", encoding="utf-8", newline="").write(s); print("ok v3")
