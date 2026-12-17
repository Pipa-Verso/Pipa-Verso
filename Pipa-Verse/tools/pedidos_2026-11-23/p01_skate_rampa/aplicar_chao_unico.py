# P01 24/11/2026 — item 9 do Eduardo ("física única": tudo no mesmo chão). Entra DEPOIS do aplicar_causa.py.
# O skate (raios das 4 rodas, Skateboard.Chao e o apoio rígido do aplicar_causa) e a bike (Bicicleta.Chao) passam a usar a mesma
# definição de chão do resto do jogo: ChaoMundo.Mascara (P09; = Tri.MascaraCenario sem o corpo físico do GTA4, camada 13).
# NÃO troca a forma dos raios do aplicar_causa (roda como círculo, shape apoiado pelos pontos): só a máscara/consulta do chão.
# Os raios continuam ignorando qualquer Skateboard/Bicicleta/Jogador (o ChaoMundo.Medir só ignora 1 dono e pegaria a bike montada).
# Uso:  python aplicar_chao_unico.py [pasta_Scripts pasta_antes]           (aplica)
#       python aplicar_chao_unico.py --desfazer [pasta_Scripts pasta_antes] (volta à máscara antiga)
import sys, shutil, datetime, os
args = [a for a in sys.argv[1:] if a != "--desfazer"]; desfazer = "--desfazer" in sys.argv
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(args) >= 2: S, A = args[0], args[1]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
MARCA = "   // P01 24/11: chão único (ChaoMundo.Mascara)"

TROCAS = {
 "Skateboard.cs": [
  "                var hs = Physics.RaycastAll(origem, -up, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
  "                var hs = Physics.RaycastAll(q + up * 0.6f, -up, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
  "            var hs = Physics.RaycastAll(q + Vector3.up * 0.6f, Vector3.down, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);"],
 "Bicicleta.cs": [
  "            var hs = Physics.RaycastAll(q + Vector3.up * 0.9f, Vector3.down, 2.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);"],
}
for nome, linhas in TROCAS.items():
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + ("_desfaz_chao.cs" if desfazer else "_chao.cs"))))
    for velho in linhas:
        novo = velho.replace("Tri.MascaraCenario", "ChaoMundo.Mascara") + MARCA
        de, para = (novo, velho) if desfazer else (velho, novo)
        n = t.count(de)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {de[:90]!r}")
        t = t.replace(de, para)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome, "(desfeito)" if desfazer else "")
