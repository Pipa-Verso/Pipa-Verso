using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
// 29/10 T30: tira do .bytes do AberturasInstanciadas as janelas/portas/vasos que ficaram NO AR (prédio antigo apagado, sem parede a <=0,6 m;
// vaso só se também não houver chão a <=0,25 m embaixo). Cópia do .bytes em tools/agentes_29-10/predios/antes antes. @ARG@ = simular|aplicar
public static class Script {
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    bool aplicar = "@ARG@" == "aplicar"; var I = System.Globalization.CultureInfo.InvariantCulture;
    var lista = System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/aberturas_flutuando.txt").Where(l => l.StartsWith("FLUTUA") && l.Contains("janela")).Select(l => { var a = l.Split('	')[4].Trim('(', ')').Replace(",", ".").Split(';'); return new Vector3(float.Parse(a[0], I), float.Parse(a[1], I), float.Parse(a[2], I)); }).ToList(); var res = new StringBuilder(); var log = new StringBuilder();
    foreach (var ai in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!ai.Dados) continue; var caminho = AssetDatabase.GetAssetPath(ai.Dados); var b = ai.Dados.bytes; int p = 0; int tot = 0, tir = 0; var saida = new List<byte>();
      for (int q = 0; q < ai.Pecas.Length && p < b.Length; q++) { int n = System.BitConverter.ToInt32(b, p); p += 4; var ficam = new List<byte[]>();
        var mb = ai.Pecas[q].Perto ? ai.Pecas[q].Perto.bounds : new Bounds(Vector3.zero, Vector3.one); string nome = ai.Pecas[q].Perto ? ai.Pecas[q].Perto.name : "?"; bool planta = nome.Contains("Planta") || nome.Contains("Vaso");
        for (int i = 0; i < n; i++) { var bloco = new byte[64]; System.Array.Copy(b, p, bloco, 0, 64); p += 64; tot++;
          var m = new Matrix4x4(); for (int k = 0; k < 16; k++) m[k / 4, k % 4] = System.BitConverter.ToSingle(bloco, k * 4);
          var c = m.MultiplyPoint3x4(mb.center); var e = m.lossyScale; float r = Mathf.Max(0.6f, 0.5f * Mathf.Min(Mathf.Abs(e.x * mb.size.x), Mathf.Abs(e.z * mb.size.z)) + 0.4f);
          bool semParede = Physics.OverlapSphere(c, r, MASK, QueryTriggerInteraction.Ignore).Length == 0;
          bool tira = semParede || (!planta && lista.Any(v => (v - c).sqrMagnitude < 0.0004f));
          if (tira && planta) { var pe = m.MultiplyPoint3x4(new Vector3(mb.center.x, mb.min.y, mb.center.z)); tira = !Physics.Raycast(pe + Vector3.up * 0.1f, Vector3.down, 0.35f, MASK, QueryTriggerInteraction.Ignore); }
          if (tira) { tir++; log.AppendLine($"TIRA\t{ai.name}\t{nome}\t({c.x:F2};{c.y:F2};{c.z:F2})"); continue; }
          ficam.Add(bloco); }
        saida.AddRange(System.BitConverter.GetBytes(ficam.Count)); foreach (var f in ficam) saida.AddRange(f); }
      while (p < b.Length) saida.Add(b[p++]);
      res.Append($"{ai.name}: {tot} -> tira {tir}; ");
      if (aplicar && tir > 0) { var abs = System.IO.Path.GetFullPath(caminho); var bk = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/antes/" + System.IO.Path.GetFileName(caminho) + ".antes_t30";
        if (!System.IO.File.Exists(bk)) System.IO.File.Copy(abs, bk); System.IO.File.WriteAllBytes(abs, saida.ToArray()); AssetDatabase.ImportAsset(caminho); ai.Carregar(); }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/aberturas_" + ("@ARG@") + ".txt", res + "\n" + log);
    return res.ToString();
  }
}
