# 26/11/2026 (ANDAR_NPCS, ordem do coordenador 08:00): na FUGA o morador escolhe o CLIPE pela velocidade real, como o jogador.
#   Hoje (Mundo/NavegacaoNpc.cs:300): fugindo acima de 0,5 m/s toca SEMPRE "correr", com ritmo = velocidade ÷ 3,5 preso em 0,7…1,4. Medido: no susto o
#   corpo vai a 1,1–2,6 m/s — abaixo da velocidade de ANDAR do jogador — e um clipe de corrida (natural 6,2) a essa velocidade não tem como não varrer.
#   Com a chave estática NavegacaoNpc.FugaComoJogador (padrão true), a função única NavegacaoNpc.TocarPelaVelocidade faz a conta do jogador
#   (Jogador.cs:762 e :768–771): abaixo de (natural do andar × 3,1 ÷ 2,6) toca o andar do morador (andar_jogador) com ritmo = velocidade real ÷ natural
#   do andar; acima, "correr" com velocidade real ÷ natural do correr; piso PersonagemMovel.RITMO_MIN, teto RITMO_CORRER_MAX. Desligada = como era.
# Aplica e desfaz SÓ os três trechos próprios, sem tocar em fim de linha. Cópia datada em ../../antes/. Só com a trava do Unity e o editor FECHADO.
# Uso: python -I aplicar_fuga_como_jogador.py | --desfazer | --conferir     (JBN_S = outra pasta Scripts, para ensaio)
import os, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
ARQ = os.path.join(S, "Mundo", "NavegacaoNpc.cs"); BOM = bytes([0xEF, 0xBB, 0xBF])
raw = open(ARQ, "rb").read(); s = raw.decode("utf-8-sig")
A1 = "        bool pausado; Vector3? fuga;"
D1 = "        public static bool FugaComoJogador = true;   /* 26/11 ANDAR_NPCS: fugindo, o clipe (andar ou correr) e o ritmo saem da velocidade real, como no jogador; desligada = sempre \"correr\" a velocidade ÷ 3,5, como era */"
D2 = ("        /// <summary>26/11/2026 (ANDAR_NPCS): clipe e ritmo pela velocidade REAL do corpo, a conta do jogador (Jogador.cs:762 e :768–771).</summary>"
      "@NL@        static void TocarPelaVelocidade(PipaVerse.Personagem pp, string andar, float v, float fade)"
      "@NL@        {"
      "@NL@            float natA = pp.VelocidadeNatural(andar) ?? 2.6f; bool corre = v > natA * (3.1f / 2.6f);   // o jogador só corre acima de andar + 0,5 (2,6 -> 3,1)"
      "@NL@            float nat = corre ? (pp.VelocidadeNatural(\"correr\") ?? 6.2f) : natA;"
      "@NL@            pp.Tocar(corre ? \"correr\" : andar, fade, Mathf.Clamp(v / Mathf.Max(0.05f, nat), PipaVerse.Demo.PersonagemMovel.RITMO_MIN, PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MAX));"
      "@NL@        }")
V3 = 'if (p != null) p.Tocar(vf.magnitude > 0.5f ? "correr" : "idle_peso", 0.2f, Mathf.Clamp(vf.magnitude / 3.5f, 0.7f, 1.4f));'
N3 = ('if (p != null) { if (FugaComoJogador && vf.magnitude > 0.5f) TocarPelaVelocidade(p, info != null && !string.IsNullOrEmpty(info.andar) ? info.andar : "andar", vf.magnitude, 0.2f); '
      'else p.Tocar(vf.magnitude > 0.5f ? "correr" : "idle_peso", 0.2f, Mathf.Clamp(vf.magnitude / 3.5f, 0.7f, 1.4f)); }   /* 26/11 ANDAR_NPCS: chave FugaComoJogador */')
aplicado = "public static bool FugaComoJogador" in s
if "--conferir" in sys.argv: print("APLICADO" if aplicado else "NÃO APLICADO"); sys.exit(0)
desfazer = "--desfazer" in sys.argv
if desfazer and not aplicado: print("nada a desfazer (FugaComoJogador não está no NavegacaoNpc.cs)"); sys.exit(0)
if not desfazer and aplicado: print("já aplicado — nada feito"); sys.exit(0)
if desfazer:
    nl = "\r\n" if (D1 + "\r\n") in s else "\n"; bloco = D1 + nl + D2.replace("@NL@", nl) + nl
    if s.count(bloco) != 1 or s.count(N3) != 1: print("PARO sem gravar nada: os trechos não aparecem 1× cada"); sys.exit(3)
    novo = s.replace(bloco, "").replace(N3, V3); msg = "DESFEITO: 3 trechos em Mundo/NavegacaoNpc.cs (FugaComoJogador)"
else:
    if s.count(A1) != 1 or s.count(V3) != 1: print(f"PARO sem gravar nada: âncora {s.count(A1)}×, linha da fuga {s.count(V3)}× (esperado 1 e 1)"); sys.exit(3)
    k = s.index(A1); nl = "\r\n" if "\r\n" in s[k:k + len(A1) + 2] else "\n"
    os.makedirs(ANTES, exist_ok=True); shutil.copyfile(ARQ, os.path.join(ANTES, "NavegacaoNpc_2026-11-26_antes_fuga_como_jogador.cs"))
    novo = s.replace(A1, D1 + nl + D2.replace("@NL@", nl) + nl + A1).replace(V3, N3); msg = "APLICADO: 3 trechos em Mundo/NavegacaoNpc.cs (FugaComoJogador = true)"
open(ARQ, "wb").write((BOM if raw.startswith(BOM) else b"") + novo.encode("utf-8")); print(msg)
