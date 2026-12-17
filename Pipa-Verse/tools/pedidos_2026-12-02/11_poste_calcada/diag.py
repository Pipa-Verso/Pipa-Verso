import sys, math
sys.argv=["x"]
exec(open("plano11.py",encoding="utf-8").read().split("# ---------------- 1)")[0])
pts={"038":(866.7,124.54,0.1),"010":(881.7,127.6,0.15),"038b":(866.7,127.6,0.15)}
for a in pts:
  for n in ["Poste_RE_0648","Poste_RE_0647","Poste_RE_0649"]:
    A=pts[a]; B=RE[n]
    print(a,n,round(math.dist(A[:2],B[:2]),1), motivo_vao(A,B,"ilha"), predio_no_vao(A,B), RG.eixos_cruzados(A,B), round(RG.asfalto_no_vao(A,B),2))
print(chao(866.7,124.54), chao(866.7,127.6), chao(881.7,127.6))
