// t09 (12/11/2026): em Play, cópia fiel de StreamingSetores.SoltarModelosDoJogo JÁ CORRIGIDO (sem o Jogo.cachorro) — no editor o
// original não compila (#if !UNITY_EDITOR). Solta as malhas/texturas sem uso de jogaveis + acessórios, como a build faz.
using UnityEngine; using System.Collections.Generic;
public static class Script {
  static Mesh MF(Renderer r) { var f = r.GetComponent<MeshFilter>(); return f != null ? f.sharedMesh : null; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem jogo";
    var prefabs = new List<GameObject>();
    if (jogo.jogaveis != null) foreach (var j in jogo.jogaveis) if (j != null && j.prefab != null) prefabs.Add(j.prefab);
    if (jogo.acessorios != null) foreach (var a in jogo.acessorios) if (a != null && a.prefab != null) prefabs.Add(a.prefab);
    var malhas = new HashSet<Mesh>(); var texs = new HashSet<Texture>(); var ids = new List<int>();
    void Texturas(Renderer r, HashSet<Texture> em) { foreach (var m in r.sharedMaterials) { if (m == null) continue; m.GetTexturePropertyNameIDs(ids);
        foreach (var id in ids) { var t = m.GetTexture(id); if (t != null && !(t is RenderTexture)) em.Add(t); } } }
    foreach (var pf in prefabs) foreach (var r in pf.GetComponentsInChildren<Renderer>(true)) {
      var mm = r is SkinnedMeshRenderer sk ? sk.sharedMesh : MF(r); if (mm != null) malhas.Add(mm); Texturas(r, texs); }
    var usoM = new HashSet<Mesh>(); var usoT = new HashSet<Texture>();
    foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>()) { if (r == null || !r.gameObject.scene.IsValid()) continue;
      var mm = r is SkinnedMeshRenderer sk ? sk.sharedMesh : MF(r); if (mm != null && malhas.Contains(mm)) usoM.Add(mm); Texturas(r, usoT); }
    int nm = 0, nt = 0; bool tocouCao = false; var cao = jogo.cachorro?.prefab;
    var caoTex = new HashSet<Texture>(); if (cao != null) foreach (var r in cao.GetComponentsInChildren<Renderer>(true)) Texturas(r, caoTex);
    foreach (var m in malhas) if (!usoM.Contains(m)) { Resources.UnloadAsset(m); nm++; }
    foreach (var t in texs) if (!usoT.Contains(t)) { if (caoTex.Contains(t)) tocouCao = true; Resources.UnloadAsset(t); nt++; }
    return $"soltou {nm} malhas, {nt} texturas (jogaveis/acessórios); textura do cachorro solta={tocouCao}";
  }
}
