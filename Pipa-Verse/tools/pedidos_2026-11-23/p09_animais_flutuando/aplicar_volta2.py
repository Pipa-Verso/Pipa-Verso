# -*- coding: utf-8 -*-
"""P09 — 2ª volta (24/11, depois da reprovação do controle de qualidade e da queda das 15:40). Edições PONTUAIS, relendo o disco:
  ApoioNoChao.cs <- novo/ (barriga: baixar o corpo nunca põe a barriga dentro de pedra/lombada embaixo dele), só se o arquivo do
  Assets ainda for o do commit fe025aeaa (ninguém mexeu depois).
  A sola das PESSOAS medida na malha NÃO está aqui: o patch2 do P04 (MedirSolaNaMalha no PesNoChaoNpc) já faz exatamente isso —
  a versão do P09 (ChaoMundo.SolaNaMalha) foi retirada para não duplicar (17:20, ensaio P04 2+3+4 + P09).
Uso: python -I aplicar_volta2.py [--ensaio] [--copia DIR]   (gravar no Assets exige tools/.trava_unity + tools/.trava_codigo e Unity fora do Play)
"""
import os, sys, hashlib, shutil, subprocess

RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
REPO = r"D:/Pipa Verse/Pipa-Verse"
AQUI = os.path.dirname(os.path.abspath(__file__))
COMMIT = "fe025aeaa"
MARCA = "24/11/2026 (P09, 2ª volta)"

def L(s): return s.replace("\r\n", "\n")
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None

def main():
    ensaio = "--ensaio" in sys.argv; destino = arg("--copia") or RAIZ; fonte = arg("--fonte") or RAIZ
    if destino == RAIZ and not ensaio:
        t = os.path.join(REPO, "tools")
        if not (os.path.isdir(os.path.join(t, ".trava_unity")) and os.path.isdir(os.path.join(t, ".trava_codigo"))):
            print("FALHA: gravar no Assets exige tools/.trava_unity e tools/.trava_codigo"); return 1
    saida = {}
    # 1 e 2: arquivos inteiros do P09, só se o Assets ainda é o do commit
    for rel in ("Mundo/ApoioNoChao.cs",):
        atual = open(os.path.join(fonte, rel), "rb").read()
        noCommit = subprocess.run(["git", "-C", REPO, "show", f"{COMMIT}:PipaVerse-Unity63/Assets/PipaVerse/Scripts/{rel}"], capture_output=True).stdout
        novo = open(os.path.join(AQUI, "novo/Scripts", rel), "rb").read()
        if MARCA.encode("utf-8") in atual: print("já aplicado:", rel); continue
        if L(atual.decode("utf-8-sig")) != L(noCommit.decode("utf-8-sig")):
            print(f"FALHA: {rel} mudou desde o commit {COMMIT} (alguém mexeu) — conferir à mão"); return 1
        saida[rel] = novo
    print("conferido:", ", ".join(saida) or "(nada a fazer)")
    if ensaio: return 0
    for rel, dados in saida.items():
        d = os.path.join(destino, rel); os.makedirs(os.path.dirname(d), exist_ok=True)
        if destino == RAIZ:
            ant = os.path.join(AQUI, "volta2", "antes", os.path.basename(rel))
            if not os.path.exists(ant): shutil.copyfile(os.path.join(RAIZ, rel), ant)
        open(d, "wb").write(dados)
        print("gravado", d, md5(dados))
    return 0

if __name__ == "__main__": sys.exit(main())
