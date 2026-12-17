# P01 23/11/2026 (9ª parte, medida no Play):
#  - no vert do bowl o shape ficava 1,5–9,8 mm dentro da quina do lábio: o TirarShapeDeDentro subia na vertical do mundo, mas no
#    vert o shape está de pé e a quina entra pelo "baixo" dele (horizontal). Agora afasta pelo "cima" do próprio shape.
#  - saída do bowl com o Espaço: com o embalo normal o skate subia só até a altura do deck no vert (a 3,6 m/s) e não passava da
#    borda. O Espaço no lábio agora dá o pop do ollie (+1,5 m/s para cima), como no skate de verdade (ollie out). Bike igual.
#  - bike no chão: na quina do topo/pé da funbox a roda ficava 12–15 mm dentro da malha (chão lido na vertical do eixo). Agora a
#    bike sobe o que a roda mais funda entrou (folga medida com o leque de raios da roda, até 8 cm).
# Ensaio: python aplicar_vert.py <pasta_com_Skate_Pedalar_RampaSuperficie> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
NL = "\n"

def editar(nome, trocas):
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_vert.cs")))
    crlf = "\r\n" in t
    for velho, novo in trocas:
        if crlf: velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
        n = t.count(velho)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {velho[:90]!r}")
        t = t.replace(velho, novo)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome)

RVH = "                rVh = v * Mathf.Sqrt(Mathf.Max(0f, 1f - rT.y * rT.y));                       // P01: a parte horizontal, para a saída com o Espaço"

editar("Skate.cs", [
 ("var d = Vector3.up * (pior + 0.001f); MoverJogador(transform.position + d); bt.position += d;",
  "var d = bt.up * (pior + 0.001f); MoverJogador(transform.position + d); bt.position += d;   // pelo \"cima\" do shape (no vert ele está de pé)"),
 (RVH, RVH + NL + "                if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f) rVy += RAMPA_POP;                // P01: Espaço no lábio = pop do ollie (ollie out)")])

FOLGA = "        static float Folga(Vector3 c, Vector3 f, Vector3 up, float r)"
editar("RampaSuperficie.cs", [
 (FOLGA, "        /// <summary>P01 23/11: folga (m) de uma roda até a malha (negativa = dentro), para a bike no chão.</summary>" + NL +
         "        public static float FolgaRoda(Vector3 c, Vector3 f, Vector3 up, float r) => Folga(c, f, up, r);" + NL + NL + FOLGA)])

NOCHAO = "            if (naRampa) { noChao = rampaOrigem; rotCaimento = rampaRot; } else noChao = bike.NoChao(transform.position, rotCorpo, out rotCaimento);"
editar("Pedalar.cs", [
 (NOCHAO, NOCHAO + NL +
  "            if (!naRampa && !pulando)" + NL +
  "            {   // P01 23/11: roda nunca dentro da malha (na quina do topo/pé da funbox o chão lido na vertical do eixo deixava a roda" + NL +
  "                // 12–15 mm dentro): sobe a bike o que a roda mais funda entrou, até 8 cm" + NL +
  "                var fB = rotCaimento * Vector3.forward; var uB = rotCaimento * Vector3.up; float piorB = 0f;" + NL +
  "                foreach (float zB in new[] { bike.ZTras, bike.ZFrente }) piorB = Mathf.Min(piorB, RampaSuperficie.FolgaRoda(noChao + uB * Bicicleta.RAIO_RODA + fB * zB, fB, uB, Bicicleta.RAIO_RODA));" + NL +
  "                if (piorB < -0.0005f && piorB > -0.08f) noChao += uB * (-piorB + 0.0005f);" + NL +
  "            }"),
 (RVH, RVH + NL + "                if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f) rVy += 1.5f;                     // P01: Espaço no lábio = pop do bunny hop")])
