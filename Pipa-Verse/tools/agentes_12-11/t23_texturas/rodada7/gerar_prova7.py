# t23 rodada7 (avaliador Fase G, 13/11): gera tools/ue/rs/t23_prova7.cs a partir do t23_prova6.cs (gerado pelo rodada6/gerar_prova6.py).
# Por que a prova6 NÃO serviu (Fase G, 13:18): as 4 fotos mostram o TELHADO de telha ondulada da oficina com o jogador EM CIMA dele
# (jogador y = 2,6 m; a tesoura está embaixo, em y ≈ 0,8) — a peça não aparece; antes × depois idênticos.
# Causas (t23_prova6.cs): (1) Lugar():45 aceitava chão até alvo.min.y + 3 m → o raio de cima pegou o telhado (2,6 m) como "chão";
# (2) Lugar():48 aceitava a visada se o obstáculo fosse filho da RAIZ (a própria oficina, telhado incluído); (3) câmera em 3ª pessoa
# a 3,2 m atrás e acima do jogador; (4) a mira era o centro do renderer inteiro (Object_16), não da peça com metal_compr.
# Agora: chão só até alvo.min.y + 0,6 m; qualquer obstáculo entre o olho e a peça reprova o lugar (menos a própria peça);
# mira = centro do SUBMESH com metal_compr; câmera em PRIMEIRA PESSOA (ConferirOlhar dist 0) e, em cada foto, linha da câmera até a
# peça medida: "VISTA OK" ou "TAPADA por <objeto>". Mais ângulos (12) e 3 distâncias (1,2 / 2 / 3 m).
import os, sys
RS = r"D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
aqui = os.path.dirname(os.path.abspath(__file__))
import subprocess; subprocess.run([sys.executable, os.path.join(aqui, "..", "rodada6", "gerar_prova6.py")], check=True)
s = open(RS + "t23_prova6.cs", encoding="utf-8").read()
def troca(a, b, n=1):
    global s
    assert s.count(a) == n, (a[:70], s.count(a)); s = s.replace(a, b)
troca('"prova6.txt"', '"prova7.txt"', 2)
troca("t23 prova6", "t23 prova7", 2)
troca('$"fotos/prova6_{fase}_{n}.png"', '$"fotos/prova7_{fase}_{n}.png"')
troca("static readonly float[] DISTS = { 1.5f, 3f };", "static readonly float[] DISTS = { 1.2f, 2f, 3f };")
troca("if (q.y > alvo.min.y + 3f || q.y < alvo.min.y - 6f) continue;   // em cima de telhado/fora do nível da rua",
      "if (q.y > alvo.min.y + 0.6f || q.y < alvo.min.y - 1.5f) continue;   // rodada7: chão da oficina (a prova6 pôs o jogador NO TELHADO, y 2,6)")
troca("foreach (var ang in new[] { 0f, 25f, -25f, 50f, -50f, 75f, -75f, 90f, -90f, 180f }) {",
      "foreach (var ang in new[] { 0f, 25f, -25f, 50f, -50f, 75f, -75f, 90f, -90f, 125f, -125f, 180f }) {")
# visada: qualquer obstáculo (telhado/parede da própria oficina inclusive) reprova; só a própria peça não conta
import re
m = re.search(r"if \(Physics\.Raycast\(olho, v\.normalized, out var hv, v\.magnitude, MASK, QueryTriggerInteraction\.Ignore\) && [^\n]*?continue;", s)
assert m, "linha da visada"
s = s.replace(m.group(0), "if (Physics.Raycast(olho, v.normalized, out var hv, v.magnitude, MASK, QueryTriggerInteraction.Ignore) && hv.distance < v.magnitude - 0.15f && !new Bounds(alvo.center, alvo.size + Vector3.one * 0.2f).Contains(hv.point)) continue;   // rodada7: nada entre o olho e a peça")
# mira = submesh com o material
troca("  static Transform Raiz(Renderer r) {",
      "  static Bounds Peca(Renderer r, HashSet<Material> set) {   // rodada7: caixa (mundo) só do submesh com o material corrigido\n"
      "    Mesh me = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh; var sm = r.sharedMaterials;\n"
      "    if (me == null) return r.bounds; bool tem = false; var b = new Bounds();\n"
      "    for (int i = 0; i < sm.Length && i < me.subMeshCount; i++) { if (!sm[i] || !set.Contains(sm[i])) continue; var lb = me.GetSubMesh(i).bounds;\n"
      "      for (int k = 0; k < 8; k++) { var p = r.transform.TransformPoint(lb.center + Vector3.Scale(lb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));\n"
      "        if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p); } }\n"
      "    return tem ? b : r.bounds; }\n"
      "  static Transform Raiz(Renderer r) {")
troca("if (Lugar(raiz, r.bounds, dist, out var pe)) pontos.Add(($\"{nome}_{dist:0}m\", pe, r.bounds.center));",
      "var pb = Peca(r, set); L($\"  {nome}: peça (submesh metal_compr) centro {pb.center:F2} tam {pb.size:F2} | renderer inteiro {r.bounds.center:F1} tam {r.bounds.size:F1}\");\n"
      "      if (Lugar(raiz, pb, dist, out var pe)) pontos.Add(($\"{nome}_{dist:0.0}m\", pe, pb.center));")
troca("olhar.Invoke(jogo, new object[] { mira, false, 3.2f });", "olhar.Invoke(jogo, new object[] { mira, false, 0f });", 2)
# visada da CÂMERA de verdade em cada foto
troca("File.WriteAllBytes(arq, tx.EncodeToPNG()); Object.Destroy(tx);",
      "File.WriteAllBytes(arq, tx.EncodeToPNG()); Object.Destroy(tx);\n"
      "        { var cm = Camera.main; string vis = \"sem Camera.main\"; if (cm) { var cp = cm.transform.position; var dv = mira - cp; float ang = Vector3.Angle(cm.transform.forward, dv);\n"
      "            vis = Physics.Raycast(cp, dv.normalized, out var hc, dv.magnitude - 0.15f, MASK, QueryTriggerInteraction.Ignore) ? $\"TAPADA por {hc.collider.name} a {hc.distance:F2} m\" : \"VISTA OK\";\n"
      "            vis += $\" (câmera {cp:F2}, peça a {dv.magnitude:F2} m, {ang:F0}° do centro da tela)\"; } L($\"  {fase} {n}: {vis}\"); }")
assert "3.2f" not in s
open(RS + "t23_prova7.cs", "w", encoding="utf-8", newline="\n").write(s)
print("ok:", RS + "t23_prova7.cs")
