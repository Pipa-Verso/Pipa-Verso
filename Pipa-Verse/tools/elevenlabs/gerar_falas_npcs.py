"""Gera no ElevenLabs as falas dos moradores (15/10/2026).

Lê as falas de PipaVerse_Falas_NPCs_Gravacao.html (nome do arquivo + texto + tipo de voz de cada morador), escolhe uma voz
padrão por morador (vozes_npcs.json guarda a escolha para reusar com outra chave) e salva falas/NN_categoria_i.mp3.
Pula o que já existe; para quando os créditos acabam e grava faltam.json.
"""
import html, json, os, re, sys, time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import el

AQUI = el.AQUI
DOC = os.path.join(AQUI, "..", "..", "PipaVerse_Falas_NPCs_Gravacao.html")
SAIDA = os.path.join(AQUI, "falas")
VOZES = os.path.join(AQUI, "vozes_npcs.json")
MODELO = "eleven_v4_turbo"

# vozes padrão do ElevenLabs (as únicas que a conta grátis usa pela API)
V = {"Chris": "iP95p4xoKVk53GoZ742B", "Roger": "CwhRBWXzGAHq8TQ4Fs17", "Callum": "N2lVS1w4EtoT3dr4eOWO", "Eric": "cjVigY5qzO86Huf0OWal",
     "Brian": "nPczCjzI2devNBz1zQrb", "Adam": "pNInz6obpgDQGcFmaJgB", "Daniel": "onwK4e9ZLuTAKqWW03F9", "George": "JBFqnCBsd6RMkjVDRZzb",
     "Harry": "SOYHLrjzK2X1ezoPC6cr", "Will": "bIHbv24MWmeRgasZH58o", "Charlie": "IKne3meq5aSn9XLyUdCD", "Liam": "TX3LPaxmHKxFdv7VOQHJ",
     "Bill": "pqHfZKP75CvOlQylNhV4", "Matilda": "XrExE9yKIg1WjnnlVkGX", "Bella": "hpp4J3VqNfWAUOO0d1Us", "Sarah": "EXAVITQu4vr4xnSDxMaL",
     "Alice": "Xb7hH8MSUJpSbSDYk0k2", "Lily": "pFZP5JQG7iQjIQuC4Bku", "Laura": "FGY2WhTYpPnrIDTdsKH5", "Jessica": "cgSgspJ2msm6clMCkdW9"}
RODIZIO = {
    "homem": ["Roger", "Eric", "Brian", "Adam", "Chris", "Callum", "Daniel", "George", "Harry", "Will", "Charlie"],
    "idoso": ["Bill"],
    "mulher": ["Bella", "Sarah", "Alice", "Lily", "Laura", "Matilda"],
    "idosa": ["Lily", "Alice", "Bella", "Matilda"],
    "menino": ["Will", "Charlie", "Liam", "Harry"],
    "menina": ["Laura", "Sarah", "Jessica"],
}
# aprovadas pelo Eduardo na amostra de 15/10
FIXAS = {"01": "Chris", "04": "Matilda", "05": "Bill", "13": "Callum", "19": "Jessica", "49": "Liam"}
# no jogo, voz de criança = esta voz afinada mais aguda (AudioSource.pitch)
TOM = {"menino": 1.18, "menina": 1.15}


def ler_doc():
    s = open(DOC, encoding="utf-8").read()
    npcs = []
    for m in re.finditer(r'<section class="npc" id="npc(\d+)".*?</section>', s, re.S):
        b = m.group(0)
        nome = html.unescape(re.search(r'</span> (.*?)</h2>', b).group(1))
        tipo = html.unescape(re.search(r'voz: (.*?)<', b).group(1)).split()[0]
        falas = [(a, html.unescape(t)) for a, t in re.findall(r'class="arquivo">(.*?)</span><span class="texto">(.*?)</span>', b)]
        npcs.append({"num": m.group(1), "nome": nome, "tipo": tipo, "falas": falas})
    return npcs


def escolher_vozes(npcs):
    vozes = json.load(open(VOZES, encoding="utf-8")) if os.path.exists(VOZES) else {}
    cont = {k: 0 for k in RODIZIO}
    for n in npcs:
        if n["num"] in vozes: continue
        nome_voz = FIXAS.get(n["num"])
        if nome_voz is None:
            r = RODIZIO[n["tipo"]]
            nome_voz = r[cont[n["tipo"]] % len(r)]
            cont[n["tipo"]] += 1
        vozes[n["num"]] = {"morador": n["nome"], "tipo": n["tipo"], "voz": nome_voz, "voice_id": V[nome_voz],
                           "modelo": MODELO, "tom_no_jogo": TOM.get(n["tipo"], 1.0)}
    json.dump(vozes, open(VOZES, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    return vozes


def main():
    os.makedirs(SAIDA, exist_ok=True)
    npcs = ler_doc()
    vozes = escolher_vozes(npcs)
    feitas, faltam, parou = 0, [], None
    for n in npcs:
        v = vozes[n["num"]]
        for arq, texto in n["falas"]:
            destino = os.path.join(SAIDA, arq + ".mp3")
            if os.path.exists(destino): continue
            if parou:
                faltam.append({"arquivo": arq, "morador": n["nome"], "texto": texto}); continue
            for tentativa in range(3):
                ok, erro = el.falar(v["voice_id"], texto, MODELO, destino)
                if ok: break
                det = json.dumps(erro, ensure_ascii=False)
                if any(x in det for x in ("quota_exceeded", "credits", "payment_required", "limit")):
                    parou = det; break
                print("erro", arq, det[:200], flush=True); time.sleep(3)
            if ok:
                feitas += 1
                if feitas % 25 == 0: print(feitas, "feitas", arq, el.creditos(), flush=True)
            else:
                if not parou: parou = "erro"
                faltam.append({"arquivo": arq, "morador": n["nome"], "texto": texto})
    json.dump(faltam, open(os.path.join(AQUI, "faltam.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("FIM feitas", feitas, "faltam", len(faltam), "créditos", el.creditos(), "parou:", (parou or "")[:300], flush=True)


if __name__ == "__main__":
    main()
