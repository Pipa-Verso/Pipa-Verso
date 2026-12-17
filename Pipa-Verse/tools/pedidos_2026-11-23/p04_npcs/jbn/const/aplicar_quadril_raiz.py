# 26/11/2026 (ANDAR_NPCS, ordem do coordenador 06:00): nos MORADORES (quem tem modelo-motor) o quadril do avatar visível deixa de ser colado, no
# plano X/Z, no osso "Hips" ANIMADO do motor (Avatar/PesNoChaoNpc.cs, Ajustar: d = quadrilMotor.position − quadril.position, nos três eixos, todo
# quadro) e passa a seguir a RAIZ do motor (o transform que a navegação move, sem animação): d.x/d.z = raiz do motor − raiz do avatar visível.
# Se as duas raízes já andam juntas isso dá ~0 e o quadril fica onde o andar_jogador o pôs, como no jogador. O Y continua como hoje (motor + sola).
#   - chave estática PesNoChaoNpc.QuadrilSegueRaizNpc (padrão true; desligada = como era);
#   - só em pé (clipe real andar*, correr, idle*, espera*, pipa_parado, puxar_linha); sentado/suspenso/deitado não muda;
#   - proteção de 05/10 mantida: se raiz × raiz passar de 0,5 m no plano, cola pelo osso do motor como antes.
# Aplica e desfaz SÓ os três trechos próprios, sem tocar em fim de linha (usa o fim de linha que o arquivo já tem). Cópia datada em ../../antes/.
# Só com a trava do Unity e o editor FECHADO.   Uso: python -I aplicar_quadril_raiz.py | --desfazer | --conferir     (JBN_S = outra pasta Scripts)
import os, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
ARQ = os.path.join(S, "Avatar", "PesNoChaoNpc.cs"); BOM = bytes([0xEF, 0xBB, 0xBF])
raw = open(ARQ, "rb").read(); s = raw.decode("utf-8-sig")
A1 = "        Transform quadrilMotor;   // quadril do modelo Meshy invisível (onde o morador está de fato)"
# o fim de linha é o que o arquivo usa NAQUELE ponto; ao desfazer, o que casar (arquivo com fins de linha misturados não quebra o desfazer)
_k = s.find(A1); NL = "\r\n" if _k >= 0 and s[_k + len(A1):_k + len(A1) + 2] == "\r\n" else "\n"
if "--desfazer" in sys.argv: NL = "\r\n" if ("public static bool QuadrilSegueRaizNpc = true;\r\n" in s or "public static bool QuadrilSegueRaizNpc = false;\r\n" in s) else "\n"
A1 ="        Transform quadrilMotor;   // quadril do modelo Meshy invisível (onde o morador está de fato)"
N1 = (A1 + NL
      + "        /// <summary>26/11/2026 (ANDAR_NPCS): ligada, no plano X/Z o avatar visível do morador segue a RAIZ do motor (o transform que a navegação move)," + NL
      + "        /// não o osso Hips ANIMADO do motor — o balanço do quadril do clipe do motor arrastava o pé de apoio do andar_jogador. Desligada = como era.</summary>" + NL
      + "        public static bool QuadrilSegueRaizNpc = true;" + NL
      + "        Transform raizMotor; Personagem persRaiz;   // 26/11 (QuadrilSegueRaizNpc)")
A2 = '                    if (t.name == "Hips") { quadrilMotor = t; break; }'
N2 = (A2 + NL
      + "            persRaiz = p; raizMotor = quadrilMotor != null && p != null && p.Animator != null ? p.Animator.transform : null;   // 26/11 (QuadrilSegueRaizNpc): a raiz do motor, sem animação")
A3 = "                var d = quadrilMotor.position - quadril.position;"
N3 = (A3 + NL
      + "                if (QuadrilSegueRaizNpc && raizMotor != null && anim != null && !suspenso && EmPeRaiz()) { var dr = raizMotor.position - anim.transform.position; dr.y = 0f; if (dr.sqrMagnitude <= 0.25f) { d.x = dr.x; d.z = dr.z; } }   // 26/11: no plano segue a RAIZ do motor; a mais de 0,5 m cola pelo osso, como em 05/10")
A4 = "        void Ajustar()"
N4 = ("        /// <summary>26/11/2026 (QuadrilSegueRaizNpc): o morador está em pé (andando, correndo ou parado)? Sentado/deitado continuam pelo osso do motor.</summary>" + NL
      + '        bool EmPeRaiz() { var r = persRaiz != null ? persRaiz.ClipeReal : null; return r != null && (r.StartsWith("andar") || r == "correr" || r.StartsWith("idle") || r.StartsWith("espera") || r == "pipa_parado" || r == "puxar_linha"); }' + NL
      + A4)
TROCAS = [(A1, N1), (A2, N2), (A3, N3), (A4, N4)]
aplicado = "public static bool QuadrilSegueRaizNpc" in s
if "--conferir" in sys.argv: print("APLICADO" if aplicado else "NÃO APLICADO"); sys.exit(0)
desfazer = "--desfazer" in sys.argv
if desfazer and not aplicado: print("nada a desfazer (QuadrilSegueRaizNpc não está no PesNoChaoNpc.cs)"); sys.exit(0)
if not desfazer and aplicado: print("já aplicado — nada feito"); sys.exit(0)
novo = s
for a, n in TROCAS:   # tudo conferido ANTES de gravar
    de, para = (n, a) if desfazer else (a, n)
    if novo.count(de) != 1: print(f"PARO sem gravar nada: o trecho aparece {novo.count(de)}× (esperado 1): {de[:80]!r}"); sys.exit(3)
    novo = novo.replace(de, para)
if not desfazer: os.makedirs(ANTES, exist_ok=True); shutil.copyfile(ARQ, os.path.join(ANTES, "PesNoChaoNpc_2026-11-26_antes_quadril_raiz.cs"))
open(ARQ, "wb").write((BOM if raw.startswith(BOM) else b"") + novo.encode("utf-8"))
print(("DESFEITO" if desfazer else "APLICADO") + ": 4 trechos em Avatar/PesNoChaoNpc.cs (QuadrilSegueRaizNpc)")
