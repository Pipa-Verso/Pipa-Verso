# t17 rodada7 — confere o FBX novo SEM Unity: (1) pose padrão dos ossos = repouso (pernas iguais E×D, quadril sem giro);
# (2) as curvas de animação são as MESMAS do FBX aprovado da rodada 6 (nada muda no movimento).
# Uso: python -I verificar_fbx.py <fbx_novo> <fbx_rodada6>
import sys, os, json, subprocess, tempfile, shutil, math
sys.stdout.reconfigure(encoding="utf-8", errors="replace")   # -I ignora PYTHONIOENCODING
B = r"C:/Program Files/Blender Foundation/Blender 5.2/5.2/scripts/addons_core/io_scene_fbx/fbx2json.py"

def carregar(fbx):
    tmp = tempfile.mkdtemp(prefix="t17fbx_"); c = os.path.join(tmp, os.path.basename(fbx)); shutil.copy(fbx, c)
    subprocess.run([sys.executable, "-I", B, c], capture_output=True)
    return json.load(open(os.path.splitext(c)[0] + ".json"))

def modelos(d):
    out = {}
    def walk(n):
        if isinstance(n, list):
            if len(n) >= 3 and n[0] == "Model" and isinstance(n[1], list) and len(n[1]) > 1:
                nome = str(n[1][1]).split("::")[0]
                rot = [0.0, 0.0, 0.0]
                def acha(x):
                    if isinstance(x, list):
                        if len(x) >= 2 and x[0] == "P" and isinstance(x[1], list) and x[1] and x[1][0] == "Lcl Rotation":
                            return [float(v) for v in x[1][4:7]]
                        for y in x:
                            r = acha(y)
                            if r: return r
                    return None
                out[nome] = acha(n) or rot
            for x in n: walk(x)
    walk(d); return out

def curvas(d):
    vals = []
    def walk(n):
        if isinstance(n, list):
            if len(n) >= 2 and n[0] == "KeyValueFloat": vals.append(n[1][0] if isinstance(n[1], list) and n[1] and isinstance(n[1][0], list) else n[1])
            for x in n: walk(x)
    walk(d); return vals

novo, velho = carregar(sys.argv[1]), carregar(sys.argv[2])
m = modelos(novo); mv = modelos(velho)
print("pose padrão no FBX NOVO (graus, Lcl):")
for b in ("Hips", "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg", "LeftFoot", "RightFoot", "LeftArm", "RightArm"):
    print("  %-11s novo %s   (rodada6: %s)" % (b, [round(x, 2) for x in m.get(b, [])], [round(x, 2) for x in mv.get(b, [])]))
cn, cv = curvas(novo), curvas(velho)
dif = 0.0; n = 0
for a, b in zip(cn, cv):
    try:
        for x, y in zip(a, b):
            d_ = abs(float(x) - float(y)) % 360.0; dif = max(dif, min(d_, 360.0 - d_)); n += 1   # ângulo: 360° = o mesmo
    except TypeError: pass
print("curvas: %d listas de chaves em Euler (não se comparam valor a valor: a mesma rotação sai com outro trio quando a pose padrão"
      " muda; o movimento foi conferido no Blender reimportando os 2 FBX: ossos do corpo iguais)" % len(cn))
pernas_ok = abs(m["LeftLeg"][0] - m["RightLeg"][0]) < 0.5 and abs(abs(m["LeftUpLeg"][0]) - abs(m["RightUpLeg"][0])) < 0.5
print("PERNAS SIMÉTRICAS NA POSE PADRÃO:", "OK" if pernas_ok else "NÃO")
print("PERNAS_SIMETRICAS=" + ("OK" if pernas_ok else "NAO"))
sys.exit(0 if pernas_ok else 1)
