// T04 v5 (26/10): sobra do muro ANTIGO dentro da malha combinada Vila_Patamares_pedra (inst24_1): caixa de pedra x 21,80..22,20,
// z 20..24, y 3,00..4,30, no canto noroeste do campinho. O topo dela (y 4,30) fica no MESMO plano da capa nova (z-fighting = manchas no
// canto) e a face oeste (x 21,80) sai 9,5 cm para fora do muro de 0,30 m. Apaga SÓ os triângulos dessa caixa que ficam acima do chão
// (y > 3,01); o piso (y 3,00) fica. Confere se há piso embaixo da faixa que a caixa ocupava fora do muro. ARG: simular | aplicar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "aplicar";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: play/compilando";
    var sb = new System.Text.StringBuilder();
    var go = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n"); var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
    if (AssetDatabase.GetAssetPath(m) != "Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Patamares_pedra.asset" || go.transform.position != Vector3.zero || go.transform.lossyScale != Vector3.one) return "ABORTADO: malha/transform inesperado";
    var v = m.vertices; var t = m.triangles; var caixa = new Bounds(); caixa.SetMinMax(new Vector3(21.799f, 2.999f, 19.999f), new Vector3(22.201f, 4.301f, 24.001f));
    var fica = new List<int>(); int tira = 0; int piso = 0;
    for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i + 1]]; var c = v[t[i + 2]];
      bool dentro = caixa.Contains(a) && caixa.Contains(b) && caixa.Contains(c); bool acima = Mathf.Max(a.y, Mathf.Max(b.y, c.y)) > 3.01f;
      if (dentro && acima) { tira++; sb.AppendLine($"  apaga {a:F3} {b:F3} {c:F3}"); continue; }
      if (dentro) piso++;
      fica.Add(t[i]); fica.Add(t[i + 1]); fica.Add(t[i + 2]); }
    // piso por baixo da faixa x 21,80..21,895 (fora do muro novo): triângulo de y≈3 que contenha o ponto (sem contar a caixa apagada)
    string pisoTxt = "";
    foreach (float z in new[] { 20.2f, 22f, 23.8f }) { var p = new Vector2(21.85f, z); bool achou = false;
      for (int i = 0; i < fica.Count && !achou; i += 3) { var a = v[fica[i]]; var b = v[fica[i + 1]]; var c = v[fica[i + 2]]; if (Mathf.Abs(a.y - 3f) > 0.02f || Mathf.Abs(b.y - 3f) > 0.02f || Mathf.Abs(c.y - 3f) > 0.02f) continue;
        var A = new Vector2(a.x, a.z); var B = new Vector2(b.x, b.z); var C = new Vector2(c.x, c.z);
        float d1 = (p.x - B.x) * (A.y - B.y) - (A.x - B.x) * (p.y - B.y), d2 = (p.x - C.x) * (B.y - C.y) - (B.x - C.x) * (p.y - C.y), d3 = (p.x - A.x) * (C.y - A.y) - (C.x - A.x) * (p.y - A.y);
        if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0))) achou = true; }
      pisoTxt += $" (21,85; {z}) {(achou ? "tem piso" : "SEM PISO")}"; }
    sb.Insert(0, $"Vila_Patamares_pedra: {t.Length / 3} triângulos; apagar {tira} (caixa velha acima do chão); piso dentro da caixa mantido: {piso}; piso fora do muro:{pisoTxt}\n");
    if (tira == 0 || tira > 16) return "ABORTADO: esperava 1..16 triângulos\n" + sb;
    if (pisoTxt.Contains("SEM PISO")) return "ABORTADO: ficaria buraco no piso\n" + sb;
    if (ARG != "aplicar") return "SIMULADO\n" + sb;
    m.SetTriangles(fica, 0); m.RecalculateBounds(); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
    var mc = go.GetComponent<MeshCollider>(); mc.sharedMesh = null; mc.sharedMesh = m;   // refaz o colisor com a malha nova
    EditorSceneManager.MarkSceneDirty(go.scene); bool ok = EditorSceneManager.SaveScene(go.scene);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(go.scene.path)), @"--- !u!115 ").Count;
    sb.AppendLine($"APLICADO: {m.triangles.Length / 3} triângulos agora; cena salva={ok}; !u!115={u115}");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/v5_bloco_velho.txt", sb.ToString());
    return sb.ToString();
  }
}
