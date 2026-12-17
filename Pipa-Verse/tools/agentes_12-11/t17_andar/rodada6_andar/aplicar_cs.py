# t17 rodada6 (13/11/2026): edição MÍNIMA do Jogador.cs para o jogador andar com o ciclo NOVO "andar_jogador" (2,6 m/s).
# O "andar" antigo continua nos moradores (AndarGenies, MultidaoGenies, Personagem.Classificar) — não muda nada para eles.
# Uso: python aplicar_cs.py [testar|desfazer]. Cada troca confere que o texto antigo existe UMA vez (senão não grava nada).
import sys, io
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogador.cs"
VEL = "2.6f"   # = velocidade natural do ciclo gravado (passada / duração), conferida pelo gerador (relatório: "velocidade do ciclo")
T = [
 ("        public const float VEL_CLIPE_ANDAR = 2.0f, VEL_CLIPE_CORRER = 5.2f;\n",
  "        public const float VEL_CLIPE_ANDAR = 2.0f, VEL_CLIPE_CORRER = 5.2f;\n"
  "        /// <summary>13/11/2026 (t17 rodada6, Eduardo: \"Sim, pode fazer o andar\"): ciclo de andar NOVO do jogador, feito no Blender para\n"
  "        /// 2,6 m/s (genies_andar_2m6_APROVAR_2026-11-13.blend, ação andar_2m6) — o pé de apoio fica parado no chão. O \"andar\" antigo\n"
  "        /// (1,21 m/s) continua sendo o dos moradores.</summary>\n"
  "        public const string ANDAR_NOVO = \"andar_jogador\";\n"
  "        public const float VEL_CLIPE_ANDAR_NOVO = " + VEL + ";\n"
  "        static int andarNovo = -1;\n"
  "        static bool TemAndarNovo { get { if (andarNovo < 0) andarNovo = Resources.Load<AnimationClip>(\"AnimacoesJogadorGenies/\" + ANDAR_NOVO) != null ? 1 : 0; return andarNovo == 1; } }\n"),
 ("            float scale = 1f;\n            if (a == \"andar\" || a == \"correr\")\n            {\n"
  "                float natural = m.VelocidadeNatural(a) ?? (a == \"andar\" ? VEL_CLIPE_ANDAR : VEL_CLIPE_CORRER);",
  "            if (a == \"andar\" && TemAndarNovo) a = ANDAR_NOVO;   // 13/11 (t17 rodada6): ciclo novo de 2,6 m/s só do jogador\n"
  "            float scale = 1f;\n            if (a == \"andar\" || a == ANDAR_NOVO || a == \"correr\")\n            {\n"
  "                float natural = m.VelocidadeNatural(a) ?? (a == ANDAR_NOVO ? VEL_CLIPE_ANDAR_NOVO : a == \"andar\" ? VEL_CLIPE_ANDAR : VEL_CLIPE_CORRER);"),
]

def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    s = io.open(A, encoding="utf-8-sig", newline="").read(); bom = io.open(A, "rb").read(3) == b"\xef\xbb\xbf"
    crlf = "\r\n" in s
    for velho, novo in (reversed(T) if modo == "desfazer" else T):
        if modo == "desfazer": velho, novo = novo, velho
        v = velho.replace("\n", "\r\n") if crlf else velho; n = novo.replace("\n", "\r\n") if crlf else novo
        c = s.count(v)
        if c != 1: print("ERRO ocorrencias", c, "de:", velho[:90].strip()); sys.exit(1)
        s = s.replace(v, n)
    if modo == "testar": print("ok: as 2 trocas acham o texto 1 vez"); return
    io.open(A, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(s); print("gravado", A, modo)

main()
