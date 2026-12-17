// Item 12 (11/11/2026, Eduardo: "as portas das lojas ficam SEMPRE abertas; o jogador entra andando").
// Reelo Pipas, Reelo Wear e Barbearia da Quebrada: as folhas da porta dupla de vidro (L.vitrine da lib das fachadas, aprovada no
// Blender) estão fundidas na malha SM_Facade_*. Este script, FORA do Play:
//  1. tira os triângulos das duas folhas da malha da fachada (malha nova em Shared/MalhasCortadas; a original fica intacta);
//  2. cria cada folha como objeto próprio, a MESMA geometria, girada 90° para dentro da loja em volta da dobradiça (lado de fora
//     do vão), encostada logo atrás do montante — sem entrar no caixilho; colisor de caixa na folha (nada atravessa o vidro);
//  3. abre o vão no colisor da frente (Collider_Frente_Vidro): esquerda + direita + bandeira em cima da porta;
//  4. salva a cena (só se ela não tinha mudança de outro).
// Modo em tools/ue/i12_modo.txt: "simular" (só conta) ou "aplicar".
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const float E = 0.05f, P = 0.06f;
  const string PASTA = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
    var modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/i12_modo.txt").Trim();
    bool aplicar = modo == "aplicar";
    var cena = EditorSceneManager.GetActiveScene();
    if (cena.isDirty) return "ABORTADO: cena com mudança não salva (de outro agente?)";
    var sb = new StringBuilder($"modo {modo}\n");
    var lojas = new (string n, string raiz, float d0, float d1, float yv)[] {
      ("pipas", "PF_Shop_ReeloPipas", 25.15f, 26.85f, 55.1f), ("roupas", "PF_Shop_ReeloWear", 14.15f, 15.85f, 55.1f), ("barbearia", "PF_Shop_BarbeariaDaQuebrada", 39.32f, 40.23f, 55.09f) };
    var rs = Resources.FindObjectsOfTypeAll<MeshRenderer>().Where(r => r.gameObject.scene == cena).ToList();
    foreach (var L in lojas) {
      var raiz = rs.Select(r => r.transform).Select(t => { while (t != null && t.name != L.raiz) t = t.parent; return t; }).FirstOrDefault(t => t != null);
      if (raiz == null) { sb.AppendLine($"{L.n}: raiz {L.raiz} não achada"); continue; }
      if (raiz.Find("Porta_Folha_0_aberta") != null) { sb.AppendLine($"{L.n}: já aplicado"); continue; }
      float xm = (L.d0 + L.d1) / 2f;
      var reg = new[] { (L.d0 + 0.02f, xm), (xm, L.d1 - 0.02f) };
      bool Na(Vector3 w, int k) => w.x > reg[k].Item1 && w.x < reg[k].Item2 && w.y > 0.075f && w.y < 2.055f && w.z > L.yv - 0.055f && w.z < L.yv + 0.075f;
      var folhas = new List<(Vector3 w, Vector3 n, Vector2 uv, int sub)>[] { new List<(Vector3, Vector3, Vector2, int)>(), new List<(Vector3, Vector3, Vector2, int)>() };
      var folhaMats = new List<Material>[] { new List<Material>(), new List<Material>() };
      MeshRenderer fachada = null;
      foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true)) {
        var mf = r.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null; if (m == null) continue;
        var v = m.vertices; var nr = m.normals; var uv = m.uv; var tr = r.transform;
        var w = v.Select(p => tr.TransformPoint(p)).ToArray();
        var novasTris = new List<int[]>(); int tirados = 0;
        var tiradosPorFolha = new int[2];
        for (int s = 0; s < m.subMeshCount; s++) {
          var t = m.GetTriangles(s); var fica = new List<int>();
          for (int i = 0; i < t.Length; i += 3) {
            int k = -1;
            for (int q = 0; q < 2; q++) if (Na(w[t[i]], q) && Na(w[t[i + 1]], q) && Na(w[t[i + 2]], q)) k = q;
            if (k < 0) { fica.Add(t[i]); fica.Add(t[i + 1]); fica.Add(t[i + 2]); continue; }
            tirados++; tiradosPorFolha[k]++;
            var mat = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)];
            int si = folhaMats[k].IndexOf(mat); if (si < 0) { folhaMats[k].Add(mat); si = folhaMats[k].Count - 1; }
            for (int j = 0; j < 3; j++) { int a = t[i + j]; folhas[k].Add((w[a], nr.Length > a ? tr.TransformDirection(nr[a]) : Vector3.up, uv.Length > a ? uv[a] : Vector2.zero, si)); }
          }
          novasTris.Add(fica.ToArray());
        }
        if (tirados == 0) continue;
        sb.AppendLine($"{L.n}: {Cam(tr)} malha {m.name}: tira {tirados} tri (folha0 {tiradosPorFolha[0]}, folha1 {tiradosPorFolha[1]})");
        fachada = r;
        if (!aplicar) continue;
        var nova = Object.Instantiate(m); nova.name = m.name + "_sem_folhas";
        for (int s = 0; s < novasTris.Count; s++) nova.SetTriangles(novasTris[s], s);
        nova.RecalculateBounds();
        if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Environment/Shops/Shared", "MalhasCortadas");
        AssetDatabase.CreateAsset(nova, $"{PASTA}/i12_{L.n}_{m.name}_sem_folhas.asset");
        Undo.RecordObject(mf, "i12"); mf.sharedMesh = nova; EditorUtility.SetDirty(mf);
        var mc = r.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == m) { mc.sharedMesh = nova; EditorUtility.SetDirty(mc); }
      }
      if (fachada == null) { sb.AppendLine($"{L.n}: nenhum triângulo de folha achado"); continue; }
      for (int k = 0; k < 2; k++) {
        var f = folhas[k]; if (f.Count == 0) continue;
        var mn = new Vector3(f.Min(a => a.w.x), f.Min(a => a.w.y), f.Min(a => a.w.z)); var mx = new Vector3(f.Max(a => a.w.x), f.Max(a => a.w.y), f.Max(a => a.w.z));
        sb.AppendLine($"  folha{k}: {f.Count / 3} tri, caixa {mn.ToString("F3")}..{mx.ToString("F3")}, {folhaMats[k].Count} materiais");
        // dobradiça (fechada): lado de fora do vão, no eixo do vidro; aberta: logo atrás do montante, girada 90° para dentro
        var H = new Vector3(k == 0 ? L.d0 + E / 2f : L.d1 - E / 2f, 0f, L.yv - P / 2f);
        var H2 = new Vector3(k == 0 ? L.d0 + 0.05f : L.d1 - 0.05f, 0f, L.yv - 0.08f);
        var R = Quaternion.Euler(0f, k == 0 ? 90f : -90f, 0f);
        // conferência: aberta, nada passa da linha do caixilho (z ≤ yv − P) nem do montante
        float zMax = f.Max(a => (H2 + R * (a.w - H)).z), xIn = k == 0 ? f.Min(a => (H2 + R * (a.w - H)).x) : f.Max(a => (H2 + R * (a.w - H)).x);
        float zMin = f.Min(a => (H2 + R * (a.w - H)).z);
        sb.AppendLine($"  folha{k} aberta: z {zMin:F3}..{zMax:F3} (caixilho em {L.yv - P:F3}), face junto ao montante x {xIn:F3} (montante até {(k == 0 ? L.d0 + E / 2f : L.d1 - E / 2f):F3})");
        if (!aplicar) continue;
        var go = new GameObject($"Porta_Folha_{k}_aberta", typeof(MeshFilter), typeof(MeshRenderer));
        go.layer = fachada.gameObject.layer;
        go.transform.SetParent(raiz, false); go.transform.position = H2; go.transform.rotation = R;
        var mesh = new Mesh { name = $"i12_{L.n}_folha_{k}" };
        mesh.SetVertices(f.Select(a => a.w - H).ToList()); mesh.SetNormals(f.Select(a => a.n).ToList()); mesh.SetUVs(0, f.Select(a => a.uv).ToList());
        mesh.subMeshCount = folhaMats[k].Count;
        for (int s = 0; s < folhaMats[k].Count; s++) { var idx = new List<int>(); for (int i = 0; i < f.Count; i++) if (f[i].sub == s) idx.Add(i); mesh.SetTriangles(idx, s); }
        mesh.RecalculateBounds(); mesh.RecalculateTangents();
        AssetDatabase.CreateAsset(mesh, $"{PASTA}/i12_{L.n}_folha_{k}.asset");
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterials = folhaMats[k].ToArray(); mr.shadowCastingMode = fachada.shadowCastingMode; mr.receiveShadows = fachada.receiveShadows;
        var bc = go.AddComponent<BoxCollider>(); bc.center = mesh.bounds.center; bc.size = mesh.bounds.size;
        GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(fachada.gameObject));
        var lg = fachada.GetComponentInParent<LODGroup>(true);
        if (lg != null) { var lods = lg.GetLODs(); for (int i = 0; i < lods.Length; i++) if (lods[i].renderers.Contains(fachada)) lods[i].renderers = lods[i].renderers.Concat(new Renderer[] { mr }).ToArray(); lg.SetLODs(lods); EditorUtility.SetDirty(lg); }
        Undo.RegisterCreatedObjectUndo(go, "i12");
      }
      // colisor da frente: abre o vão da porta
      foreach (var bc in raiz.GetComponentsInChildren<BoxCollider>(true)) {
        if (bc.name.StartsWith("Porta_Folha")) continue;
        var t = bc.transform; var c = t.TransformPoint(bc.center); var h = Vector3.Scale(bc.size, t.lossyScale) * 0.5f;
        if (!(c.x - h.x < L.d0 && c.x + h.x > L.d1 && c.y - h.y < 1f && c.y + h.y > 1f && Mathf.Abs(c.z - L.yv) < 0.4f)) continue;
        if (Quaternion.Angle(t.rotation, Quaternion.identity) > 0.5f || (t.lossyScale - Vector3.one).magnitude > 0.01f) { sb.AppendLine($"  colisor {Cam(t)} girado/escalado: NÃO mexido"); continue; }
        float x0 = c.x - h.x, x1 = c.x + h.x, y0 = c.y - h.y, y1 = c.y + h.y, z0 = c.z - h.z, z1 = c.z + h.z;
        sb.AppendLine($"  colisor {Cam(t)} x {x0:F2}..{x1:F2} y {y0:F2}..{y1:F2} z {z0:F2}..{z1:F2} → vão {L.d0:F2}..{L.d1:F2} até 2,05 m");
        if (!aplicar) continue;
        void Caixa(BoxCollider alvo, float a0, float a1, float b0, float b1) { alvo.center = t.InverseTransformPoint(new Vector3((a0 + a1) / 2f, (b0 + b1) / 2f, (z0 + z1) / 2f)); alvo.size = new Vector3(a1 - a0, b1 - b0, z1 - z0); EditorUtility.SetDirty(alvo); }
        Undo.RecordObject(bc, "i12");
        Caixa(bc, x0, L.d0, y0, y1);
        foreach (var (nome, a0, a1, b0, b1) in new[] { ("direita", L.d1, x1, y0, y1), ("sobre_porta", L.d0, L.d1, 2.05f, y1) }) {
          if (b1 - b0 < 0.02f) continue;
          var g = new GameObject(bc.name + "_" + nome); g.layer = bc.gameObject.layer; g.transform.SetParent(t, false);
          GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(bc.gameObject));
          Caixa(g.AddComponent<BoxCollider>(), a0, a1, b0, b1); Undo.RegisterCreatedObjectUndo(g, "i12");
        }
      }
    }
    if (aplicar) { AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); sb.AppendLine("cena salva"); }
    return sb.ToString();
  }
  static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
