// [20/10/2026] T1 — rampa de garagem da G131 (casa do jogador), pedido do Eduardo: guia rebaixada na largura do portão
// (vão x −40,86..−38,51), rampa da soleira (0,02) sobe à calçada (0,16) e desce até o asfalto (0,03), como a da mecânica;
// mesmo material/UV da calçada (Rua_Calcada, mundo/2), transição lateral suave de 0,8 m (smoothstep), colisor, sem fresta.
// Faz: (1) tira de Calcadas (malha atual, cópia nova Calcadas_T1r) os triângulos de cima e o meio-fio na faixa da rampa;
// (2) tira de Objeto_4_Pedras as pedras inteiras (ilhas) no trecho; (3) cria MalhaViaria/Rampa_G131_T1 (topo em grade de 0,1 m +
// meio-fio novo onde a borda fica acima do asfalto + laterais sobre a grama). ARG medir|aplicar. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const float XC0 = -41.2f, XC1 = -38.2f, BL = 0.8f, Z0 = 55.1f, ZS = 55.5f, YS = 0.16f, YR = 0.03f;
  static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var log = new System.Text.StringBuilder();
    var mv = GameObject.Find("ReeloCityBairros/MalhaViaria").transform; var calc = mv.Find("Calcadas").gameObject; var cmr = calc.GetComponent<MeshRenderer>(); var cm = calc.GetComponent<MeshFilter>().sharedMesh;
    var matC = cmr.sharedMaterials.First(x => x && x.name == "Rua_Calcada"); var matM = cmr.sharedMaterials.First(x => x && x.name.StartsWith("Meio_fio"));
    // borda do asfalto (z) no meio do portão
    float zr = float.NaN; for (float z = 57.8f; z < 59.2f; z += 0.01f) { var h = Physics.RaycastAll(new Vector3(-39.7f, 1, z), Vector3.down, 2).OrderByDescending(q => q.point.y).FirstOrDefault(); if (h.collider && h.collider.name == "Asfalto") { zr = z; break; } }
    if (float.IsNaN(zr)) return "ERRO: borda do asfalto não achada"; log.Append($"borda do asfalto z={zr:F2}; ");
    float XA = XC0 - BL, XB = XC1 + BL;
    float Perfil(float z) { if (z <= Z0) return YR; if (z < Z0 + 0.8f) return Mathf.Lerp(YR, YS, Smooth((z - Z0) / 0.8f)); float zd = zr - 1.2f; if (z < zd) return YS; return Mathf.Lerp(YS, YR, Smooth((z - zd) / 1.2f)); }
    float H(float x, float z) { float p = Perfil(z); if (x >= XC0 && x <= XC1) return p; if (z < ZS - 0.005f) return p; float t = x < XC0 ? (XC0 - x) / BL : (x - XC1) / BL; return Mathf.Lerp(p, YS, Smooth(t)); }
    // (1) Calcadas
    var V = cm.vertices; var M = calc.transform.localToWorldMatrix; bool Dentro(Vector3 w) => w.x > XA && w.x < XB && w.z > ZS - 0.05f && w.z < zr + 0.08f;
    var nova = Object.Instantiate(cm); nova.name = "Calcadas_T1r"; int tirT = 0, tirM = 0; float xmin = XA, xmax = XB;
    for (int s = 0; s < cm.subMeshCount; s++) { var t = cm.GetTriangles(s); var l = new List<int>(t.Length); bool meio = cmr.sharedMaterials[s] == matM;
      for (int i = 0; i < t.Length; i += 3) { var a = M.MultiplyPoint3x4(V[t[i]]); var b = M.MultiplyPoint3x4(V[t[i + 1]]); var c = M.MultiplyPoint3x4(V[t[i + 2]]);
        bool tira; if (!meio) tira = Dentro(a) || Dentro(b) || Dentro(c) || Dentro((a + b + c) / 3); else { var cc = (a + b + c) / 3; tira = cc.x > XA - 0.05f && cc.x < XB + 0.05f && Mathf.Abs(cc.z - zr) < 0.15f; }
        if (tira && !meio) { var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude > 1e-12f && n.normalized.y < 0.85f) tira = false; }
        if (tira) { if (meio) tirM++; else { tirT++; xmin = Mathf.Min(xmin, a.x, b.x, c.x); xmax = Mathf.Max(xmax, a.x, b.x, c.x); } continue; }
        l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); }
      nova.SetTriangles(l, s, false); }
    log.Append($"Calcadas: topo tirado {tirT} tri, meio-fio tirado {tirM} tri, buraco x {xmin:F2}..{xmax:F2}; ");
    // (2) Objeto_4_Pedras: ilhas com centro no trecho
    var ped = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); Mesh pedN = null;
    if (ped) { var pm = ped.GetComponent<MeshFilter>().sharedMesh; var PV = pm.vertices; var PM = ped.transform.localToWorldMatrix; var par = Enumerable.Range(0, PV.Length).ToArray();
      int R(int a) { while (par[a] != a) a = par[a] = par[par[a]]; return a; }
      for (int s = 0; s < pm.subMeshCount; s++) { var t = pm.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { par[R(t[i])] = R(t[i + 1]); par[R(t[i + 1])] = R(t[i + 2]); } }
      var soma = new Dictionary<int, Vector3>(); var cnt = new Dictionary<int, int>(); for (int i = 0; i < PV.Length; i++) { int r = R(i); var w = PM.MultiplyPoint3x4(PV[i]); soma[r] = (soma.TryGetValue(r, out var q) ? q : Vector3.zero) + w; cnt[r] = (cnt.TryGetValue(r, out var n) ? n : 0) + 1; }
      var fora = new HashSet<int>(soma.Keys.Where(r => { var c = soma[r] / cnt[r]; return c.x > XA && c.x < XB && c.z > ZS && c.z < zr + 0.3f; }));
      pedN = Object.Instantiate(pm); pedN.name = pm.name + "_T1r"; int tp = 0;
      for (int s = 0; s < pm.subMeshCount; s++) { var t = pm.GetTriangles(s); var l = new List<int>(); for (int i = 0; i < t.Length; i += 3) { if (fora.Contains(R(t[i]))) { tp++; continue; } l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); } pedN.SetTriangles(l, s, false); }
      log.Append($"Objeto_4_Pedras: ilhas {soma.Count}, {fora.Count} pedras ({tp} tri) tiradas; "); }
    // (3) rampa
    xmin = Mathf.Min(xmin, XA); xmax = Mathf.Max(xmax, XB);
    var VT = new List<Vector3>(); var TT = new List<int>(); var VM = new List<Vector3>(); var TM = new List<int>();
    var xs = new List<float>(); for (float x = xmin; x < xmax - 1e-3f; x += 0.1f) xs.Add(x); xs.Add(xmax); foreach (var xk in new[] { XA, XC0, XC1, XB }) if (!xs.Any(q => Mathf.Abs(q - xk) < 0.02f)) xs.Add(xk); xs.Sort();
    var zs = new List<float>(); for (float z = Z0; z < zr - 1e-3f; z += 0.1f) zs.Add(z); zs.Add(zr); foreach (var zk in new[] { ZS }) if (!zs.Any(q => Mathf.Abs(q - zk) < 0.02f)) zs.Add(zk); zs.Sort();
    float maxInc = 0; string ondeInc = "";
    for (int i = 0; i + 1 < xs.Count; i++) for (int j = 0; j + 1 < zs.Count; j++) { float xa = xs[i], xb = xs[i + 1], za = zs[j], zb = zs[j + 1]; float xm = (xa + xb) / 2;
        if (zb <= ZS + 1e-3f && (xm < XC0 || xm > XC1)) continue; // antes da calçada só o miolo (sobre a grama)
        int b0 = VT.Count; VT.Add(new Vector3(xa, H(xa, za), za)); VT.Add(new Vector3(xa, H(xa, zb), zb)); VT.Add(new Vector3(xb, H(xb, zb), zb)); VT.Add(new Vector3(xb, H(xb, za), za));
        TT.AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 }); if (zb - za > 0.05f) { float inc = Mathf.Abs(VT[b0 + 1].y - VT[b0].y) / (zb - za); if (inc > maxInc) { maxInc = inc; ondeInc = $"x {xa:F2} z {za:F2}..{zb:F2} y {VT[b0].y:F3}->{VT[b0 + 1].y:F3}"; } } }
    void Face(Vector3 a, Vector3 b, float yb, Vector3 fora) { if (Mathf.Max(a.y, b.y) - yb < 0.003f) return; int b0 = VM.Count; VM.Add(a); VM.Add(b); VM.Add(new Vector3(b.x, yb, b.z)); VM.Add(new Vector3(a.x, yb, a.z));
      var n = Vector3.Cross(VM[b0 + 1] - VM[b0], VM[b0 + 2] - VM[b0]); if (Vector3.Dot(n, fora) > 0) TM.AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 }); else TM.AddRange(new[] { b0, b0 + 2, b0 + 1, b0, b0 + 3, b0 + 2 }); }
    for (int i = 0; i + 1 < xs.Count; i++) Face(new Vector3(xs[i], H(xs[i], zr), zr), new Vector3(xs[i + 1], H(xs[i + 1], zr), zr), YR, Vector3.forward); // meio-fio para a rua
    for (int j = 0; j + 1 < zs.Count && zs[j + 1] <= ZS + 1e-3f; j++) { // laterais e frente do miolo sobre a grama
      Face(new Vector3(XC0, H(XC0, zs[j]), zs[j]), new Vector3(XC0, H(XC0, zs[j + 1]), zs[j + 1]), -0.10f, Vector3.left); Face(new Vector3(XC1, H(XC1, zs[j]), zs[j]), new Vector3(XC1, H(XC1, zs[j + 1]), zs[j + 1]), -0.10f, Vector3.right); }
    for (int i = 0; i + 1 < xs.Count; i++) if (xs[i] < XC0 - 1e-3f || xs[i + 1] > XC1 + 1e-3f) Face(new Vector3(xs[i], YS, ZS), new Vector3(xs[i + 1], YS, ZS), -0.10f, Vector3.back); // borda da calçada fora do miolo
    log.Append($"rampa: {TT.Count / 3} tri (grade 0,1 m), inclinação máx {maxInc * 100:F0}% ({ondeInc}), meio-fio/laterais {TM.Count / 3} tri; ");
    if (ARG != "aplicar") return "MEDIR: " + log;
    const string P = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/";
    Mesh Grava(Mesh m) { string p = P + m.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p)) AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m; }
    nova.RecalculateBounds(); Grava(nova); calc.GetComponent<MeshFilter>().sharedMesh = nova; var cc2 = calc.GetComponent<MeshCollider>(); if (cc2) cc2.sharedMesh = nova; EditorUtility.SetDirty(calc);
    if (pedN) { pedN.RecalculateBounds(); Grava(pedN); ped.GetComponent<MeshFilter>().sharedMesh = pedN; var pc = ped.GetComponent<MeshCollider>(); if (pc) pc.sharedMesh = pedN; EditorUtility.SetDirty(ped); }
    var velho = mv.Find("Rampa_G131_T1"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var rm = new Mesh { name = "Rampa_G131_T1" }; var allV = VT.Concat(VM).ToList(); rm.SetVertices(allV); rm.subMeshCount = 2; rm.SetTriangles(TT, 0); rm.SetTriangles(TM.Select(i => i + VT.Count).ToList(), 1);
    rm.SetUVs(0, allV.Select((v, i) => i < VT.Count ? new Vector2(v.x * 0.5f, v.z * 0.5f) : new Vector2((v.x + v.z) * 0.5f, v.y * 0.5f)).ToList()); rm.RecalculateNormals(); rm.RecalculateBounds(); rm.RecalculateTangents(); Grava(rm);
    var go = new GameObject("Rampa_G131_T1"); go.transform.SetParent(mv, false); GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(calc)); go.layer = calc.layer;
    go.AddComponent<MeshFilter>().sharedMesh = rm; go.AddComponent<MeshRenderer>().sharedMaterials = new[] { matC, matM }; go.AddComponent<MeshCollider>().sharedMesh = rm;
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(go.scene);
    return "APLICADO: " + log + " salva=" + EditorSceneManager.SaveScene(go.scene); } }
