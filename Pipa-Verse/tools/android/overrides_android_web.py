"""Leva para a cópia Android as configurações de textura Android que já estavam otimizadas no PipaVerse-Web.

O APK de 2,81 GiB (15/12) saiu do PipaVerse-Web, onde 3156 texturas têm bloco Android (tamanho máximo + ASTC).
O projeto principal não tem esses blocos, e o pacote Android levava roupas, pipas e cidade em 2048 px.
Só o bloco "buildTarget: Android" do .meta muda (Windows não é tocado), e só quando o GUID é o mesmo.
O ConteudoAndroid não confere o hash dos .meta (a primeira importação pode reescrevê-los).

Uso:
  python tools/android/overrides_android_web.py extrair <PipaVerse-Web> <saida.json>
  python tools/android/overrides_android_web.py aplicar <saida.json> <copia/PVAndroid> [leve|equilibrado]
"""
import json
import os
import re
import sys

BLOCO = re.compile(r"  - serializedVersion: \d+\n    buildTarget: Android\n(?:    .*\n)+?(?=  - serializedVersion|  \S)")
GUID = re.compile(r"^guid: ([0-9a-f]{32})", re.M)


def extrair(web, saida):
    dados = {}
    for base, dirs, files in os.walk(os.path.join(web, "Assets")):
        for f in files:
            if not f.endswith(".meta"):
                continue
            p = os.path.join(base, f)
            t = open(p, encoding="utf-8", errors="ignore").read()
            if "TextureImporter:" not in t or "buildTarget: Android" not in t:
                continue
            b = BLOCO.search(t)
            if not b or "    overridden: 1\n" not in b.group(0):
                continue
            rel = os.path.relpath(p, web).replace("\\", "/")
            dados[rel] = {"guid": GUID.search(t).group(1), "bloco": b.group(0)}
    json.dump(dados, open(saida, "w", encoding="utf-8"), ensure_ascii=False)
    print("blocos Android extraídos:", len(dados))


def leve(bloco):
    """Perfil leve: texturas de 1024 px ou mais em ASTC 6x6 (50) passam a ASTC 8x8 (51), como a cidade no perfil leve.
    Ícones/UI (< 1024) e ASTC 4x4 (48, normais e UI fina) ficam como estão."""
    m = re.search(r"    maxTextureSize: (\d+)\n", bloco)
    if m and int(m.group(1)) >= 1024:
        bloco = bloco.replace("    textureFormat: 50\n", "    textureFormat: 51\n")
    return bloco


def aplicar(entrada, copia, perfil="equilibrado"):
    dados = json.load(open(entrada, encoding="utf-8"))
    if perfil == "leve":
        for d in dados.values():
            d["bloco"] = leve(d["bloco"])
    trocados = inseridos = iguais = faltam = guid_dif = 0
    for rel, d in dados.items():
        p = os.path.join(copia, rel)
        if not os.path.exists(p):
            faltam += 1
            continue
        raw = open(p, "rb").read()
        crlf = b"\r\n" in raw
        t = raw.decode("utf-8").replace("\r\n", "\n")
        g = GUID.search(t)
        if not g or g.group(1) != d["guid"] or "TextureImporter:" not in t:
            guid_dif += 1
            continue
        b = BLOCO.search(t)
        if b:
            if b.group(0) == d["bloco"]:
                iguais += 1
                continue
            novo = t[:b.start()] + d["bloco"] + t[b.end():]
            trocados += 1
        else:
            i = t.find("\n  spriteSheet:")
            if i < 0 or "  platformSettings:\n" not in t:
                guid_dif += 1
                continue
            novo = t[:i + 1] + d["bloco"] + t[i + 1:]
            inseridos += 1
        if crlf:
            novo = novo.replace("\n", "\r\n")
        open(p, "wb").write(novo.encode("utf-8"))
    print(f"trocados={trocados} inseridos={inseridos} já iguais={iguais} sem arquivo={faltam} guid/importador diferente={guid_dif}")


if __name__ == "__main__":
    {"extrair": extrair, "aplicar": aplicar}[sys.argv[1]](*sys.argv[2:])
