# 25/11/2026 (P04 SENTAR, banco): aplica em Personagem.cs (argv[1]) o ramo que só vale para NPC — ModoManual só é chamado pelo LodPersonagens,
# que pula o jogador (DoJogador). Ao VOLTAR do modo manual para o tempo do jogo, o grafo que não está tocando volta a tocar.
import io, sys
f = sys.argv[1]; s = io.open(f, encoding="utf-8", newline="").read()
a = "            if (graph.IsValid()) graph.SetTimeUpdateMode(manual ? DirectorUpdateMode.Manual : DirectorUpdateMode.GameTime);"
assert s.count(a) == 1, s.count(a)
nl = "\r\n" if "\r\n" in s else "\n"
b = nl.join([
    "            if (!graph.IsValid()) return;",
    "            graph.SetTimeUpdateMode(manual ? DirectorUpdateMode.Manual : DirectorUpdateMode.GameTime);",
    "            // 25/11/2026 (P04 SENTAR, banco; só NPC: quem chama é o LodPersonagens, que pula o jogador): no modo manual o grafo fica sem tocar",
    "            // (censo: IsPlaying falso em 18 de 18 manuais) e voltava ao tempo do jogo PARADO — NPC que vinha de longe virava estátua com o",
    "            // tempo do clipe em 0,000 (sonda do banco: 827 e 782 quadros). Ao voltar, toca de novo.",
    "            if (!manual && !graph.IsPlaying()) graph.Play();"])
io.open(f, "w", encoding="utf-8", newline="").write(s.replace(a, b))
print("Personagem.cs: ramo do NPC aplicado")
