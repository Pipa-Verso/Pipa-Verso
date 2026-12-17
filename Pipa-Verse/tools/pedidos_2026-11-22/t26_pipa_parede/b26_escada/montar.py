# -*- coding: utf-8 -*-
# T26 b26_escada: monta os fontes desta pasta a partir dos originais (que NÃO são editados):
#   b20_escada/t26_escada_colisor.cs -> t26_escada_colisor.cs   (topo da caixa em laje - 0,60; saídas em rodada_b26_resultados/)
#   b20_escada/compilar.py           -> compilar.py             (compila também o teste de subida)
#   b21/t26_escada_subida.cs         -> t26_escada_subida.cs    (distância do VOLUME da cápsula, amostras gravadas, folga >= 2 cm)
#   b21/comparar.py                  -> comparar.py             (cópia igual)
# Cada troca confere que o trecho original existe exatamente 1 vez (se o original mudar, para com erro em vez de montar errado).
#   python montar.py      (depois: python compilar.py)
import io, os, shutil
AQUI = os.path.dirname(os.path.abspath(__file__)); PP = os.path.dirname(AQUI)


def ler(*p):
    return io.open(os.path.join(PP, *p), encoding="utf-8").read()


def gravar(nome, t):
    io.open(os.path.join(AQUI, nome), "w", encoding="utf-8", newline="\n").write(t)


def troca(t, a, b):
    assert t.count(a) == 1, (a, t.count(a))
    return t.replace(a, b)


# ------------------------------------------------------------------------------------------------ colisor
t = ler("b20_escada", "t26_escada_colisor.cs")
CAB = u'''// 25/11/2026 (T26 b26_escada) — COLISOR ATRÁS DAS LATERAIS DAS ESCADAS DE MÃO DESENHADAS (Casa_<grupo>_EscadaMao_<id>, cenas Perto_*).
// Refaz o b20_escada, REPROVADO no Play de 25/11 00:13 (menor distância cápsula x caixas = -0,131 m nas duas escadas; desfeito).
// CAUSA (b26_escada/calcular.py -> calcular.txt, PROVA.txt): na SAÍDA e na ENTRADA pelo topo (pose_escada_mao_sair_topo /
// entrar_topo) o eixo do jogador atravessa o plano da parede por cima da borda da laje (a 0,019 m da parede, pés 0,36 m abaixo da
// laje); a cápsula tem raio 0,32 e as laterais ficam a 0,22 do meio: 0,195 - 0,007 - 0,32 = -0,131. Na subida/descida (eixo a
// 0,52 m da parede) a folga é +0,082 m. Ou seja: só o TRECHO DE CIMA da caixa do b20 é incompatível com o corpo.
// O QUE ESTE PÕE: as MESMAS 2 caixas por escada (filhos "T26_ColisorEscada", 5 cm de largura, da PAREDE até 15,5 cm), mas de
// chão + 25 cm até laje - 60 cm (o b20 ia até laje - 5 cm). Folga da cápsula real em todo o trajeto, pela conta: ver calcular.txt.
// NÃO cobre: degraus, sapata e as mãos-francesas do trecho de cima (a de laje - 12 cm em todas) — ali o corpo passa pela borda;
// fechar esse trecho exige que o jogador ignore o colisor (código do jogo), fora desta tarefa.
// Rodar FORA do Play, na nossa vez (trava do Unity em nome de T26 ou RODADA):
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b26_escada/t26_escada_colisor.cs" 600            (só lista)
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b26_escada/t26_escada_colisor_aplicar.cs" 600    (grava)
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b26_escada/t26_escada_colisor_desfazer.cs" 600   (tira)
// O rs.sh não passa argumento: o modo é a constante MODO (este arquivo = "conferir"; _aplicar.cs e _desfazer.cs são cópias geradas por
// compilar.py). Só grava cena .../Gerado/Cidade/Setores/Perto_*; antes de salvar cada uma, escreve o caminho em
// rodada_b26_resultados/cenas_escada_a_gravar.txt e copia a cena e o .meta para rodada_b26_resultados/cenas_escada_antes/ (essas cenas
// ficam fora do git). Cena já aberta com alteração não salva de outra sessão NÃO é tocada. O desfazer remove só os filhos de nome
// "T26_ColisorEscada" cujo pai é Casa_*_EscadaMao_<id> (serve também para caixas deixadas pelo b20).
'''
t = CAB + t[t.index("using UnityEngine;"):]
t = troca(t, "rodada_b20_resultados/", "rodada_b26_resultados/")
t = troca(t, "TOL = 0.01f, BASE = 0.25f, ABAIXO_DA_LAJE = 0.05f;",
          "TOL = 0.01f, BASE = 0.25f, ABAIXO_DA_LAJE = 0.60f;   // 0,60 (era 0,05 no b20): abaixo do trecho em que o corpo passa a borda da laje")
t = troca(t, "atrás das laterais]: cenas", "atrás das laterais, até laje - {ABAIXO_DA_LAJE:0.00} m]: cenas")
gravar("t26_escada_colisor.cs", t)

# ------------------------------------------------------------------------------------------------ compilar
c = ler("b20_escada", "compilar.py")
c = troca(c, "T26 b20_escada: gera", "T26 b26_escada (cópia do b20_escada/compilar.py + o teste de subida): gera")
c = troca(c, 'prefix="t26_b20_escada_"', 'prefix="t26_b26_escada_"')
c = troca(c, "ARQS = [G1]", 'ARQS = [G1, os.path.join(AQUI, "t26_escada_subida.cs")]')
c = troca(c, 'ARQS.append(g)', 'ARQS.insert(len(ARQS) - 1, g)')
gravar("compilar.py", c)

# ------------------------------------------------------------------------------------------------ teste de subida
s = ler("b21", "t26_escada_subida.cs")
s = troca(s, u"// 24/11/2026 (T26 b21) — PROVA DE SUBIDA", u'''// 25/11/2026 (T26 b26_escada) — cópia do b21/t26_escada_subida.cs com a MEDIDA DE DISTÂNCIA refeita (esta versão NUNCA rodou no Unity).
// O QUE MUDOU: (1) a distância é a do VOLUME real da cápsula: segmento do eixo (centro ± (altura/2 - raio), valores lidos do
// CharacterController) x cada BoxCollider "T26_ColisorEscada", menos o raio — mínimo ao longo do eixo por busca ternária sobre
// BoxCollider.ClosestPoint (a distância de um ponto a um convexo é convexa ao longo de uma reta); o b21 só olhava 5 pontos do eixo;
// (2) TODA amostra (uma por quadro do editor, em todas as fases, teleportes do teste incluídos e rotulados) vai para
// escada_subida_<modo>_amostras.csv: id;fase;nome da fase;tempo de jogo;pés x;y;z;de lado;distância do eixo à parede;altura dos pés
// em relação à laje;controlador ligado;folga (m);  (3) PASSOU só com folga >= 2 cm (FOLGA_MIN) em todo o trajeto — no b21 bastava
// > 0;  (4) a linha da escada diz ONDE foi o mínimo (fase, posição, controlador ligado ou não) e o mínimo só com o controlador
// LIGADO. As colunas da linha "DADO;" são as mesmas (comparar.py não muda). Saídas em b26_escada/; fotos b26_<modo>_<id>_<fase>.png.
// No uso abaixo, onde está b21/ leia b26_escada/.
// ---- cabeçalho original do b21:
// 24/11/2026 (T26 b21) — PROVA DE SUBIDA''')
s = troca(s, 't26_pipa_parede/b21/";', 't26_pipa_parede/b26_escada/";')
s = troca(s, "const float FOLGA_TOPO = 0.10f, FOLGA_CHAO = 0.15f;",
          u"const float FOLGA_TOPO = 0.10f, FOLGA_CHAO = 0.15f;\n  /// <summary>Folga mínima (m) exigida entre o volume da cápsula e as caixas, em todo o trajeto.</summary>\n  const float FOLGA_MIN = 0.02f;")
s = troca(s, "static float y0, yMax, yTopo, yFim, tSub, tDesc, dist, saidaDesvio; static string nota;",
          "static float y0, yMax, yTopo, yFim, tSub, tDesc, dist, distLigado, saidaDesvio; static string nota, distOnde;\n"
          "  static readonly System.Text.StringBuilder amostras = new System.Text.StringBuilder(); static int nAmostras;")
a = s.index(u"  /// <summary>Menor distância (m) da cápsula do jogador às caixas"); b = s.index("  /// <summary>Foto de prova: corpo inteiro")
MEDIDA = u'''  /// <summary>Nome da fase do teste para a amostra; "borda" = o eixo já saiu da linha de subida (0,52 m da parede) rumo à laje.</summary>
  static string NomeFase(float parede) {
    switch (fase) {
      case 1: case 2: return "ao pé, parado (depois do teleporte do teste)";
      case 3: return "andando para a parede até engatar";
      case 4: return parede < 0.50f ? "saindo no topo (passando a borda)" : "subindo";
      case 5: case 6: return "em pé na laje";
      case 7: return "no vão do topo (depois do teleporte do teste), andando para a borda";
      case 8: return parede < 0.50f ? "entrando pelo topo (passando a borda)" : "descendo";
      default: return "fase " + fase;
    }
  }
  /// <summary>Folga (m) entre o VOLUME da cápsula do jogador e as caixas: menor distância do segmento do eixo a cada caixa, menos o
  /// raio. +infinito sem caixas. Negativo = a cápsula ocupa volume da caixa. Raio, altura e centro são os do CharacterController.</summary>
  static float Distancia() {
    float m = float.PositiveInfinity; if (caixas.Count == 0) return m;
    var c = j.transform.TransformPoint(cc.center); float meio = Mathf.Max(0f, cc.height * 0.5f - cc.radius);
    Vector3 p0 = c - Vector3.up * meio, p1 = c + Vector3.up * meio;
    foreach (var b in caixas) {
      if (b == null || !b.enabled || !b.gameObject.activeInHierarchy) continue;
      float lo = 0f, hi = 1f;
      for (int i = 0; i < 40; i++) {
        float m1 = lo + (hi - lo) / 3f, m2 = hi - (hi - lo) / 3f; Vector3 q1 = Vector3.Lerp(p0, p1, m1), q2 = Vector3.Lerp(p0, p1, m2);
        if ((b.ClosestPoint(q1) - q1).sqrMagnitude <= (b.ClosestPoint(q2) - q2).sqrMagnitude) hi = m2; else lo = m1;
      }
      var q = Vector3.Lerp(p0, p1, (lo + hi) * 0.5f); float d = (b.ClosestPoint(q) - q).magnitude;
      d = Mathf.Min(d, Mathf.Min((b.ClosestPoint(p0) - p0).magnitude, (b.ClosestPoint(p1) - p1).magnitude)) - cc.radius;
      if (d < m) m = d;
    }
    return m;
  }
  /// <summary>Uma amostra por quadro do editor: altura máxima, folga e a linha do .csv (posição, fase, folga).</summary>
  static void Acompanhar() {
    var p = j.transform.position; if (p.y > yMax) yMax = p.y; float d = Distancia();
    var r = p - e.Pe; r.y = 0f; float parede = Vector3.Dot(r, e.Normal), lado = Vector3.Dot(r, new Vector3(e.nz, 0f, -e.nx)); string nf = NomeFase(parede);
    if (d < dist) { dist = d; distOnde = $"{nf}; pés ({N(p.x)}; {N(p.y)}; {N(p.z)}), eixo a {N(parede)} m da parede, {N(lado)} m de lado, pés a {N(p.y - e.topo)} m da laje; controlador {(cc.enabled ? "LIGADO" : "desligado")}"; }
    if (cc.enabled && d < distLigado) distLigado = d;
    nAmostras++;
    amostras.Append(e.id).Append(';').Append(fase).Append(';').Append(nf).Append(';').Append(N(Time.time)).Append(';').Append(N(p.x)).Append(';').Append(N(p.y)).Append(';').Append(N(p.z)).Append(';')
      .Append(N(lado)).Append(';').Append(N(parede)).Append(';').Append(N(p.y - e.topo)).Append(';').Append(cc.enabled ? "sim" : "nao").Append(';').Append(float.IsInfinity(d) ? "" : N(d)).Append('\\n');
  }
'''
s = s[:a] + MEDIDA + s[b:]
s = troca(s, 'string f = $"b21_{modo}_{e.id}_{qual}.png";', 'string f = $"b26_{modo}_{e.id}_{qual}.png";')
s = troca(s, "dist = float.PositiveInfinity; saidaDesvio = float.NaN;",
          'dist = distLigado = float.PositiveInfinity; distOnde = ""; amostras.Length = 0; nAmostras = 0; saidaDesvio = float.NaN;')
s = troca(s, "bool tocou = caixas.Count > 0 && dist <= 0f;",
          u'bool tocou = caixas.Count > 0 && dist < FOLGA_MIN;   // b26: exige 2 cm de folga do volume da cápsula em todo o trajeto\n'
          u'    try { File.AppendAllText(DIR + "escada_subida_" + modo + "_amostras.csv", amostras.ToString()); } catch { }\n'
          u'    if (caixas.Count > 0) nota += $" FOLGA mínima {N(dist)} m (exigido >= {N(FOLGA_MIN)}) em: {distOnde}; mínima com o controlador LIGADO {(float.IsInfinity(distLigado) ? "sem amostra" : N(distLigado) + " m")}; {nAmostras} amostras; cápsula raio {N(cc.radius)}, altura {N(cc.height)}, centro y {N(cc.center.y)};";\n'
          u'    else nota += $" {nAmostras} amostras; cápsula raio {N(cc.radius)}, altura {N(cc.height)}, centro y {N(cc.center.y)};";')
s = troca(s, 'File.WriteAllText(DIR + "escada_subida_estado.txt", ""); File.WriteAllText(DIR + "escada_subida_" + modo + ".txt", "");',
          'File.WriteAllText(DIR + "escada_subida_estado.txt", ""); File.WriteAllText(DIR + "escada_subida_" + modo + ".txt", "");\n'
          '    File.WriteAllText(DIR + "escada_subida_" + modo + "_amostras.csv", "id;fase;nome_fase;tempo_jogo_s;pes_x;pes_y;pes_z;de_lado_m;eixo_a_parede_m;pes_menos_laje_m;controlador_ligado;folga_m\\n");')
s = troca(s, u'caixas {caixas.Count}, menor distância {(d == "" ? "sem caixas" : d + " m")}',
          u'caixas {caixas.Count}, menor folga do volume da cápsula {(d == "" ? "sem caixas" : d + " m")}')
gravar("t26_escada_subida.cs", s)
shutil.copyfile(os.path.join(PP, "b21", "comparar.py"), os.path.join(AQUI, "comparar.py"))
print("montado: t26_escada_colisor.cs, compilar.py, t26_escada_subida.cs, comparar.py")
