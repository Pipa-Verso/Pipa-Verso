import os, shutil, sys, glob
B=r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b"; A=r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
NOVOS={"AjustesPipaJogador.cs":"PipaVerse/Scripts","PipaJogabilidade.cs":"PipaVerse/Scripts","MaosPipaPrimeiraPessoa.cs":"PipaVerse/Scripts",
 "JogoPipaJogabilidade.cs":"PipaVerse/Scripts","RabiolaFitas.cs":"PipaVerse/Scripts","RabiolasNosFios.cs":"PipaVerse/Scripts",
 "PassagemLojas.cs":"PipaVerse/Scripts/Mundo","RolinhosLinha.cs":"PipaVerse/Scripts/Demo","T09PlatoVila.cs":"PipaVerse/Editor"}
ordem=["t01_t02_npcs","t03_pipas_setor","t04_jogabilidade","t07_t08_lojas","t05_rabiolas","t06_rolinhos","t09_plato_vila"]
lote={}
for t in ordem:
    for f in glob.glob(os.path.join(B,t,"novo","*.cs")):
        n=os.path.basename(f)
        if t=="t04_jogabilidade" and n=="RabiolaFitas.cs": continue
        if n in NOVOS: dst=NOVOS[n]+"/"+n
        else:
            ach=[p for p in glob.glob(os.path.join(A,"PipaVerse","**",n),recursive=True)]
            if len(ach)!=1: print("AMBIGUO/SEM",n,ach); sys.exit(1)
            dst=os.path.relpath(ach[0],A).replace("\\","/")
        lote[dst]=(f,t)
out=os.path.join(B,"lote_final"); shutil.rmtree(out,ignore_errors=True); os.makedirs(os.path.join(out,"cs"))
with open(os.path.join(out,"lista.txt"),"w",encoding="utf-8") as L:
    for dst,(f,t) in sorted(lote.items()):
        shutil.copy2(f,os.path.join(out,"cs",os.path.basename(f))); L.write(f"{t}\t{dst}\n"); print(t,dst)
