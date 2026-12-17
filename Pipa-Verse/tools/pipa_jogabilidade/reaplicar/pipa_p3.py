import sys, os
os.chdir(sys.argv[1])
def patch(arq, old, new):
    s = open(arq, encoding='utf-8').read()
    if s.count(old) != 1: sys.exit(f"ERRO {arq} {s.count(old)}x: {old[:80]!r}")
    open(arq, 'w', encoding='utf-8').write(s.replace(old, new)); print("ok", arq)
patch('Pipa.cs', '''            kiteMesh = Object.Instantiate(de.kiteMesh.gameObject, raiz.transform).transform;''',
'''            // pipa-modelo: construída de novo (a física da cauda guarda o repouso da pose em que nasce; a cópia nasceria torta);
            // a feita à mão: cópia exata (as imperfeições não se refazem)
            kiteMesh = (de.EhModeloRef ? ConstruirMalha(Color.white, modeloRef: de.ModeloAtual.Substring(4)) : Object.Instantiate(de.kiteMesh.gameObject)).transform;
            kiteMesh.SetParent(raiz.transform, false);
            kiteMesh.localScale = de.kiteMesh.localScale;''')
patch('Entrada.cs', '''a.inventory = a.pegarSkate = false;''', '''a.inventory = a.pegarSkate = a.kiteHeld = false;''')
