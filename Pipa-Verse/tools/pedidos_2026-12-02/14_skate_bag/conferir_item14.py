"""
02/12/2026 (item 14): conferência contra regressão do "skate na bag + roda a pé". Lê o código (não mede geometria) e REPROVA se
algum dos ganchos sumir. Uso: python -I tools/pedidos_2026-12-02/14_skate_bag/conferir_item14.py
"""
import os
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse")
S = os.path.join(RAIZ, "Scripts")
REGRAS = [
    ("Scripts/SkateCarregar.cs", "GuardarNaBag != null && GuardarNaBag(board)", "fim do pegar manda o skate do jogador para a bag"),
    ("Scripts/JogoSkate.cs", "SkateCarregar.GuardarNaBag = b => b != null && b == meuSkate", "só o skate do jogador vai para a bag"),
    ("Scripts/JogoSkate.cs", "estado.skate.onde = \"bag\"", "save marca o skate na bag"),
    ("Scripts/JogoSkate.cs", "if (SkateNaBag) { PorSkateNaRoda(); go.SetActive(false); }", "carregar o save com o skate na bag"),
    ("Scripts/JogoSkate.cs", "skate.AlternarMontar(true)", "equipar = sair da bag e subir"),
    ("Scripts/JogoManobras.cs", "if (RodaApeVisivel()) return \"ape\";", "roda a pé na MESMA barra das manobras"),
    ("Scripts/JogoManobras.cs", "EsporteTeclas.Manobras = modo != null && modo != \"ape\"", "a pé o Q falar / J K da luta continuam"),
    ("Scripts/JogoManobras.cs", "if (modo == \"ape\") { ExecutarNaRoda(id); return; }", "tecla da roda a pé equipa"),
    ("Scripts/JogoEquipamento.cs", "estado.skate.onde != \"bag\"", "skate na bag some do mapa"),
    ("Scripts/Demo/Inventario.cs", "CartaoSkateNaBag(itens);", "cartão Meu skate nos Itens da bag"),
    ("Scripts/Demo/Inventario.cs", "if (it.oferta == OfertaSkateBag) { DetalheSkateBag(it); return; }", "botão Equipar da bag"),
    ("Scripts/Demo/InventarioManobrasBag.cs", "if (modo != \"bike\" && modo != \"skate\" && modo != \"pipa\") return;", "Enter a pé abre a bag nos Itens"),
    ("Scripts/Demo/EstadoDemo.cs", "public List<string> vagasApe", "vagas da roda a pé no save"),
    ("Resources/Manobras/ape_skate.png", None, "ícone da roda a pé"),
]
falhas = 0
for arq, trecho, oque in REGRAS:
    p = os.path.join(RAIZ, arq)
    ok = os.path.exists(p) and (trecho is None or trecho in open(p, encoding="utf-8-sig").read())
    print(("OK    " if ok else "FALHA ") + f"{arq}: {oque}")
    falhas += 0 if ok else 1
print("APROVADO" if falhas == 0 else f"REPROVADO ({falhas})")
sys.exit(1 if falhas else 0)
