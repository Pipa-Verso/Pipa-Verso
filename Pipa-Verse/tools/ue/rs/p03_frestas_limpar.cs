// 24/11/2026 (P03): tira do "Preenchimento_frestas" (piso que tapa as frestas entre ruas/calçadas, gerado em 29/10 pelo R2/T18)
// as RIPAS FANTASMAS dos bancos: triângulos com material de banco (Madeira_clara, Madeira_clara.001, Metal_preto.001) que o
// gerador copiou do assento/encosto dos bancos da época. No jogo eles aparecem como ripas cruzadas/encosto torto em cima dos bancos
// (fotos do Eduardo) e como ripas soltas onde não há banco; o colisor do mesmo piso também tinha essas ripas (sólidos invisíveis).
// Faz (fora do Play): (1) malha de origem MalhasCortadas/Preenchimento_frestas_t18.asset: submalhas 15, 29 e 31 ficam vazias
// (os materiais continuam alinhados); (2) os pedaços por célula Gerado/PisosCelula/<guid>_*: as mesmas submalhas vazias;
// (3) os colisores (Otimizado/ColisaoO12A/873dc…_4300000 da cena-fonte e Gerado/ColisorSo/afa76…_col do núcleo gerado): tira os
// triângulos cujo centro coincide (≤ 2 cm) com o de uma ripa tirada. Relatório em tools/pedidos_2026-11-23/p03_bancos/frestas_limpar.txt.
// Modo "@MODO@": "medir" só conta; "aplicar" grava. Cópia de antes em tools/pedidos_2026-11-23/p03_bancos/antes/frestas_2026-11-24/.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string MODO = "@MODO@";
  const string SRC = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset";
  static readonly int[] SUBS = { 15, 29, 31 };   // Madeira_clara, Metal_preto.001, Madeira_clara.001 (ordem do MeshRenderer da cena)
  static void Legivel(Mesh m, bool sim) { using (var so = new SerializedObject(m)) { var p = so.FindProperty("m_IsReadable"); if (p != null && p.boolValue != sim) { p.boolValue = sim; so.ApplyModifiedPropertiesWithoutUndo(); } } }
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (EditorApplication.isPlaying) return "em Play";
    bool aplicar = MODO == "aplicar";
    var sb = new StringBuilder($"P03 frestas ({MODO}) {System.DateTime.Now:dd/MM HH:mm}\n");
    var src = AssetDatabase.LoadAssetAtPath<Mesh>(SRC);
    if (src == null || src.subMeshCount != 38) return "malha de origem não confere: " + (src ? src.subMeshCount.ToString() : "null");
    bool r0 = src.isReadable; Legivel(src, true);
    var v = src.vertices; var centros = new HashSet<Vector3Int>(); int nTri = 0;
    System.Func<Vector3, Vector3Int> K = c => new Vector3Int(Mathf.RoundToInt(c.x * 50), Mathf.RoundToInt(c.y * 50), Mathf.RoundToInt(c.z * 50));   // 2 cm
    foreach (int s in SUBS) { var t = src.GetTriangles(s); nTri += t.Length / 3;
      for (int k = 0; k < t.Length; k += 3) { var c = (v[t[k]] + v[t[k + 1]] + v[t[k + 2]]) / 3f; centros.Add(K(c)); } }
    sb.AppendLine($"origem: {nTri} triângulos de ripa (submalhas {string.Join(",", SUBS)}) de {src.triangles.Length / 3}");
    if (aplicar) { foreach (int s in SUBS) src.SetTriangles(new int[0], s, false); EditorUtility.SetDirty(src); }
    Legivel(src, r0);
    // pedaços por célula
    int pecas = 0, triPecas = 0;
    foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/PipaVerse/Gerado/PisosCelula" })) {
      var p = AssetDatabase.GUIDToAssetPath(guid); if (!System.IO.Path.GetFileName(p).StartsWith("5d6ff9339af4b7c42a7567a5c0678aba_")) continue;
      var m = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (m == null || m.subMeshCount != 38) { sb.AppendLine("pedaço fora do padrão: " + p); continue; }
      bool r = m.isReadable; Legivel(m, true); int n = 0;
      foreach (int s in SUBS) n += m.GetTriangles(s).Length / 3;
      if (n > 0) { pecas++; triPecas += n; if (aplicar) { foreach (int s in SUBS) m.SetTriangles(new int[0], s, false); EditorUtility.SetDirty(m); } }
      Legivel(m, r);
    }
    sb.AppendLine($"pedaços por célula com ripa: {pecas} ({triPecas} triângulos)");
    // colisores
    foreach (var cp in new[] { "Assets/PipaVerse/Otimizado/ColisaoO12A/873dc4b21f01d4446b9d96d82b70fcb0_4300000.asset", "Assets/PipaVerse/Gerado/ColisorSo/afa7614b0f8153746be30a22b90080fb_4300000_col.asset" }) {
      var m = AssetDatabase.LoadAssetAtPath<Mesh>(cp); if (m == null) { sb.AppendLine("colisor não achado: " + cp); continue; }
      bool r = m.isReadable; Legivel(m, true); var cv = m.vertices; int tirados = 0, total = 0;
      for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); var nt = new List<int>(t.Length); total += t.Length / 3;
        for (int k = 0; k < t.Length; k += 3) { var c = (cv[t[k]] + cv[t[k + 1]] + cv[t[k + 2]]) / 3f;
          if (centros.Contains(K(c))) { tirados++; continue; } nt.Add(t[k]); nt.Add(t[k + 1]); nt.Add(t[k + 2]); }
        if (aplicar && tirados > 0) m.SetTriangles(nt, s, false); }
      if (aplicar && tirados > 0) EditorUtility.SetDirty(m);
      Legivel(m, r);
      sb.AppendLine($"colisor {System.IO.Path.GetFileName(cp)}: {tirados} triângulos de ripa de {total}");
    }
    if (aplicar) AssetDatabase.SaveAssets();
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p03_bancos/frestas_limpar.txt", sb.ToString());
    return sb.ToString().Replace("\n", " | ");
  }
}
