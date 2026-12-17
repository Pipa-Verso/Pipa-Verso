import sys
p=sys.argv[1]
s=open(p,encoding='utf-8').read()
pares=[
 ('new[] { "Dar um abraço nele", "Disfarçar a emoção"', 'new[] { "O Digo é firmeza, claro que conheço", "Disfarçar a emoção"'),
 ('Dialogo.F("Digo", "Ih, que isso? Tá doente, é?"), Dialogo.F("Digo", "Tá, tá, chega. Bora que o vento não espera!")',
  'Dialogo.F("Digo", "Aí sim! Sabia que tu não ia esquecer do pai."), Dialogo.F("Digo", "Bora que o vento não espera!")'),
]
for a,b in pares:
    n=s.count(a)
    if n!=1: print("FALHOU",n,a[:40]); sys.exit(1)
    s=s.replace(a,b)
open(p,'w',encoding='utf-8',newline='').write(s); print("ok")
