# t17 rodada7 (13/11/2026): edição MÍNIMA do PesNoChao.cs (IK de pés do jogador Genies, JogoDemo.PesNoAvatarGenies).
# Causa do pé escorregando no Play com o andar_jogador: o PesNoChao baixa o quadril até a perna de apoio ficar com no máximo 97 % do
# comprimento (Alcance, perna*0,97). O andar de 2,6 m/s pisa com a perna quase reta (joelho 4°, 99,8 %) → no contato/saída o
# quadril desce ~2 cm, o pé que está terminando o balanço (folga 6–16 mm) fica abaixo do piso e o PesNoChao o prende NO piso
# enquanto ele ainda anda para a frente → "apoio" escorregando (E 47 cm, D 11 cm). No Blender (sem PesNoChao) 0,4/6,7 mm.
# Correção: com a animação "andar_jogador" a perna pode ir a 100 % (o clipe já foi feito com o pé no chão e o joelho ≥ 1°,
# biomecânica conferida); nas outras animações continua 97 %. Uso: python aplicar_pes.py [testar|desfazer]
import sys, io
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs"
T = [
 ("                float alcance = Mathf.Min(Alcance(coxaE, aE, pisoE, pernaE, apoioE), Alcance(coxaD, aD, pisoD, pernaD, apoioD));",
  "                float fracA = FracAlcance();   // 13/11 (t17): o andar de 2,6 m/s pisa com a perna quase reta\n"
  "                float alcance = Mathf.Min(Alcance(coxaE, aE, pisoE, pernaE, apoioE, fracA), Alcance(coxaD, aD, pisoD, pernaD, apoioD, fracA));"),
 ("        static float Alcance(Transform coxa, Vector3 pe, float pisoY, float perna, float apoio)",
  "        /// <summary>13/11/2026 (t17): fração da perna que o apoio pode usar antes de o quadril descer. O andar_jogador (Blender,\n"
  "        /// 2,6 m/s) pisa com o joelho a 1–5° (99,8 % da perna): com 97 % o quadril descia ~2 cm e o pé do fim do balanço era\n"
  "        /// preso no piso andando (pé escorregando). Demais animações: 97 % como antes.</summary>\n"
  "        float FracAlcance() => personagem != null && personagem.Animacao == \"andar_jogador\" ? 1f : 0.97f;\n\n"
  "        static float Alcance(Transform coxa, Vector3 pe, float pisoY, float perna, float apoio, float frac)"),
 ("            float l = perna * 0.97f;", "            float l = perna * frac;"),
]

def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    raw = io.open(A, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"
    s = raw.decode("utf-8-sig"); crlf = "\r\n" in s
    for velho, novo in (reversed(T) if modo == "desfazer" else T):
        if modo == "desfazer": velho, novo = novo, velho
        v = velho.replace("\n", "\r\n") if crlf else velho; n = novo.replace("\n", "\r\n") if crlf else novo
        c = s.count(v)
        if c != 1: print("ERRO ocorrencias", c, "de:", velho[:80].strip()); sys.exit(1)
        s = s.replace(v, n)
    if modo == "testar": print("ok: as 3 trocas acham o texto 1 vez"); return
    io.open(A, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8")); print("gravado", A, modo)

main()
