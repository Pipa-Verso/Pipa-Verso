# Teste final, 2º Play: lugar cheio de moradores (para o guarda-chuva), empinadores ligados (IniciarLivre só em memória),
# pipa na Praça do Vento, detalhe dos pares de carros perto, foto do spray por trás do carro.
import os
p = r"D:/Pipa Verse/Pipa-Verse/tools/ue/rs/chuva_teste_final.cs"
s = open(p, encoding='utf-8').read()
s = s.replace('tools/chuva/teste_final/', 'tools/chuva/teste_final2/')

def R(a, b):
    global s
    assert a in s, a[:80]
    s = s.replace(a, b, 1)

# empinadores (missão em Livre, só em memória) + lugar cheio
R("""    Log($"início {System.DateTime.Now:HH:mm:ss} | missão fase={G(missao, "fase")} bloqueia={jogo.BloqueiaChuva} empinadores={praca?.Count}");""",
"""    if (praca == null || praca.Count == 0) { M(missao, "IniciarLivre"); yield return Esperar(4f); praca = G(missao, "praca_") as IList; }
    Log($"início {System.DateTime.Now:HH:mm:ss} | missão fase={G(missao, "fase")} bloqueia={jogo.BloqueiaChuva} empinadores={praca?.Count}");""")

R("""    // ================= 1. guarda-chuva nos moradores
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f); yield return Segurar(4f, Mathf.PI, 0.05f, 5f);""",
"""    // ================= 1. guarda-chuva nos moradores — no lugar mais cheio (célula de 40 m com mais moradores na rua)
    var celulas = new Dictionary<Vector2Int, (int n, Vector3 soma)>();
    foreach (var a in PipaVerse.GTA4.ControleMorador.Todos()) { if (a == null || !NaRua(a)) continue; var p0 = a.transform.position; var k = new Vector2Int(Mathf.FloorToInt(p0.x / 40f), Mathf.FloorToInt(p0.z / 40f));
      celulas.TryGetValue(k, out var v0); celulas[k] = (v0.n + 1, v0.soma + p0); }
    Vector3 cheio = rua; int nCheio = 0; foreach (var kv in celulas) if (kv.Value.n > nCheio) { nCheio = kv.Value.n; cheio = kv.Value.soma / kv.Value.n; }
    Log($"1. lugar mais cheio: {cheio} com {nCheio} moradores na célula de 40 m");
    Ir(cheio + new Vector3(2f, 0f, 2f)); yield return Segurar(5f, 0f, 0.05f, 5f);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f); yield return Segurar(4f, 0f, 0.05f, 5f);""")

# pares de carros: detalhe
R("""        for (int i = 0; i < ms.Count; i++) for (int j = i + 1; j < ms.Count; j++) if ((ms[i].transform.position - ms[j].transform.position).sqrMagnitude < 1.8f * 1.8f) sobrepostos++; }""",
"""        for (int i = 0; i < ms.Count; i++) for (int j = i + 1; j < ms.Count; j++) if ((ms[i].transform.position - ms[j].transform.position).sqrMagnitude < 1.8f * 1.8f) { sobrepostos++;
          if (pares.Count < 12) pares.Add($"{ms[i].name}({(float)(G(ms[i], "v") ?? 0f):0.0} m/s)×{ms[j].name}({(float)(G(ms[j], "v") ?? 0f):0.0} m/s) a {Vector3.Distance(ms[i].transform.position, ms[j].transform.position):0.00} m em {ms[i].transform.position} ângulo {Vector3.Angle(ms[i].transform.forward, ms[j].transform.forward):0}°"); } }""")
R("""    var vel = new List<float>(); int parados = 0, amostras = 0, sobrepostos = 0;""",
"""    var vel = new List<float>(); int parados = 0, amostras = 0, sobrepostos = 0; var pares = new List<string>();
    { var tc0 = PipaVerse.TrafegoCidade.Instancia; int s0 = 0; var l0 = new List<string>();
      if (tc0 != null) { var ms0 = tc0.Motoristas.Where(m => m != null && m.isActiveAndEnabled).ToList();
        for (int i = 0; i < ms0.Count; i++) for (int j = i + 1; j < ms0.Count; j++) if ((ms0[i].transform.position - ms0[j].transform.position).sqrMagnitude < 1.8f * 1.8f) { s0++; if (l0.Count < 6) l0.Add($"{ms0[i].name}×{ms0[j].name} {Vector3.Distance(ms0[i].transform.position, ms0[j].transform.position):0.00} m v={(float)(G(ms0[i], "v") ?? 0f):0.0}/{(float)(G(ms0[j], "v") ?? 0f):0.0}"); } }
      Log($"4. pares de carros a <1,8 m ANTES da tempestade (limpo, 1 amostra): {s0} | {string.Join(" ; ", l0)}"); }""")
R("""    Log($"5. BICHOS tempestade:""", """    foreach (var pr in pares) Log("   par: " + pr);
    Log($"5. BICHOS tempestade:""")
# spray: câmera atrás e acima do carro, no eixo da rua
R("""return (p - mm.transform.forward * 7f + mm.transform.right * 2.5f + Vector3.up * 1.6f, p); }, 0.6f); } }""",
"""return (p - mm.transform.forward * 6.5f + Vector3.up * 2.4f, p + mm.transform.forward * 2f); }, 0.6f); } }""")
# pipa na Praça do Vento
R("""    // ================= 7. pipa
    Ir(rua); yield return Segurar(1f, Mathf.PI, 0.1f, 5f);""",
"""    // ================= 7. pipa — na Praça do Vento (aberta, sem fiação)
    Vector3 pracaV = G(jogo, "praca") is Vector3 pv ? pv : new Vector3(775f, 0.4f, 36f);
    Ir(pracaV + Vector3.up * 0.3f); yield return Segurar(1.5f, Mathf.PI, 0.1f, 5f);""")
R("""  static IEnumerator Lancar(PipaVerse.Pipa pipa) {
    var j = jog; pipa.Lancar(j.PosicaoMao()); S(jogo, "empinando", true);
    for (int k = 0; k < 4 && pipa.state == PipaVerse.EstadoPipa.Voando; k++) { PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(0.5f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.2f); }
  }""",
"""  static IEnumerator Lancar(PipaVerse.Pipa pipa) {
    var j = jog;
    for (int tent = 0; tent < 3; tent++) {   // se a rajada derrubar, relança (como o jogador faria)
      if (pipa.state != PipaVerse.EstadoPipa.Voando) { pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f); pipa.Lancar(j.PosicaoMao()); S(jogo, "empinando", true); }
      for (int k = 0; k < 3 && pipa.state == PipaVerse.EstadoPipa.Voando; k++) { PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(0.4f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.2f); }
      yield return Esperar(1f);
      if (pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() > 5f) break; }
  }""")
open(p.replace('chuva_teste_final.cs', 'chuva_teste_final2.cs'), 'w', encoding='utf-8').write(s)
print('ok')
