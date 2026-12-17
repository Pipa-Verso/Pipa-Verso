# Item 05 (lote 01/12/2026) — conferência de regressão do QUARTO ÚNICO, só por leitura de arquivos (sem Unity).
# Rodar antes de toda build (e depois de sincronizar a cópia PipaVerse-Web). Sai com código 1 se o quarto do adulto voltou.
# Uso: python conferir_quarto_unico.py
import os, sys
RAIZES = [r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63", r"D:\Pipa Verse\PipaVerse-Web"]
falhas = []
for raiz in RAIZES:
    a = os.path.join(raiz, "Assets", "PipaVerse")
    if not os.path.isdir(a): continue
    for rel in (r"Cenario\Prologo\Quarto_Adulto.glb", r"Cenario\Prologo\Comprimido\Quarto_Adulto",
                r"Texturas\Prologo\PC_Tela_Menu_cor.png", r"Texturas\Prologo\PC_Tela_Menu_emissiva.png"):
        if os.path.exists(os.path.join(a, rel)): falhas.append(f"{raiz}: existe {rel}")
    cena = os.path.join(a, "Cenas", "Quarto.unity")
    if os.path.exists(cena):
        t = open(cena, encoding="utf-8", errors="ignore").read()
        if "m_Name: Interior_prologo_adulto" in t: falhas.append(f"{raiz}: Quarto.unity ainda tem Interior_prologo_adulto")
        if "m_Name: Interior_prologo_crianca" not in t: falhas.append(f"{raiz}: Quarto.unity sem Interior_prologo_crianca")
        for peca in ("m_Name: Caixa_Fundo", "m_Name: Foto_Equipe", "m_Name: Carretel_v3"):
            if peca not in t: falhas.append(f"{raiz}: Quarto.unity sem {peca[8:]}")
    js = os.path.join(a, "Scripts", "JogoPrologo.cs")
    if os.path.exists(js):
        t = open(js, encoding="utf-8-sig", errors="ignore").read()
        if 'EntrarSalaPrologo("prologo_adulto")' in t or 'Find("Interior_prologo_adulto") : null' in t: falhas.append(f"{raiz}: JogoPrologo.cs ainda entra na sala do adulto")
        if t.count('EntrarSalaPrologo("') != 1: falhas.append(f"{raiz}: JogoPrologo.cs troca de sala (EntrarSalaPrologo chamado {t.count('EntrarSalaPrologo(\"')} vezes; tem que ser 1)")
print("QUARTO ÚNICO: OK" if not falhas else "QUARTO ÚNICO: FALHA\n- " + "\n- ".join(falhas))
sys.exit(1 if falhas else 0)
