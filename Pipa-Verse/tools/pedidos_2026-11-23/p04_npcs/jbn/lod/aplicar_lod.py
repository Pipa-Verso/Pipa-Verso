# 26/11/2026 (ANDAR_NPCS): NPC que ANDA na tela não fica com a pose parada enquanto a raiz anda (deslize real a mais de 35 m, medido 26/11 00:30).
# Mundo/LodPersonagens.cs — opção (A): quem está NA TELA e se desloca (rótulo andar*/correr* ou corpo a mais de 0,15 m/s) tem a pose avaliada TODO quadro
# até Medio (90 m) e a cada 2 além; parados e fora da tela continuam em 2/3/4. Chave LodPersonagens.AndandoSemprePose (ligada) e contadores para a medida.
# Por que (A) e não (B, segurar o visual no último quadro avaliado): (B) mexe na posição do avatar e desencontra o que depende dela (ajuste de pés pelo chão,
# objetos na mão, sombra, colisor) e faria o corpo andar em degraus; (A) é só o que já acontece com quem está a menos de 35 m.
# Custo de (A), pela conta: só muda quem anda na tela entre 35 e 90 m e que NÃO é "fixo" (empinador passeando já é avaliado todo quadro). No censo das
# 00:30: Vila 2 moradores (01 e 39) + até 6 da pelada; Campão 3 (Senhor, Morador 93/94) => 3 a 8 NPCs passam de 1 avaliação a cada 2 quadros para 1 por
# quadro = +1,5 a +4 avaliações por quadro. Em 20/10, 122 animadores a mais todo quadro custaram ~10 fps (≈ 3 ms, ≈ 0,03 ms por avaliação) => +0,05 a
# +0,12 ms por quadro (≤ 0,7 % de um quadro de 16,7 ms). Estimativa; o Play mede o fps antes × agora.
# DESFAZER SÓ AS MINHAS LINHAS (lê o arquivo como estiver; o que outro agente gravou depois fica). Cópia datada em ../../antes/ só como segurança.
# Só com a trava do Unity e o editor FECHADO. Uso: python -I aplicar_lod.py | --desfazer
import os, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
ARQ = os.path.join(S, "Mundo", "LodPersonagens.cs")
BOM, CRLF, LF = bytes([0xEF, 0xBB, 0xBF]), chr(13) + chr(10), chr(10)
TROCAS = [
    ("                int cada = an.fixo || d < Perto ? 1 : !naTela ? 4 : d < Medio ? 2 : 3;\n",
     "                // 26/11/2026 (ANDAR_NPCS): quem anda/corre NA TELA não fica com a pose parada enquanto a raiz anda (pé deslizando a mais de 35 m)\n"
     "                bool andaNaTela = AndandoSemprePose && naTela && Deslocando(an, p);\n"
     "                int cada = an.fixo || d < Perto ? 1 : !naTela ? 4 : andaNaTela ? (d < Medio ? 1 : 2) : d < Medio ? 2 : 3;\n"
     "                if (andaNaTela && d >= Perto) promovidosAgora++;\n"),
    ("        void DecidirAnimacao(Vector3 olho)\n        {\n",
     "        /// <summary>26/11/2026 (ANDAR_NPCS, ordem do dono: ninguém desliza): ligada, o personagem que se desloca na tela tem a pose avaliada todo\n"
     "        /// quadro até <see cref=\"Medio\"/> e a cada 2 além. Desligada = a cadência de 20/10 (2/3/4 para todos além de <see cref=\"Perto\"/>).</summary>\n"
     "        public static bool AndandoSemprePose = true;\n"
     "        /// <summary>Medida em Play: quantos personagens além de Perto estão com a pose promovida por estarem andando, e avaliações manuais feitas.</summary>\n"
     "        public static int PromovidosAndando; public static long AvaliacoesManuais;\n"
     "        int promovidosAgora; readonly Dictionary<Animator, Vector4> posAndar = new Dictionary<Animator, Vector4>();\n"
     "        /// <summary>O personagem está se deslocando? Rótulo andar*/correr* do Personagem ou corpo a mais de 0,15 m/s desde a última decisão.</summary>\n"
     "        bool Deslocando(Anim an, Vector3 p)\n"
     "        {\n"
     "            float t = Time.time; bool veloz = false; if (posAndar.Count > 4000) posAndar.Clear();   // animadores destruídos não se acumulam\n"
     "            if (posAndar.TryGetValue(an.a, out var u)) { float dt = t - u.w; if (dt > 0.01f) { float dx = p.x - u.x, dz = p.z - u.z; veloz = (dx * dx + dz * dz) > (0.15f * dt) * (0.15f * dt); } }\n"
     "            posAndar[an.a] = new Vector4(p.x, p.y, p.z, t);\n"
     "            var r = an.p != null ? an.p.Animacao : null;\n"
     "            return veloz || (r != null && (r.StartsWith(\"andar\") || r.StartsWith(\"correr\")));\n"
     "        }\n\n"
     "        void DecidirAnimacao(Vector3 olho)\n        {\n"
     "            promovidosAgora = 0;\n"),
    ("                an.p.AvaliarManual(an.acc); an.acc = 0f;\n", "                an.p.AvaliarManual(an.acc); an.acc = 0f; AvaliacoesManuais++;\n"),
]


def ler():
    raw = open(ARQ, "rb").read(); t = raw.decode("utf-8-sig"); return t.replace(CRLF, LF), raw.startswith(BOM), CRLF in t


s, bom, crlf = ler(); desfazer = "--desfazer" in sys.argv
for a, b in TROCAS:
    de, para = (b, a) if desfazer else (a, b)
    assert s.count(de) == 1, (s.count(de), de[:90]); s = s.replace(de, para)
if not desfazer:
    # o fim do DecidirAnimacao publica o contador: a última linha do laço é a do modo manual; acrescento a publicação logo depois do laço
    fim = "                else if (!an.meu) { an.p.ModoManual(true); an.a.enabled = true; an.meu = true; an.acc = 0f; }\n            }\n"
    assert s.count(fim) == 1, s.count(fim); s = s.replace(fim, fim + "            PromovidosAndando = promovidosAgora;   // 26/11 ANDAR_NPCS\n")
    os.makedirs(ANTES, exist_ok=True); shutil.copyfile(ARQ, os.path.join(ANTES, "LodPersonagens_2026-11-26_antes_andando_sempre_pose.cs"))
else:
    x = "            PromovidosAndando = promovidosAgora;   // 26/11 ANDAR_NPCS\n"
    assert s.count(x) == 1, s.count(x); s = s.replace(x, "")
if crlf: s = s.replace(LF, CRLF)
open(ARQ, "wb").write((BOM if bom else b"") + s.encode("utf-8"))
print("desfeito só nas linhas do patch (LodPersonagens.cs)" if desfazer else "aplicado: Mundo/LodPersonagens.cs (quem anda na tela tem a pose todo quadro até 90 m; chave AndandoSemprePose)")
