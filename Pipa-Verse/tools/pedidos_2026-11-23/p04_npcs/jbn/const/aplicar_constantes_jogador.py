# 26/11/2026 (ANDAR_NPCS, ordem do coordenador 04:40): o NPC passa a usar as CONSTANTES DO JOGADOR no andar e no correr.
#   (1) Personagem.cs (VelocidadeNatural): andar_jogador no NPC = Jogador.VEL_CLIPE_ANDAR_NOVO (2,6) × escala do corpo — sai o número próprio
#       (NaturalAndarNovoNpc 2,712 / 2,292 deixa de ser lido; o campo fica declarado, sem uso, para não quebrar quem o cita);
#   (2) Personagem.cs: correr no NPC = NaturalGenies["correr"] (2,12, o que o jogador usa de fato) × escala — sai o NaturalCorrerNpc 2,29 (idem);
#   (3) teto do ritmo = PersonagemMovel.RITMO_CORRER_MAX (2,2, o do Jogador.cs:771) em Morador.cs:341 (era 1,8), Mundo/NavegacaoNpc.cs:346 (era 1,6)
#       e Demo/PersonagemMovel.cs:148 (era 1,8).
#   NÃO copiado do jogador, com o motivo no comentário do código: a ESCALA fica (o corpo do NPC mede 0,83–1,03 do jogador e a passada escala junto)
#   e o PISO do ritmo fica 0,08 (com o 0,6 do jogador quem anda a 0,45 m/s teria o pé a 1,3 m/s). O clipe "andar" antigo não volta (perna fora da lei).
# Aplica e desfaz SÓ as próprias linhas (lê o arquivo como está agora; o que outro agente gravou fica). Cópia datada em ../../antes/.
# Só com a trava do Unity e o editor FECHADO.   Uso: python -I aplicar_constantes_jogador.py | --desfazer | --conferir     (JBN_S = outra pasta Scripts, para ensaio)
import os, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
BOM, CRLF, LF = bytes([0xEF, 0xBB, 0xBF]), chr(13) + chr(10), chr(10)
ESC = "(animator != null ? animator.transform.lossyScale.y : 1f);"
MARCA = "/* 26/11 ANDAR_NPCS: constante do jogador"
PISO = "O piso FICA 0,08 (com o 0,6 do jogador quem anda a 0,45 m/s teria o pé a 1,3 m/s)"
TROCAS = [   # (arquivo, texto de antes, texto de depois) — cada um aparece UMA vez no arquivo
    ("Personagem.cs",
     "if (npcGenies && real == ANDAR_NOVO_NPC && NaturalAndarNovoNpc > 0.05f) return NaturalAndarNovoNpc * " + ESC,
     "if (npcGenies && real == ANDAR_NOVO_NPC) return Jogador.VEL_CLIPE_ANDAR_NOVO * " + ESC + "   " + MARCA
     + " (2,6), sem número próprio. A ESCALA fica: o corpo do NPC mede 0,83–1,03 do jogador e a passada escala junto (sem ela o pé andaria 3–20 % errado) */"),
    ("Personagem.cs",
     'if (npcGenies && real == "correr" && NaturalCorrerNpc > 0.05f) return NaturalCorrerNpc * ' + ESC,
     'if (npcGenies && real == "correr") return NaturalGenies["correr"] * ' + ESC + "   " + MARCA + " (2,12, a que o jogador usa de fato) × escala, sem número próprio */"),
    ("Morador.cs",
     "PipaVerse.Demo.PersonagemMovel.RITMO_MIN, 1.8f));",
     "PipaVerse.Demo.PersonagemMovel.RITMO_MIN, PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MAX));   /* 26/11 ANDAR_NPCS: teto do jogador (2,2; era 1,8). " + PISO + " */"),
    ("Mundo/NavegacaoNpc.cs",
     "PipaVerse.Demo.PersonagemMovel.RITMO_MIN, 1.6f));",
     "PipaVerse.Demo.PersonagemMovel.RITMO_MIN, PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MAX));   /* 26/11 ANDAR_NPCS: teto do jogador (2,2; era 1,6). " + PISO + " */"),
    ("Demo/PersonagemMovel.cs",
     "(personagem.VelocidadeNatural(a) ?? 1.5f), RITMO_MIN, 1.8f)",
     "(personagem.VelocidadeNatural(a) ?? 1.5f), RITMO_MIN, RITMO_CORRER_MAX /* 26/11 ANDAR_NPCS: teto do jogador (2,2; era 1,8); o piso fica 0,08 */)"),
]


def ler(p):
    raw = open(p, "rb").read(); return raw.decode("utf-8-sig"), raw.startswith(BOM), False   # fim de linha NÃO é tocado: todo trecho trocado cabe numa linha


def gravar(p, s, bom, crlf):
    open(p, "wb").write((BOM if bom else b"") + s.encode("utf-8"))


def main():
    desfazer = "--desfazer" in sys.argv
    arqs = {}
    for rel, _, _ in TROCAS:
        if rel not in arqs: arqs[rel] = ler(os.path.join(S, rel))
    novo = {rel: v[0] for rel, v in arqs.items()}
    aplicado = "return Jogador.VEL_CLIPE_ANDAR_NOVO * " + ESC in novo["Personagem.cs"]
    if "--conferir" in sys.argv: print("APLICADO" if aplicado else "NÃO APLICADO"); return 0
    if desfazer and not aplicado: print("nada a desfazer (as constantes do jogador não estão no Personagem.cs)"); return 0
    if not desfazer and aplicado: print("já aplicado — nada feito"); return 0
    for rel, a, b in TROCAS:   # tudo conferido ANTES de gravar qualquer arquivo
        de, para = (b, a) if desfazer else (a, b)
        n = novo[rel].count(de)
        if n != 1: print(f"PARO sem gravar nada: em {rel} o trecho aparece {n}× (esperado 1): {de[:90]!r}"); return 3
        novo[rel] = novo[rel].replace(de, para)
    if not desfazer:
        os.makedirs(ANTES, exist_ok=True)
        for rel in arqs: shutil.copyfile(os.path.join(S, rel), os.path.join(ANTES, os.path.basename(rel)[:-3] + "_2026-11-26_antes_constantes_jogador.cs"))
    for rel, (_, bom, crlf) in arqs.items(): gravar(os.path.join(S, rel), novo[rel], bom, crlf)
    print(("DESFEITO" if desfazer else "APLICADO") + f": {len(TROCAS)} trechos em {len(arqs)} arquivos ({', '.join(arqs)})"); return 0


sys.exit(main())
