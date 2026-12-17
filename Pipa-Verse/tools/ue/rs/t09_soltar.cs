// t09 (12/11/2026): em Play, repete no editor o que a BUILD faz em StreamingSetores.SoltarModelosDoJogo (#if !UNITY_EDITOR)
// só para o prefab do cachorro (Jogo.cachorro): Resources.UnloadAsset nas malhas e texturas dele. Diz quantas soltou.
using UnityEngine; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var pf = j.cachorro?.prefab; if (pf == null) return "sem cachorro";
    int nm = 0, nt = 0; var ids = new List<int>(); string s = "";
    foreach (var r in pf.GetComponentsInChildren<Renderer>(true)) {
      var mm = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
      foreach (var m in r.sharedMaterials) { if (m == null) continue; m.GetTexturePropertyNameIDs(ids);
        foreach (var id in ids) { var t = m.GetTexture(id); if (t != null) { s += " " + t.name; Resources.UnloadAsset(t); nt++; } } }
      if (mm != null) { Resources.UnloadAsset(mm); nm++; s += " malha " + mm.name; }
    }
    return $"soltou {nm} malhas, {nt} texturas:{s}";
  }
}
