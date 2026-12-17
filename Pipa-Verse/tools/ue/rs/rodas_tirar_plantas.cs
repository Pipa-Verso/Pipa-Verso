// 17/10/2026 (lojas_rodas): tira das AberturasInstanciadas as plantas/janelas que ficaram nas frentes das lojas novas com a base
// abaixo da calçada (zona antiga começava 0,2 m abaixo do piso). Backup .bak_rodas2. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
  var sb = new StringBuilder(); var lojas = new List<Transform>();
  foreach (Transform pf in GameObject.Find("Lojas_Rodas").transform) if (pf.name.StartsWith("PF_")) lojas.Add(pf);
  foreach (var ab in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
    string cam = AssetDatabase.GetAssetPath(ab.Dados); var b = ab.Dados.bytes; int p = 0, tirados = 0; var saida = new MemoryStream(); var w = new BinaryWriter(saida);
    for (int q = 0; q < ab.Pecas.Length && p < b.Length; q++) { int n = System.BitConverter.ToInt32(b, p); p += 4; var fica = new List<byte[]>();
      for (int i = 0; i < n; i++) { var bloco = new byte[64]; System.Array.Copy(b, p, bloco, 0, 64);
        var pos = new Vector3(System.BitConverter.ToSingle(b, p + 12), System.BitConverter.ToSingle(b, p + 28), System.BitConverter.ToSingle(b, p + 44)); p += 64;
        bool sai = false;
        foreach (var pf in lojas) { var l = pf.InverseTransformPoint(pos); bool pista = pf.name.StartsWith("PF_pista");
          if (pista ? (Mathf.Abs(l.x) < 17f && Mathf.Abs(l.z) < 12f && l.y > -2f && l.y < 8f) : (Mathf.Abs(l.x) < 5.3f && l.z > -4.2f && l.z < 3.8f && l.y > -1.5f && l.y < 6.2f)) sai = true; }
        if (sai) { tirados++; sb.AppendLine($"  {ab.name} '{ab.Pecas[q].Perto?.name}' em {pos}"); } else fica.Add(bloco); }
      w.Write(fica.Count); foreach (var f in fica) w.Write(f); }
    if (p < b.Length) w.Write(b, p, b.Length - p);
    if (tirados > 0) { var full = Path.GetFullPath(cam); if (!File.Exists(full + ".bak_rodas2")) File.Copy(full, full + ".bak_rodas2"); File.WriteAllBytes(full, saida.ToArray()); AssetDatabase.ImportAsset(cam); ab.Carregar(); }
    sb.AppendLine($"{ab.name}: {tirados} tiradas");
  }
  var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
  return sb.ToString();
} }
