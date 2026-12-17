// 06/12/2026 — item 6 (manchas na camisa na bike). NÃO RODAR sem o coordenador (relay: bash tools/rs.sh camisa_medir.cs 600).
// Fora do Play. Monta um avatar masculino com cada camisa candidata, põe cada clipe de bike (nome com bike/pedal/bmx) em 5
// tempos e mede, para cada vértice de PELE que ficou visível (triângulos da malha recortada), a distância com sinal até o
// tecido ao longo da normal da pele: d > 0 = pele por baixo do tecido (ok), d < 0 = pele POR FORA do tecido (mancha).
// Grava tools/pedidos_2026-12-06/correcoes_2005/f_camisa/medida_camisa.txt (costas = atrás do peito; braço = osso do braço).
using System.Collections.Generic; using System.Linq; using System.Text; using UnityEngine; using UnityEditor;
using PipaVerse.AvatarProprio;
public static class Script {
  static readonly string[] Pecas = { "ReeloWear/Moletom_M3", "ReeloWear/Moletom_M4", "WardrobeGear/91562e80731c78cc", "WardrobeGear/b7a46051fd012ecf" };
  public static string Run() {
    var sb = new StringBuilder("camisa_medir " + System.DateTime.Now + "\n");
    var clipes = AssetDatabase.FindAssets("t:AnimationClip").Select(AssetDatabase.GUIDToAssetPath)
      .Where(p => p.Contains("/PipaVerse/") && (p.ToLower().Contains("bike") || p.ToLower().Contains("pedal") || p.ToLower().Contains("bmx")))
      .SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>()).Where(c => !c.name.StartsWith("__preview")).Take(6).ToList();
    sb.AppendLine("clipes: " + string.Join(", ", clipes.Select(c => c.name)));
    bool trasAntes = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
    try {
      foreach (var id in Pecas) {
        var ficha = MontadorAvatar.Escrever(new[] { MontadorAvatar.IdBaseFeminina, MontadorAvatar.IdOlhos, MontadorAvatar.IdMasculino, id },
          new Dictionary<string, Color>(), new Dictionary<string, float>(), "Male", "");
        var av = MontadorAvatar.Montar(ficha, "medir_camisa");
        if (av == null) { sb.AppendLine(id + ": montar falhou"); continue; }
        try {
          var am = av.GetComponent<AvatarMontado>();
          var anim = av.GetComponentInChildren<Animator>();
          var pele = am.papeis.Where(kv => kv.Value == "pele" && kv.Key is SkinnedMeshRenderer).Select(kv => (SkinnedMeshRenderer)kv.Key).ToList();
          var tecido = am.pecaDe.Where(kv => kv.Value.id == id && kv.Key is SkinnedMeshRenderer).Select(kv => (SkinnedMeshRenderer)kv.Key).ToList();
          Transform peito = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Chest) : null;
          foreach (var clip in clipes.DefaultIfEmpty(null)) for (int q = 0; q < (clip ? 5 : 1); q++) {
            if (clip) clip.SampleAnimation(av, clip.length * q / 5f);
            var cols = new List<GameObject>(); var temp = new List<Mesh>();
            foreach (var t in tecido) { var m = new Mesh(); temp.Add(m); t.BakeMesh(m, true);
              var g = new GameObject("col_tecido") { hideFlags = HideFlags.HideAndDontSave }; g.transform.SetPositionAndRotation(t.transform.position, t.transform.rotation);
              g.AddComponent<MeshCollider>().sharedMesh = m; cols.Add(g); }
            Physics.SyncTransforms();
            int fora = 0, total = 0, foraCostas = 0, foraBraco = 0; var ds = new List<float>();
            foreach (var p in pele) {
              var m = new Mesh(); temp.Add(m); p.BakeMesh(m, true);
              var mat = p.transform.localToWorldMatrix; var v = m.vertices; var n = m.normals; var usados = new HashSet<int>(p.sharedMesh.triangles);
              foreach (int i in usados) {
                var pw = mat.MultiplyPoint3x4(v[i]); var nw = mat.MultiplyVector(n[i]).normalized;
                if (!Physics.Raycast(pw - nw * 0.03f, nw, out var h, 0.09f)) continue;   // sem tecido perto: pele descoberta
                if (!cols.Any(c => c.GetComponent<Collider>() == h.collider)) continue;
                float d = h.distance - 0.03f; total++; ds.Add(d);
                if (d < 0f) { fora++;
                  if (peito && Vector3.Dot(pw - peito.position, av.transform.forward) < -0.03f) foraCostas++;
                  else if (peito && Mathf.Abs(Vector3.Dot(pw - peito.position, av.transform.right)) > 0.12f) foraBraco++; }
              }
            }
            ds.Sort();
            string P(float f) => ds.Count == 0 ? "-" : (ds[Mathf.Clamp((int)(f * ds.Count), 0, ds.Count - 1)] * 1000f).ToString("0.0");
            sb.AppendLine($"{id} | {(clip ? clip.name + " t=" + q + "/5" : "parado")} | pele sob tecido={total} FORA={fora} (costas {foraCostas}, braço {foraBraco}) | d mm p1={P(0.01f)} p5={P(0.05f)} p50={P(0.5f)}");
            foreach (var g in cols) Object.DestroyImmediate(g); foreach (var m in temp) Object.DestroyImmediate(m);
          }
        } finally { Object.DestroyImmediate(av); }
      }
    } finally { Physics.queriesHitBackfaces = trasAntes; }
    var arq = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/f_camisa/medida_camisa.txt";
    System.IO.File.WriteAllText(arq, sb.ToString());
    return sb.ToString();
  }
}
