# T6 (12/12/2026) — 15 pipas novas no padrão do lote 2, SEM gerar geometria (lei 08/12):
#  - malha = o .bin de uma pipa do lote 2 JÁ APROVADA, da mesma família (Britt/Charuto/GT/Lápis) e da proporção mais próxima,
#    copiado byte a byte; o .gltf é o JSON dela com: nomes novos, uri do PNG novo e "scale" no nó (X e Z com o mesmo fator, para
#    manter o ângulo da curva; Y com o seu) para a vela ficar na proporção exata do PNG, com a área plana do lote 2 (1,2996 m²).
#  - PNG = o do Eduardo, copiado byte a byte (sem redimensionar, sem mexer no alfa).
#  - catálogo: 15 entradas no fim (lote 2), preço/nome aprovados pelo coordenador (PLANO.md 2.2 e 1.1).
# Saída em novos/ (Lote2/*.gltf|.bin|.png + catalogo_novo.json) e conferencia.txt. Não toca em Assets.
# Uso: python -I gerar.py
import json, os, shutil, hashlib, sys
import numpy as np
from PIL import Image

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
LOTE2 = os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos/Lote2")
CATALOGO = os.path.join(AQUI, "antes", "catalogo.json")   # catálogo de ANTES (281): ids/nomes únicos e moldes do lote 2
ORIGEM = os.path.expanduser("~/Desktop/Pipa_Verso_40_Pipas_PNG")
SAIDA = os.path.join(AQUI, "novos_v2")   # v2 (12/12 21h): GT_02 renomeada (coordenador); novos/ = rascunho antigo, não usar
AREA = 1.2996  # área plana das velas do lote 2 (1,14 × 1,14 = 1,09 × 1,1927 = …)

# arte, nome aprovado, preço aprovado
PIPAS = [
    ("Britt_02", "Britt Monstro Roxo", 490), ("Britt_08", "Britt Olho Hipnótico", 550), ("Britt_09", "Britt Elmo Dourado", 520),
    ("Charuto_01", "Charuto Robô DJ", 530), ("Charuto_02", "Charuto Piloto Xadrez", 570), ("Charuto_06", "Charuto Garoto do Fone", 500),
    ("Charuto_07", "Charuto Motocross", 550), ("Charuto_10", "Charuto Moleque de Boné", 500),
    ("GT_02", "GT Guerreiro da Faixa Vermelha", 540), ("GT_06", "GT Sol Rei", 470), ("GT_10", "GT Rei da Quebrada", 470),
    ("Lapis_02", "Lápis Skatista", 580), ("Lapis_05", "Lápis Astronauta", 540), ("Lapis_08", "Lápis Gato Robô", 500),
    ("Lapis_10", "Lápis Armadura Vermelha", 570),
    # as 25 que entraram por decisão do Eduardo (12/12b): nomes só descritivos, sem personagem
    ("Britt_01", "Britt Espadachim de Cabelo Laranja", 510), ("Britt_03", "Britt Lutador de Cabelo Azul", 550),
    ("Britt_04", "Britt Ninja da Aura Laranja", 540), ("Britt_05", "Britt Ninja da Capa Preta", 490),
    ("Britt_06", "Britt Vilão Branco e Roxo", 510), ("Britt_07", "Britt Guerreiro de Cabelo Verde", 550),
    ("Britt_10", "Britt Espadachim Verde", 550),
    ("Charuto_03", "Charuto Lutador da Aura Azul", 570), ("Charuto_04", "Charuto Ninja da Capa Vermelha", 560),
    ("Charuto_05", "Charuto Ninja Mascarado", 500), ("Charuto_08", "Charuto Lutador do Raio Roxo", 520),
    ("Charuto_09", "Charuto Garoto do Cachecol Amarelo", 520),
    ("GT_01", "GT Espadachim de Jaqueta", 540), ("GT_03", "GT Lutador da Aura Laranja", 500),
    ("GT_04", "GT Ninja em Oração", 470), ("GT_05", "GT Lutador Mascarado Verde-Água", 530),
    ("GT_07", "GT Garoto Lutador Dourado", 540), ("GT_08", "GT Espadachim Xadrez", 470),
    ("GT_09", "GT Herói da Luva Vermelha", 470),
    ("Lapis_01", "Lápis Palhaço Roxo", 580), ("Lapis_03", "Lápis Lutador da Esfera Azul", 580),
    ("Lapis_04", "Lápis Ninja da Esfera Azul", 580), ("Lapis_06", "Lápis Lutador de Braços Cruzados", 580),
    ("Lapis_07", "Lápis Pirata Sorridente", 580), ("Lapis_09", "Lápis Corredor Azul", 500),
]
FAMILIA = {"Britt": "britt", "Charuto": "charuto", "GT": "gt ", "Lapis": "lápis"}
PALETA = {'#D81E19': (216, 30, 25), '#F27219': (242, 114, 25), '#F2C319': (242, 195, 25), '#2E9E44': (46, 158, 68), '#19B5C9': (25, 181, 201),
          '#1F5FD6': (31, 95, 214), '#7B2FBF': (123, 47, 191), '#E0409A': (224, 64, 154), '#F27A5E': (242, 122, 94), '#1A1A1A': (26, 26, 26),
          '#F2F2F2': (242, 242, 242)}
DESC_PAPEL = "Papel de seda e varetas de bambu, linha na borda e aba colada por trás. Não é impermeável."


def sha(p):
    return hashlib.sha256(open(p, "rb").read()).hexdigest()


def malha(gltf_path):
    g = json.load(open(gltf_path, encoding="utf-8"))
    b = open(gltf_path[:-5] + ".bin", "rb").read()
    p = g["meshes"][0]["primitives"][0]
    def acc(i, n):
        a = g["accessors"][i]; bv = g["bufferViews"][a["bufferView"]]
        return np.frombuffer(b, np.float32, a["count"] * n, bv.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, n)
    return g, acc(p["attributes"]["POSITION"], 3), acc(p["attributes"]["TEXCOORD_0"], 2)


def cores(png):
    a = np.array(Image.open(png).convert("RGBA"))
    rgb = a[:, :, :3][a[:, :, 3] > 128].astype(float)[::5]
    P = np.array(list(PALETA.values()), float); K = list(PALETA.keys())
    c = np.bincount(((rgb[:, None, :] - P[None]) ** 2).sum(-1).argmin(1), minlength=len(K))
    ordem = [K[i] for i in np.argsort(c)[::-1]]
    corA = next(k for k in ordem if k not in ("#1A1A1A", "#F2F2F2"))   # a cor do desenho (sem o contorno preto/branco)
    corB = next(k for k in ordem if k != corA)
    return corA, corB


def main():
    cat = json.load(open(CATALOGO, encoding="utf-8"))
    l2 = [p for p in cat["pipas"] if p.get("lote") == 2]
    ids = {p["id"] for p in cat["pipas"]}; nomes = {p["nome"].lower() for p in cat["pipas"]}
    os.makedirs(os.path.join(SAIDA, "Lote2"), exist_ok=True)
    novos, log = [], []
    for arte, nome, preco in PIPAS:
        fam = arte.split("_")[0]
        png_orig = os.path.join(ORIGEM, fam, arte + ".png")
        w, h = Image.open(png_orig).size
        asp = w / h
        # molde: mesma família, proporção (largura/altura plana do catálogo = a do PNG dele) mais próxima
        cands = [p for p in l2 if p["nome"].lower().startswith(FAMILIA[fam].strip()) and (fam != "GT" or p["nome"].startswith("GT "))]
        molde = min(cands, key=lambda p: abs(np.log((p["largura"] / p["altura"]) / asp)))
        mg = os.path.join(LOTE2, os.path.basename(molde["modelo"]) + ".gltf")
        g, P, U = malha(mg)
        W, H = (AREA * asp) ** 0.5, (AREA / asp) ** 0.5
        kx, ky = W / molde["largura"], H / molde["altura"]
        nn = arte.split("_")[1]
        base = f"Pipa {nome}-P40_{nn}"
        # PNG e .bin: cópias byte a byte
        shutil.copyfile(png_orig, os.path.join(SAIDA, "Lote2", base + ".png"))
        shutil.copyfile(mg[:-5] + ".bin", os.path.join(SAIDA, "Lote2", base + ".bin"))
        # .gltf: só nomes, uris e a escala do nó
        # 12/12 22h58 (medido no voo): com 1 nó só, o glTFast põe a malha e a escala no objeto RAIZ do prefab, e o
        # PipasModelos.Construir sobrescreve a escala da raiz (mod.localScale = s): a proporção se perdia (Britt saía quadrada).
        # Por isso a escala vai num nó FILHO ("_vela", com a mesma malha 0); a raiz fica sem escala e recebe a do jogo.
        vela = dict(g["nodes"][0]); vela["name"] = base + "_vela"
        vela["scale"] = [round(kx, 6), round(ky, 6), round(kx, 6)]
        for k in ("translation", "rotation"):
            vela.pop(k, None)
        raiz = {"name": base, "children": [1]}
        for k in ("translation", "rotation"):
            if k in g["nodes"][0]: raiz[k] = g["nodes"][0][k]
        g["nodes"] = [raiz, vela]
        g["scenes"][g.get("scene", 0)]["nodes"] = [0]
        g["meshes"][0]["name"] = base + ".001"
        g["materials"][0]["name"] = base
        g["images"][0]["name"] = base
        from urllib.parse import quote
        g["images"][0]["uri"] = quote(base + ".png")
        g["buffers"][0]["uri"] = quote(base + ".bin")
        json.dump(g, open(os.path.join(SAIDA, "Lote2", base + ".gltf"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        # conferência: proporção projetada da malha escalada (com a curva) e plana
        Px, Py = P[:, 0] * kx, P[:, 1] * ky
        proj = (Px.max() - Px.min()) / (Py.max() - Py.min())
        proj_molde = (P[:, 0].max() - P[:, 0].min()) / (P[:, 1].max() - P[:, 1].min())
        plana = W / H
        flecha = -(P[:, 2].min()) * kx / (Px.max() - Px.min())
        corA, corB = cores(png_orig)
        idn = f"pipa_p40_{fam.lower()}_{nn}"
        assert idn not in ids and nome.lower() not in nomes, idn
        assert U.min() > -0.001 and U.max() < 1.001
        novos.append({"id": idn, "modelo": "Lote2/" + base, "nome": nome, "preco": preco, "material": "Papel", "tipoVela": "seda",
                      "descricao": DESC_PAPEL, "largura": round(W, 4), "altura": round(H, 4), "cauda": False, "corA": corA, "corB": corB,
                      "referencia": arte + ".png", "lote": 2})
        log.append(f"{arte:11s} png {w}x{h} asp={asp:.4f} | molde '{molde['nome']}' ({molde['largura']}x{molde['altura']}) "
                   f"| scale x/z={kx:.4f} y={ky:.4f} | plana {W:.4f}x{H:.4f} erro={abs(plana/asp-1)*100:.2f}% "
                   f"| projetada {proj:.4f} (molde: {proj_molde:.4f} p/ {molde['largura']/molde['altura']:.4f} = mesma razão da curva) "
                   f"| flecha/largura={flecha:.4f} | uv {U.min():.3f}..{U.max():.3f} | {corA} {corB} | png sha {sha(png_orig)[:12]}")
    json.dump(novos, open(os.path.join(SAIDA, "entradas_novas.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(os.path.join(AQUI, "conferencia.txt"), "w", encoding="utf-8").write("\n".join(log) + "\n")
    print("\n".join(log))


if __name__ == "__main__":
    main()
