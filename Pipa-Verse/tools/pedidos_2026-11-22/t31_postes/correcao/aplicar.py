# -*- coding: utf-8 -*-
"""T31 (23/11/2026) — semáforos invisíveis na build (sombra e colisão, sem o poste).

CAUSA: na cópia otimizada (D:/Pipa Verse/PipaVerse-Web), o passo "Pipa Verse/Web/2c Texturas dos glb" (WebOtimizar.GlbCompr,
28/10 08:54) copiou os 5 materiais do Semaforo.glb para Assets/WebGerado/MatGlb com o shader do pipeline ANTIGO
(glTFast Built-In "glTFPbrMetallicRoughness.shader", guid 99fa998b…). O jogo é URP: o URP não desenha o passo de cor desse
shader (ForwardBase), mas desenha o passo ShadowCaster -> o semáforo some e fica só a sombra; a caixa de colisão continua.
Os outros 64 materiais da MatGlb usam o Shader Graph URP do glTFast (b9d29dfa…/c18c97ae…) e aparecem.

CORREÇÃO (pontual, só estes 5 arquivos): reescreve cada material com o Shader Graph URP do glTFast
(glTF-pbrMetallicRoughness.shadergraph, o mesmo das outras cópias que aparecem), mantendo nome, cor, metal, rugosidade e
emissão de cada um. Não mexe no prefab, na cena, nem em Assets do projeto principal.

Uso:  python aplicar.py --conferir   (só mede: diz o shader de cada material e se o prefab usa)
      python aplicar.py              (aplica; guarda cópia datada em correcao/antes_AAAA-MM-DD_HHMMSS/)
      python aplicar.py --desfazer   (devolve a última cópia datada, byte a byte)
Depois de aplicar é preciso reimportar/rebuildar a cópia Web (build SÓ com ordem do Eduardo).
"""
import os, re, sys, glob, shutil, datetime, hashlib

WEB = os.environ.get("T31_WEB", r"D:/Pipa Verse/PipaVerse-Web")   # T31_WEB = cópia de teste
MATGLB = WEB + "/Assets/WebGerado/MatGlb"
PREFAB = WEB + "/Assets/PipaVerse/Resources/Trafego/Semaforo.prefab"
AQUI = os.path.dirname(os.path.abspath(__file__))
GLB = "2740fecaa779ace419d985c95546644c"           # Semaforo.glb
NOMES = ["Sem_Aco_galvanizado", "Sem_Caixa_preta", "Sem_Lente_amarela", "Sem_Lente_verde", "Sem_Lente_vermelha"]
BUILTIN = "99fa998bbbed3408aafa652b466d261d"        # glTFast Runtime/Shader/Built-In/glTFPbrMetallicRoughness.shader
URP_SG = "{fileID: -6465566751694194690, guid: b9d29dfa1474148e792ac720cbd45122, type: 3}"  # glTF-pbrMetallicRoughness.shadergraph
MODELO = MATGLB + "/159667d096c3a074f8557908d02d0930_Cromo_Pipa.mat"   # cópia URP sem textura que aparece (molde)


def arq(n): return f"{MATGLB}/{GLB}_{n}.mat"
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()


def shader(p):
    m = re.search(r"m_Shader: \{fileID: (-?\d+), guid: (\w+)", open(p, encoding="utf-8").read())
    return (m.group(1), m.group(2)) if m else None


def conferir():
    pf = open(PREFAB, encoding="utf-8").read()
    ruins = 0
    for n in NOMES:
        p = arq(n); g = open(p + ".meta", encoding="utf-8").read().split("guid: ")[1].split()[0]
        fid, sg = shader(p)
        tipo = "BUILT-IN (URP NÃO DESENHA A COR, SÓ A SOMBRA)" if sg == BUILTIN else ("URP Shader Graph" if sg.startswith("b9d29dfa") else sg)
        if sg == BUILTIN: ruins += 1
        print(f"{n:22s} shader {tipo:45s} usado no Semaforo.prefab: {'sim' if g in pf else 'não'}  md5 {md5(p)}")
    print(f"RESULTADO: {ruins} de {len(NOMES)} materiais do semáforo com shader Built-In" + (" -> DEFEITO PRESENTE" if ruins else " -> CORRIGIDO"))
    return ruins


def valor(txt, nome, padrao):
    m = re.search(r"- " + nome + r": (.*)", txt)
    return m.group(1).strip() if m else padrao


def aplicar():
    if conferir() == 0:
        print("nada a fazer"); return
    dst = os.path.join(AQUI, "antes_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M%S"))
    os.makedirs(dst)
    molde = open(MODELO, encoding="utf-8").read()
    for n in NOMES:
        p = arq(n); shutil.copy2(p, dst)
        velho = open(p, encoding="utf-8").read()
        if shader(p)[1] != BUILTIN: continue
        novo = molde.replace("159667d096c3a074f8557908d02d0930_Cromo_Pipa", f"{GLB}_{n}")
        for prop, pad in (("baseColorFactor", None), ("emissiveFactor", None), ("metallicFactor", None), ("roughnessFactor", None)):
            v = valor(velho, prop, pad)
            if v is not None: novo = re.sub(r"(- " + prop + r": ).*", lambda m: m.group(1) + v, novo, count=1)
        assert URP_SG in novo
        open(p, "w", encoding="utf-8", newline="\n").write(novo)
        print(f"{n}: Built-In -> URP Shader Graph (cor {valor(novo,'baseColorFactor','?')}, emissão {valor(novo,'emissiveFactor','?')})")
    open(os.path.join(dst, "LEIA.txt"), "w", encoding="utf-8").write("Cópia de antes do aplicar.py (T31). Desfazer: python aplicar.py --desfazer\n")
    print("cópia de antes em", dst); conferir()


def desfazer():
    copias = sorted(glob.glob(os.path.join(AQUI, "antes_*")))
    if not copias: print("sem cópia de antes"); return
    src = copias[-1]
    for n in NOMES:
        shutil.copy2(os.path.join(src, f"{GLB}_{n}.mat"), arq(n))
        assert md5(arq(n)) == md5(os.path.join(src, f"{GLB}_{n}.mat"))
    print("devolvido de", src); conferir()


if __name__ == "__main__":
    a = sys.argv[1:]
    if "--conferir" in a: conferir()
    elif "--desfazer" in a: desfazer()
    else: aplicar()
