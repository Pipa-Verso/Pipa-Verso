"""T13: desfaz o som dos carros (com as travas, fora do Play): apaga SomVeiculos.cs e Resources/SomVeiculos e devolve o SonsCidade
mais recente de antes/ SÓ se ninguém mais mexeu nele depois (senão avisa: tirar à mão as 3 edições marcadas "T13")."""
import os, glob, shutil
RAIZ = os.environ.get("T13_RAIZ", r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse")
AQUI = os.path.dirname(os.path.abspath(__file__))
for rel in ["Scripts/Audio/SomVeiculos.cs", "Scripts/Audio/SomVeiculos.cs.meta", "Resources/SomVeiculos.meta"]:
    p = os.path.join(RAIZ, rel)
    if os.path.exists(p): os.remove(p)
shutil.rmtree(os.path.join(RAIZ, "Resources/SomVeiculos"), ignore_errors=True)
antes = sorted(glob.glob(os.path.join(AQUI, "antes", "SonsCidade_*.cs")))[-1]
sc = os.path.join(RAIZ, "Scripts/Audio/SonsCidade.cs")
aplicado = os.path.join(AQUI, "unity/Scripts/Audio/SonsCidade.cs")
if open(sc, "rb").read() == open(aplicado, "rb").read():
    shutil.copy2(antes, sc); print("SonsCidade devolvido de", antes)
else:
    print("SonsCidade mudou depois do T13 (outro agente): tire à mão as edições marcadas T13")
