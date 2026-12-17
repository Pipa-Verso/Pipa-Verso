# t23 rodada6 (avaliador Fase F, 13/11): gera tools/ue/rs/t23_prova6.cs (= rodada5 consertada) a partir do modelo do t18 (matprova3_modelo.cs).
# Prova SÓ o metal da Oficina_Quintal_G125 (metal_compr.mat = lâminas e parafuso da tesoura: blade small_7, blade big_6, screw bolt_3),
# que o Eduardo mandou deixar FOSCO em 13/11 (metálico 1 / liso 0,82 → metálico 0 / rough 0,6). A prova3 da Fase E não fotografou a peça.
# Antes de procurar a peça, teleporta o jogador para perto da Oficina_Quintal_G125 (o setor pode não estar carregado) e espera 5 s.
# Fotos de perto (1,5 m e 3 m: a tesoura é pequena). "antes" = valores antigos só na memória; "depois" = os gravados (0 / 0,6).
import os
aqui = os.path.dirname(os.path.abspath(__file__))
mod = open(os.path.join(aqui, "..", "..", "t18_casas_distancia", "rodada3", "matprova3_modelo.cs"), encoding="utf-8").read()
RS = r"D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
car = r'''  static readonly Dictionary<string, float[]> M = new Dictionary<string, float[]> {
    { "Assets/PipaVerse/Cenario/Casa/Comprimido/Oficina_Quintal_G125/metal_compr.mat", new[] { 1f, 0.18f, 0f, 0.6f } } };
  static readonly (string, string)[] ALVOS = { ("metal_G125", "metal_compr") };
  static readonly float[] DISTS = { 1.5f, 3f };
  static void Carregar() { mats.Clear(); foreach (var kv in M) { var m = AssetDatabase.LoadAssetAtPath<Material>(kv.Key); if (!m) { L("FALTA " + kv.Key); continue; }
      bool g = m.HasProperty("metallicFactor"); mats.Add(new Mat { m = m, pMet = g ? "metallicFactor" : "_Metallic", pRou = g ? "roughnessFactor" : "_Smoothness",
        met0 = kv.Value[0], rou0 = g ? kv.Value[1] : 1f - kv.Value[1], met1 = kv.Value[2], rou1 = g ? kv.Value[3] : 1f - kv.Value[3] }); } }
'''
ir = r'''    // rodada5: vai até a oficina G125 antes (setor pode estar descarregado)
    { var of = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(q => q.name == "Oficina_Quintal_G125");
      if (!of) { L("ABORTADO: Oficina_Quintal_G125 não está na cena carregada"); yield break; }
      var rs0 = of.GetComponentsInChildren<Renderer>(true); var bo = rs0.Length > 0 ? rs0[0].bounds : new Bounds(of.position, Vector3.zero); foreach (var rr in rs0) bo.Encapsulate(rr.bounds);
      var pe0 = bo.center + new Vector3(bo.extents.x + 2f, 30f, 0f);   /* ao lado da oficina, não no telhado */ if (Physics.Raycast(pe0, Vector3.down, out var h0g, 80f, MASK, QueryTriggerInteraction.Ignore)) pe0 = h0g.point + Vector3.up * 0.1f; else pe0 = bo.center;
      L($"oficina G125: caixa {bo.center:F1} tam {bo.size:F1}; jogador levado para {pe0:F1}"); jog.Teleportar(pe0);
      for (float tt = 0; tt < 5f; tt += Time.unscaledDeltaTime) yield return null; }
    // 1) quem usa o quê'''
s = mod.replace("@TOPICO@", "t23").replace("@DIR@", "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t23_texturas/").replace("@CARREGAR@", car)
assert "    // 1) quem usa o quê" in s
s = s.replace("    // 1) quem usa o quê", ir, 1)
s = s.replace('DIR + "prova3.txt"', 'DIR + "prova6.txt"').replace('$"fotos/prova3_{fase}_{n}.png"', '$"fotos/prova6_{fase}_{n}.png"')
s = s.replace("t23 prova3", "t23 prova6")
# rodada6 (avaliador Fase F): a rodada5 punha "// (depois do teleporte)" NO MEIO da linha do modelo, que continua com
# "var set = new HashSet<Material>(...)" -> o resto da linha virou comentário: CS0103 'set' não existe (2x) e, em cascata, CS0019
# ('==' entre method group e int em cand.Count == 0, porque o Where(...) com 'set' não resolve). Tirado: o teleporte já vem antes
# do "// 1) quem usa o quê", então o FindObjectsByType do modelo já roda depois dele.
assert "var set = new HashSet<Material>" in s
open(RS + "t23_prova6.cs", "w", encoding="utf-8", newline="\n").write(s)
print("ok:", RS + "t23_prova6.cs")
