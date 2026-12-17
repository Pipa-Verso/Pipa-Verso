# P04_PELE_BRACO_2: aplica aplicar9 (código), aplicar10 e aplicar11 em CÓPIAS dos .cs (pasta dada), para compilar a seco
# (compila_seco.sh jogo com SUBST=<pasta>) sem tocar em Assets. Uso: python copias_editadas.py <pasta>
import sys, os, subprocess, shutil
out = sys.argv[1]; os.makedirs(out, exist_ok=True); AQ = os.path.dirname(os.path.abspath(__file__))
S = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
for f in ("Personagem.cs", "PoseCalculadaGenies.cs", "Demo/Missao.cs", "CarretelNaMao.cs", "Rival.cs", "Demo/PersonagemMovel.cs"): shutil.copy2(S + f, os.path.join(out, os.path.basename(f)))
src = open(os.path.join(AQ, "aplicar9.py"), encoding="utf-8").read().split("novos = [")[0]
g = {"__file__": os.path.join(AQ, "aplicar9.py")}; exec(src.replace('SC = AS + "Scripts/"', f'SC = {(out + "/")!r}'), g)
for f, de, para in g["EDITS"]:
    t = open(f, encoding="utf-8-sig").read().replace("\r\n", "\n"); assert t.count(de) == 1, f; open(f, "w", encoding="utf-8").write(t.replace(de, para))
shutil.copy2(os.path.join(AQ, "novo", "ClipesPipaNpc.cs"), out)
for script, alvo in (("aplicar10.py", S + "Demo/Missao.cs"), ("aplicar11.py", S + "CarretelNaMao.cs")):
    s = open(os.path.join(AQ, script), encoding="utf-8").read().replace(alvo, (out + "/" + os.path.basename(alvo)).replace("\\", "/"))
    s = s.replace("os.path.dirname(os.path.abspath(__file__))", repr(os.path.join(out, "_antes_dummy")))
    tmp = os.path.join(out, "_" + script); open(tmp, "w", encoding="utf-8").write(s)
    r = subprocess.run([sys.executable, tmp], capture_output=True, text=True, encoding="utf-8", env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    print(script, r.stdout.strip(), r.stderr.strip()[-300:]); os.remove(tmp)
r = subprocess.run([sys.executable, os.path.join(AQ, "aplicar12.py")], capture_output=True, text=True, encoding="utf-8", env=dict(os.environ, PYTHONIOENCODING="utf-8", ALVO12=out))
print("aplicar12.py", r.stdout.strip(), r.stderr.strip()[-300:])
print(sorted(x for x in os.listdir(out) if x.endswith(".cs")))
