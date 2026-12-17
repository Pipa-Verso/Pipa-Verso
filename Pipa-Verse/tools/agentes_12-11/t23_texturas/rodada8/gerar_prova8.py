# t23 rodada8 (avaliador Fase H, 13/11): gera tools/ue/rs/t23_prova8.cs a partir do t23_prova7.cs (rodada7/gerar_prova7.py).
# Por que a prova7 NÃO achou lugar (Fase H 13:57, "metal_G125: sem lugar livre a 1,2/2/3 m", 0 fotos):
#  (1) Lugar() procura o chão com UM raio de cima (y+60) — embaixo do telhado ele bate SEMPRE na telha (OF_telha y 2,26–2,61) e o filtro
#      "chão ≤ peça + 0,6 m" (rodada7) descarta o ponto; fora do telhado (frente z < 43,84) a peça fica a ≥ 3,1 m → nada sobra;
#  (2) a direção base era do centro da RAIZ (root.001 = a própria tesoura, 18 cm) para a peça — direção qualquer; a 1ª tentada caía na
#      parede da casa atrás da bancada.
# Onde fica a peça (glb Oficina_Quintal_G125 + prova7, coordenadas do Unity): tesoura (blade big_6/Object_16, blade small_7/Object_18 e
# screw bolt_3/Object_10 = os 3 renderers com metal_compr) DEITADA na bancada (OF_tabua_0..4, tampo y 0,74–0,78) em (−25,49; 0,78; 46,95),
# 11×15 cm, encostada na parede do fundo (z 47,47, pipas na parede). A oficina é um telheiro ABERTO na frente (postes de eucalipto em
# z ≈ 44,4; telha a 2,26 m); banquinho em (−25,9; 0,4; 46,25); luminária a 2,08 m sobre (−25,1; 46,3).
# Agora: chão = o ponto MAIS ALTO dentre TODOS os acertos do raio (RaycastAll) entre peça −1,5 m e peça −0,3 m (telha e tampo da bancada ignorados);
# direção base = da peça para o CENTRO DA OFICINA (o lado aberto, de frente para a bancada). Jogador DENTRO da oficina, em pé no chão,
# câmera do jogo em 1ª pessoa (ConferirOlhar dist 0), sem câmera temporária. Resto igual à prova7 (antes/depois, VISTA OK/TAPADA).
import os, sys, subprocess
RS = r"D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
aqui = os.path.dirname(os.path.abspath(__file__))
subprocess.run([sys.executable, os.path.join(aqui, "..", "rodada7", "gerar_prova7.py")], check=True)
s = open(RS + "t23_prova7.cs", encoding="utf-8").read()
def troca(a, b, n=1):
    global s
    assert s.count(a) == n, (a[:80], s.count(a)); s = s.replace(a, b)
troca('"prova7.txt"', '"prova8.txt"', 2)
troca("t23 prova7", "t23 prova8", 2)
troca('$"fotos/prova7_{fase}_{n}.png"', '$"fotos/prova8_{fase}_{n}.png"')
troca("  static bool Lugar(Transform raiz, Bounds alvo, float dist, out Vector3 pe) {\n    var c = Caixa(raiz).center;",
      "  static Vector3 centroOficina; static bool temOficina;   // rodada8: centro da oficina (lado aberto, frente da bancada)\n"
      "  static bool Lugar(Transform raiz, Bounds alvo, float dist, out Vector3 pe) {\n    var c = temOficina ? centroOficina : Caixa(raiz).center;")
troca("var dirC = alvo.center - c;", "var dirC = c - alvo.center;   /* rodada8: da peça para dentro da oficina */")
troca("      if (!Physics.Raycast(new Vector3(q.x, alvo.center.y + 60f, q.z), Vector3.down, out var h, 140f, MASK, QueryTriggerInteraction.Ignore)) continue;\n"
      "      q = h.point; if (q.y > alvo.min.y + 0.6f || q.y < alvo.min.y - 1.5f) continue;",
      "      var hs = Physics.RaycastAll(new Vector3(q.x, alvo.center.y + 60f, q.z), Vector3.down, 140f, MASK, QueryTriggerInteraction.Ignore)\n"
      "        .Where(x => x.point.y <= alvo.min.y - 0.3f && x.point.y >= alvo.min.y - 1.5f).OrderByDescending(x => x.point.y).ToArray();   // rodada8: a telha (2,3 m) e o tampo da bancada (0,78 m) não são chão\n"
      "      if (hs.Length == 0) continue; q = hs[0].point;")
troca('L($"oficina G125: caixa {bo.center:F1} tam {bo.size:F1}; jogador levado para {pe0:F1}");',
      'centroOficina = bo.center; temOficina = true; L($"oficina G125: caixa {bo.center:F1} tam {bo.size:F1}; jogador levado para {pe0:F1}");')
troca('if (Lugar(raiz, pb, dist, out var pe)) pontos.Add(($"{nome}_{dist:0.0}m", pe, pb.center));',
      'if (Lugar(raiz, pb, dist, out var pe)) { pontos.Add(($"{nome}_{dist:0.0}m", pe, pb.center)); L($"  {nome}: lugar a {dist} m = {pe:F2} (chão da oficina, embaixo da telha)"); }')
open(RS + "t23_prova8.cs", "w", encoding="utf-8", newline="\n").write(s)
print("ok:", RS + "t23_prova8.cs")
