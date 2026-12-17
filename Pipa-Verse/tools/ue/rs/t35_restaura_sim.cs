// t35 (12/11/2026) — Eduardo: "Tem essa cerca aí mas tá faltando coisa embaixo dela." (laje de terra da Laje Nova, balaustrada no ar)
// CAUSA: tools/ue/rs/r1_trocar.cs (21/10) lia os DELTA_*.bin como DESLOCAMENTO e somava à posição, mas preparar_unity.py grava neles a
// POSIÇÃO FINAL no mundo (V0 + D). Resultado: Laje_Principal_Base (o bloco da laje: piso de terra + muro de 3,5 m embaixo da cerca),
// Laje_Caixa_e_Floreiras, Postes_ornamentais e Bandeirinhas_Patio foram parar a quilômetros dali (bounds x -1400.., z 4800..).
// CONSERTO: põe cada vértice na posição final gravada no DELTA (mundo -> local do objeto). Mesmos vértices/UV/normais/materiais.
// ARG: simular | aplicar. Backup dos .asset em tools/agentes_12-11/t35_cerca/antes/.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "simular";
  const string UB = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/saida/unity/";
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play";
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity");
    if (!cena.isLoaded) cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive);
    bool aplicar = ARG == "aplicar"; var rel = new List<string>();
    foreach (var n in new[] { "Laje_Principal_Base", "Laje_Caixa_e_Floreiras", "Postes_ornamentais", "Bandeirinhas_Patio" }) {
      var go = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/" + n); if (!go) { rel.Add("sem " + n); continue; }
      var t = go.transform; var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var V = m.vertices;
      Vector3[] F;
      using (var b = new BinaryReader(File.OpenRead(UB + "DELTA_Bairro_LajeNova__" + n + ".bin"))) {
        int k = b.ReadInt32(); if (k != V.Length) { rel.Add($"{n}: nº de vértices {V.Length} != delta {k} — NÃO mexi"); continue; }
        F = new Vector3[k]; for (int i = 0; i < k; i++) F[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle()); }
      var antes = go.GetComponent<Renderer>().bounds; var L = new Vector3[V.Length]; float mx = 0;
      for (int i = 0; i < V.Length; i++) { L[i] = t.InverseTransformPoint(F[i]); mx = Mathf.Max(mx, (L[i] - V[i]).magnitude); }
      var bb = new Bounds(F[0], Vector3.zero); foreach (var p in F) bb.Encapsulate(p);
      rel.Add($"{n}: {V.Length} vért, antes {antes.min:F1}..{antes.max:F1} -> depois {bb.min:F2}..{bb.max:F2} (maior correção {mx:F0} m) asset {AssetDatabase.GetAssetPath(m)}");
      if (!aplicar) continue;
      m.vertices = L; m.RecalculateBounds(); EditorUtility.SetDirty(m);
      var mc = go.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; EditorUtility.SetDirty(mc); }
    }
    if (aplicar) { AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); rel.Add("salvo"); }
    var txt = string.Join("\n", rel); File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/restaura_" + ARG + ".txt", txt);
    return txt.Replace("\n", " | ");
  }
}
