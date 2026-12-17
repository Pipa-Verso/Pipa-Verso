# 26/11/2026 (ANDAR_NPCS, ordem do coordenador 06:30): chave estática Personagem.NaturalCorrerMedida para a velocidade natural do clipe "correr".
#   0 (padrão deste aplicador) = DESLIGADA: o jogo fica exatamente como está (NaturalGenies["correr"] = 2,12 × escala, Personagem.cs:115).
#   > 0 = jogador e NPC usam esse valor × escala no ritmo do correr (Personagem.VelocidadeNatural -> Jogador.cs:770–771 e os caminhos dos NPCs);
#   o teto do ritmo (2,2) não muda. O Play mede o valor (ue/rs/jbp_censo.cs), grava na chave em tempo de execução (ue/rs/jbp_natural.cs) e mede de novo.
#   ATENÇÃO: valor > 0 muda a cadência da corrida do JOGADOR, aprovada pelo dono — só fica com antes × agora no log.
# Aplica e desfaz SÓ os dois trechos próprios, sem tocar em fim de linha. Cópia datada em ../../antes/. Só com a trava do Unity e o editor FECHADO.
# Uso: python -I aplicar_natural_correr.py | --valor <N> (troca só o número, com o patch já aplicado) | --desfazer | --conferir     (JBN_S = outra pasta Scripts)
import os, re, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
ARQ = os.path.join(S, "Personagem.cs"); BOM = bytes([0xEF, 0xBB, 0xBF])
raw = open(ARQ, "rb").read(); s = raw.decode("utf-8-sig")
ASS = "        public float? VelocidadeNatural(string nome)"
RES = "            var real = Resolver(nome);"
DECL = "        public static float NaturalCorrerMedida = %sf;   /* 26/11 ANDAR_NPCS: velocidade natural MEDIDA do clipe correr (m/s na escala 1); 0 = desligada (vale NaturalGenies) */"
USO = '            if (real == "correr" && NaturalCorrerMedida > 0.05f) return NaturalCorrerMedida * (animator != null ? animator.transform.lossyScale.y : 1f);   /* 26/11 ANDAR_NPCS: chave NaturalCorrerMedida (jogador e NPC pelo mesmo caminho) */'
RX_DECL = re.compile(re.escape(DECL % "@@").replace("@@", r"([0-9.]+)") + r"\r?\n")
RX_USO = re.compile(re.escape(USO) + r"\r?\n")
m = RX_DECL.search(s); aplicado = m is not None
if "--conferir" in sys.argv: print(f"APLICADO ({m.group(1)})" if aplicado else "NÃO APLICADO"); sys.exit(0)
if "--valor" in sys.argv:
    if not aplicado: print("PARO: o patch não está aplicado"); sys.exit(3)
    v = sys.argv[sys.argv.index("--valor") + 1]
    if not re.fullmatch(r"[0-9]\.[0-9]{1,3}", v): print("PARO: valor inválido"); sys.exit(3)
    novo = s[:m.start(1)] + v + s[m.end(1):]; msg = f"VALOR: NaturalCorrerMedida = {v} (era {m.group(1)})"
elif "--desfazer" in sys.argv:
    if not aplicado: print("nada a desfazer (NaturalCorrerMedida não está no Personagem.cs)"); sys.exit(0)
    if len(RX_DECL.findall(s)) != 1 or len(RX_USO.findall(s)) != 1: print("PARO sem gravar nada: os trechos não aparecem 1× cada"); sys.exit(3)
    novo = RX_USO.sub("", RX_DECL.sub("", s)); msg = "DESFEITO: 2 trechos em Personagem.cs (NaturalCorrerMedida)"
else:
    if aplicado: print(f"já aplicado ({m.group(1)}) — nada feito"); sys.exit(0)
    if s.count(ASS) != 1: print(f"PARO sem gravar nada: a assinatura de VelocidadeNatural aparece {s.count(ASS)}×"); sys.exit(3)
    i = s.index(ASS); j = s.find(RES, i)
    if j < 0 or j - i > 200: print("PARO sem gravar nada: não achei 'var real = Resolver(nome);' logo depois da assinatura"); sys.exit(3)
    fim = j + len(RES); nl = "\r\n" if s[fim:fim + 2] == "\r\n" else "\n"
    novo = s[:i] + (DECL % "0") + nl + s[i:fim] + nl + USO + s[fim:]
    # o USO entrou DEPOIS da linha do Resolver: a quebra original fica depois dele
    os.makedirs(ANTES, exist_ok=True); shutil.copyfile(ARQ, os.path.join(ANTES, "Personagem_2026-11-26_antes_natural_correr_medida.cs")); msg = "APLICADO: 2 trechos em Personagem.cs (NaturalCorrerMedida = 0, desligada)"
open(ARQ, "wb").write((BOM if raw.startswith(BOM) else b"") + novo.encode("utf-8")); print(msg)
