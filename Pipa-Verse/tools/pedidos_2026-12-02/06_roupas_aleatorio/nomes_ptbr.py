# 02/12/2026 item 06 (coordenador): traduz para pt-BR o NOME de exibição das peças do catálogo do avatar que estavam em inglês.
# Elas só apareceram na loja porque o item 06 pôs à venda as 91 peças do espelho. Muda SÓ a linha "nome:" (id, preço, categoria iguais).
# Uso: python nomes_ptbr.py aplicar | conferir
import sys, re, shutil, os
A = os.path.dirname(os.path.abspath(__file__))
CAT = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset"
NOMES = {
 "retro windbreaker": "Corta-vento retrô", "chill hoodie": "Moletom com capuz básico", "vibe sweater": "Suéter colorido",
 "lavender zigzag sweater": "Suéter lavanda zigue-zague", "retro track jacket": "Jaqueta de agasalho retrô", "neon vest": "Colete neon",
 "light gray polo": "Polo cinza-claro", "white crew tee": "Camiseta branca gola careca", "retro vest": "Colete retrô",
 "chill vibe shirt": "Camisa estampada", "chill crop top": "Cropped básico", "edgy corset": "Corselet preto",
 "kawaii shirt": "Camiseta fofa", "chic flare pants": "Calça flare chique", "striped lounge pants": "Calça de pijama listrada",
 "electric pants": "Calça elétrica", "comfy pants": "Calça confortável", "urban cargo pants": "Calça cargo urbana",
 "chill joggers": "Calça jogger básica", "psycho pants": "Calça psicodélica", "ripped denim pants": "Calça jeans rasgada",
 "chill cargo pants": "Calça cargo básica", "laced pants": "Calça com amarração", "yellow tech shorts": "Short esportivo amarelo",
 "chill vibes shorts": "Short estampado", "striped shorts": "Short listrado", "retro picnic shorts": "Short xadrez retrô",
 "apricot shorts": "Short damasco", "edgy shorts": "Short preto com tachas", "barbed swim shorts": "Short de praia arame farpado",
 "lace trim shorts": "Short com barra de renda", "chill shorts": "Short básico", "vibe shorts": "Short colorido",
 "starry skirt": "Saia estrelada", "chill skirt": "Saia básica", "chill puffer skirt": "Saia puffer",
 "denim mini skirt": "Minissaia jeans", "vibe skirt": "Saia colorida", "vibrant skirt": "Saia vibrante",
 "vibe kicks": "Tênis colorido", "fresh kicks": "Tênis branco", "chill slides": "Chinelo slide",
 "Black Hiking Boots": "Bota de trilha preta", "sunny boots": "Bota amarela", "fuzzy slippers": "Pantufa felpuda",
 "electric blazer": "Blazer elétrico", "chill jacket": "Jaqueta básica", "white buttoned polo": "Polo branca de botão",
 "olive plaid shirt": "Camisa xadrez verde-oliva", "beige buttoned polo": "Polo bege de botão", "green tie top": "Blusa verde de amarrar",
 "lilac crop top": "Cropped lilás", "white button down": "Camisa social branca", "vibrant top": "Blusa vibrante",
 "brown dress pants": "Calça social marrom", "blue flare jeans": "Calça jeans flare azul", "black dress pants": "Calça social preta",
 "dark blue jeans": "Calça jeans azul-escuro", "white cargo shorts": "Bermuda cargo branca", "blue denim shorts": "Short jeans azul",
 "chunky shoes": "Tênis plataforma", "black canvas sneakers": "Tênis de lona preto", "white red high-tops": "Tênis cano alto branco e vermelho",
 "black white high-tops": "Tênis cano alto preto e branco", "white blue high-tops": "Tênis cano alto branco e azul",
 "brown suede boots": "Bota de camurça marrom", "white stripe sneakers": "Tênis branco listrado", "black platform boots": "Bota plataforma preta",
 "charcoal knit sweater": "Suéter de tricô grafite", "charcoal long puffer": "Casaco puffer longo grafite", "white knit sweater": "Suéter de tricô branco",
 "black pullover hoodie": "Moletom com capuz preto", "black zipper jacket": "Jaqueta preta de zíper", "white crop hoodie": "Moletom cropped branco",
 "navy knit sweater": "Suéter de tricô marinho",
}
INGLES = re.compile(r"\b(hair|hairpiece|hairdo|wig|beanie|cap|shades|glasses|dress|helmet|earrings|headphones|hoodie|sweater|pants|kicks|sneakers|boots|chill|vibe|vibes|sleek|chic|cozy|edgy|glossy|bold|fuzzy|comfy)\b", re.I)
sys.path.insert(0, A)
from nomes_ptbr_espelho import NOMES2, SEM_NOME
TODOS = dict(NOMES); TODOS.update(NOMES2)
modo = sys.argv[1] if len(sys.argv) > 1 else "conferir"
t = open(CAT, encoding="utf-8").read()
if modo == "aplicar":
    copia = os.path.join(A, "antes", "Catalogo_antes_nomes_ptbr.asset")
    if not os.path.exists(copia): shutil.copy2(CAT, copia)
    n = 0
    for en, pt in TODOS.items():
        t, k = re.subn(r"(\n    nome: )" + re.escape(en) + r"\n", lambda m: m.group(1) + pt + "\n", t)   # UTF-8 direto (o YAML do Unity lê)
        n += k
    t, k = re.subn(r"(\n    nome: )\n(    tipo: \d+\n    categoria: Hair\n)", lambda m: m.group(1) + SEM_NOME + "\n" + m.group(2), t)
    n += k
    open(CAT, "w", encoding="utf-8", newline="\n").write(t)
    print("nomes trocados:", n)
# conferência: nenhuma peça do ESPELHO (noCatalogo=1) nem À VENDA (precoLoja > 0) com o nome antigo em inglês desta lista, sem nome, ou com nome = id
ents = re.findall(r"- id: (.*?)\n    nome: (.*?)\n(?:.*?\n)*?    noCatalogo: (\d)\n    precoLoja: (\d+)", t)
ruins = []
for i, nome, nc, pr in ents:
    if nc == "1" or int(pr) > 0:
        bruto = nome.strip().strip('"')
        if bruto in TODOS or INGLES.search(bruto) or not bruto or bruto == i or bruto == i.split("/")[-1]:
            ruins.append((i, nome))
print("peças do espelho/loja com nome em inglês / sem nome:", len(ruins))
for r in ruins[:20]: print("   ", r)
sys.exit(1 if ruins else 0)
