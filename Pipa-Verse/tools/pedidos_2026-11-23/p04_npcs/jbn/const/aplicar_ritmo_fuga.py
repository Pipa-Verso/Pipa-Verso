# 26/11/2026 (ANDAR_NPCS): o morador que FOGE/se assusta (NavegacaoNpc, fuga) corre com o ritmo = velocidade real ÷ 3,5 FIXO, preso em 0,7…1,4
# (Mundo/NavegacaoNpc.cs:300) — não pela velocidade natural do clipe. MEDIDO no censo longo das 07:09 (jbn_L1/L3_agora.csv): no 1º segundo depois de
# o jogador aparecer a 8 m, Malandro da praça e Morador da cidade 02 tocam "correr" com o corpo a 1,1–2,6 m/s e ritmo 0,70–0,74: ritmo × natural ×
# escala ÷ velocidade real = 0,82…1,87; depois, andando, a razão é 1,00 (Malandro 0,70 m/s, ritmo 0,24; Morador 02 0,96 m/s, ritmo 0,34).
#   Com a chave estática NavegacaoNpc.RitmoFugaPelaNatural (padrão true): ritmo da fuga = velocidade real do agente ÷ Personagem.VelocidadeNatural("correr")
#   (a mesma conta do jogador), piso PersonagemMovel.RITMO_MIN e teto RITMO_CORRER_MAX. Desligada = como era.
#   ATENÇÃO: depende de a velocidade natural do correr estar certa (hoje 2,12; o jbr decide) — rodar o jbt DEPOIS da decisão do jbr.
# Aplica e desfaz SÓ os dois trechos próprios, sem tocar em fim de linha. Cópia datada em ../../antes/. Só com a trava do Unity e o editor FECHADO.
# Uso: python -I aplicar_ritmo_fuga.py | --desfazer | --conferir     (JBN_S = outra pasta Scripts, para ensaio)
import os, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
ARQ = os.path.join(S, "Mundo", "NavegacaoNpc.cs"); BOM = bytes([0xEF, 0xBB, 0xBF])
raw = open(ARQ, "rb").read(); s = raw.decode("utf-8-sig")
A1 = "        bool pausado; Vector3? fuga;"
D1 = "        public static bool RitmoFugaPelaNatural = true;   /* 26/11 ANDAR_NPCS: fugindo, o ritmo do correr sai da velocidade real ÷ velocidade natural do clipe (como o jogador); desligada = ÷ 3,5 fixo, como era */"
V2 = 'p.Tocar(vf.magnitude > 0.5f ? "correr" : "idle_peso", 0.2f, Mathf.Clamp(vf.magnitude / 3.5f, 0.7f, 1.4f));'
N2 = ('p.Tocar(vf.magnitude > 0.5f ? "correr" : "idle_peso", 0.2f, !RitmoFugaPelaNatural ? Mathf.Clamp(vf.magnitude / 3.5f, 0.7f, 1.4f) : vf.magnitude > 0.5f '
      '? Mathf.Clamp(vf.magnitude / Mathf.Max(0.3f, p.VelocidadeNatural("correr") ?? 3.5f), PipaVerse.Demo.PersonagemMovel.RITMO_MIN, PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MAX) : 1f);   /* 26/11 ANDAR_NPCS: chave RitmoFugaPelaNatural */')
aplicado = "public static bool RitmoFugaPelaNatural" in s
if "--conferir" in sys.argv: print("APLICADO" if aplicado else "NÃO APLICADO"); sys.exit(0)
desfazer = "--desfazer" in sys.argv
if desfazer and not aplicado: print("nada a desfazer (RitmoFugaPelaNatural não está no NavegacaoNpc.cs)"); sys.exit(0)
if not desfazer and aplicado: print("já aplicado — nada feito"); sys.exit(0)
if desfazer:
    nl = "\r\n" if (D1 + "\r\n") in s else "\n"
    if s.count(D1 + nl) != 1 or s.count(N2) != 1: print("PARO sem gravar nada: os trechos não aparecem 1× cada"); sys.exit(3)
    novo = s.replace(D1 + nl, "").replace(N2, V2); msg = "DESFEITO: 2 trechos em Mundo/NavegacaoNpc.cs (RitmoFugaPelaNatural)"
else:
    if s.count(A1) != 1 or s.count(V2) != 1: print(f"PARO sem gravar nada: âncora {s.count(A1)}×, linha da fuga {s.count(V2)}× (esperado 1 e 1)"); sys.exit(3)
    k = s.index(A1); nl = "\r\n" if "\r\n" in s[k:k + len(A1) + 2] else "\n"
    os.makedirs(ANTES, exist_ok=True); shutil.copyfile(ARQ, os.path.join(ANTES, "NavegacaoNpc_2026-11-26_antes_ritmo_fuga.cs"))
    novo = s.replace(A1, D1 + nl + A1).replace(V2, N2); msg = "APLICADO: 2 trechos em Mundo/NavegacaoNpc.cs (RitmoFugaPelaNatural = true)"
open(ARQ, "wb").write((BOM if raw.startswith(BOM) else b"") + novo.encode("utf-8")); print(msg)
