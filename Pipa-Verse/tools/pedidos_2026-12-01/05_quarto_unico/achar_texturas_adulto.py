# Item 05 (02/12/2026) — achar, SEM chutar pelo nome, quais texturas de TexturasGlb eram dos materiais do quarto do adulto
# (Comprimido/Quarto_Adulto/*.mat, apagados em 02/12 sem cópia). Fonte: os ARTEFATOS de importação desses materiais que
# continuam em PipaVerse-Unity63/Library/Artifacts (o Unity guarda o material importado em binário, com o guid de cada
# textura gravado como 16 bytes). Só lê. Uso: python achar_texturas_adulto.py <lista_guid_caminho.txt> <saida.json>
import os, sys, json, re, collections
LIB = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Library\Artifacts"
lista = [l.split() for l in open(sys.argv[1], encoding="utf-8") if re.match(r"^[0-9a-f]{32} ", l)]
def binario(g):   # GUID do Unity em binário: cada byte com os dois nibbles trocados
    return bytes(int(g[2 * k + 1] + g[2 * k], 16) for k in range(16))
alvos = {binario(g): g for g, *_ in lista}
alvos_dir = {g.encode(): g for g, *_ in lista}   # o artefato do material guarda o guid como texto
achou = collections.defaultdict(list)   # guid -> artefatos
nomes = {}
n = 0
for raiz, _, arqs in os.walk(LIB):
    for a in arqs:
        p = os.path.join(raiz, a)
        try:
            if os.path.getsize(p) > 256 * 1024: continue
            d = open(p, "rb").read()
        except OSError: continue
        n += 1
        if b"_compr" not in d: continue    # só materiais comprimidos (nome "<x>_compr")
        for tab in (alvos, alvos_dir):
            for bg, g in tab.items():
                if bg in d:
                    achou[g].append(p)
                    m = re.findall(rb"([A-Za-z0-9_.#\- ]{3,60}_compr)", d)
                    nomes[p] = sorted(set(x.decode("latin1") for x in m))[:5]
json.dump({"arquivos_lidos": n, "achou": achou, "nomes": nomes}, open(sys.argv[2], "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print(n, "artefatos lidos;", len(achou), "texturas citadas por algum material _compr")
