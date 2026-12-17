// t05 (12/11/2026) — Eduardo: "Precisa fechar o muro desse bloco, esse muro é onde fica a parte mais alta da vila, precisa só fechar
// esse buraco ai." FORA do Play. Não pega nem solta a .trava_unity (o coordenador já está com ela).
// Causa: a malha combinada dos patamares da Vila (Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Patamares_pedra.asset, objeto
// ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n) tem o bloco do patamar 13 (x -40..40, z -110..-79,4,
// 13 m de altura) com topo, laterais x=±40 e fundo z=-79,4 — mas SEM a face da frente em z=-110 (a que dá para a avenida do norte, com
// canteiro). Da avenida se via o "vazio de dentro do bloco" (a face z=-79,5 do patamar 9, 30 m para trás). Nunca existiu (HEAD também não).
// Conserto: acrescenta SÓ essa face (x -40..40, y 0..13, normal -z) na mesma malha — mesmo material (pedra), mesmo mapeamento de UV
// (u = x, v = y, como as outras faces voltadas para -z), tangente (1,0,0,-1) igual à face z=-79,5; dividida em x=38,456 para casar com o
// vértice que já existe na aresta do topo (sem fresta em T). O MeshCollider usa a mesma malha → colisão junto.
// Mede ANTES e DEPOIS com raios só contra esse colisor, numa volta inteira em volta da Vila (todas as faces externas dos patamares).
// ARG: simular (só mede e diz o que faria) | aplicar (acrescenta, salva a malha e a cena, mede de novo). Idempotente.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string ARG = "aplicar";
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string MALHA = "Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Patamares_pedra.asset";
  const string OBJ = "ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n";
  const string OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t05_muro/";
  const float ZF = -110f, XA = -40f, XB = 40f, TOPO = 13f;

  static Transform Achar(UnityEngine.SceneManagement.Scene cena, string caminho) {
    var p = caminho.Split('/'); var raiz = cena.GetRootGameObjects().FirstOrDefault(g => g.name == p[0]); if (raiz == null) return null;
    var t = raiz.transform; for (int i = 1; i < p.Length && t != null; i++) t = t.Find(p[i]); return t;
  }

  // Volta em volta da Vila: raios horizontais de fora para dentro, só contra o colisor dos patamares; cada raio tem que bater na face
  // externa esperada (± 5 cm). Devolve "batidas/total" e lista os furos.
  static string Volta(MeshCollider mc, StringBuilder log, string rot) {
    int ok = 0, tot = 0; var furos = new List<string>();
    System.Action<Vector3, Vector3, float, string> R = (o, d, esperado, lado) => {
      tot++; bool hit = mc.Raycast(new Ray(o, d), out var h, 400f);
      float coord = Mathf.Abs(d.z) > 0.5f ? h.point.z : h.point.x;
      if (hit && Mathf.Abs(coord - esperado) < 0.05f) ok++; else furos.Add($"{lado} o={o:F1} {(hit ? $"bateu em {h.point:F2}" : "não bateu")}");
    };
    // patamares (medidos na própria malha): 13 = x -40..40, z -110..-79,4 | 9 = z -79,5..-46 | 6 = z -46..8 (x<12) ou -46..-14 (x>12) | 3 = até z 43
    for (float x = -84.75f; x <= 84.76f; x += 0.5f) {
      bool bloco = x > XA && x < XB;
      float hmax = bloco ? TOPO : 9f, alvo = bloco ? ZF : -79.5f;
      for (float y = 0.25f; y < hmax - 0.05f; y += 0.5f) R(new Vector3(x, y, -140f), Vector3.forward, alvo, bloco ? "NORTE_bloco13" : "NORTE_patamar9");
      // do sul para o norte: cada degrau dos patamares (frente de cada nível) na altura em que ele aparece
      for (float y = 0.25f; y < 13f - 0.05f; y += 0.5f) {
        float a = y < 3f ? 43f : y < 6f ? (x < 12f ? 8f : -14f) : y < 9f ? -46f : (bloco ? -79.4f : float.NaN);
        if (!float.IsNaN(a)) R(new Vector3(x, y, 70f), Vector3.back, a, "SUL_degrau" + (y < 3f ? "3" : y < 6f ? "6" : y < 9f ? "9" : "13"));
      }
    }
    for (float z = -109.75f; z <= 42.76f; z += 0.5f) {
      bool bloco = z < -79.5f;
      float hL = bloco ? TOPO : z < -46f ? 9f : z < -14f ? 6f : 3f;     // lado x=+85
      float hO = bloco ? TOPO : z < -46f ? 9f : z < 8f ? 6f : 3f;       // lado x=-85
      for (float y = 0.25f; y < hL - 0.05f; y += 0.5f) R(new Vector3(120f, y, z), Vector3.left, bloco ? XB : 85f, bloco ? "X+_bloco13" : "X+_vila");
      for (float y = 0.25f; y < hO - 0.05f; y += 0.5f) R(new Vector3(-120f, y, z), Vector3.right, bloco ? XA : -85f, bloco ? "X-_bloco13" : "X-_vila");
      if (z > -14f && z < 8f) for (float y = 3.25f; y < 6f - 0.05f; y += 0.5f) R(new Vector3(120f, y, z), Vector3.left, 12f, "X+_degrau6_x12");
    }
    log.AppendLine($"[{rot}] volta em volta da Vila: {ok}/{tot} raios bateram na face externa; furos {furos.Count}");
    foreach (var g in furos.GroupBy(f => f.Split(' ')[0])) log.AppendLine($"   {g.Key}: {g.Count()} furos, ex.: {string.Join(" | ", g.Take(3))}");
    return $"{ok}/{tot}";
  }

  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: play/compilando";
    var sb = new StringBuilder(); sb.AppendLine($"t05_muro_apl {ARG} {System.DateTime.Now:HH:mm:ss}");
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(CENA); bool ja = cena.IsValid() && cena.isLoaded;
    if (ja && cena.isDirty && ARG == "aplicar") return "ABORTADO: ReeloCity aberta com mudança não salva de outro";
    if (!ja) cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Additive);
    string res;
    try {
      var t = Achar(cena, OBJ); if (t == null) return "ABORTADO: não achei " + OBJ;
      var mf = t.GetComponent<MeshFilter>(); var mc = t.GetComponent<MeshCollider>(); var m = mf ? mf.sharedMesh : null;
      if (m == null || AssetDatabase.GetAssetPath(m) != MALHA || mc == null || mc.sharedMesh != m) return "ABORTADO: malha/colisor inesperado";
      if (t.position != Vector3.zero || t.rotation != Quaternion.identity || t.lossyScale != Vector3.one) return "ABORTADO: transform não é identidade";
      if (m.subMeshCount != 1) return "ABORTADO: subMeshCount " + m.subMeshCount;
      Physics.SyncTransforms();
      var v = m.vertices; var tri = m.triangles;
      int jaTem = 0; for (int i = 0; i < tri.Length; i += 3) if (Mathf.Abs(v[tri[i]].z - ZF) < 0.01f && Mathf.Abs(v[tri[i + 1]].z - ZF) < 0.01f && Mathf.Abs(v[tri[i + 2]].z - ZF) < 0.01f) jaTem++;
      sb.AppendLine($"malha {MALHA}: {v.Length} vértices, {tri.Length / 3} triângulos; triângulos já em z=-110: {jaTem}");
      // vértices que já existem na aresta da face (para não deixar T): x de todos os vértices em z=-110, entre -40 e 40
      var xs = v.Where(p => Mathf.Abs(p.z - ZF) < 0.01f && p.x > XA - 0.01f && p.x < XB + 0.01f).Select(p => Mathf.Round(p.x * 1000f) / 1000f).Distinct().OrderBy(x => x).ToList();
      if (xs.Count == 0 || xs[0] > XA + 0.01f) xs.Insert(0, XA); if (xs[xs.Count - 1] < XB - 0.01f) xs.Add(XB);
      sb.AppendLine("cortes em x da face nova: " + string.Join(", ", xs.Select(x => x.ToString("F3"))));
      string antes = Volta(mc, sb, "ANTES");
      if (jaTem > 0) { res = $"já fechado ({jaTem} triângulos em z=-110), nada a fazer; volta {antes}"; sb.AppendLine(res); }
      else if (ARG != "aplicar") { res = $"SIMULADO: acrescentaria {(xs.Count - 1) * 2} triângulos / {xs.Count * 2} vértices na face z=-110; volta antes {antes}"; sb.AppendLine(res); }
      else {
        var nV = new List<Vector3>(v); var nN = new List<Vector3>(m.normals); var nT = new List<Vector4>(m.tangents); var nU = new List<Vector2>(); m.GetUVs(0, nU);
        if (nN.Count != v.Length || nT.Count != v.Length || nU.Count != v.Length) return "ABORTADO: canais incompletos";
        int b0 = nV.Count; var novos = new List<int>(tri);
        foreach (var x in xs) foreach (var y in new[] { 0f, TOPO }) { nV.Add(new Vector3(x, y, ZF)); nN.Add(Vector3.back); nT.Add(new Vector4(1, 0, 0, -1)); nU.Add(new Vector2(x, y)); }
        for (int i = 0; i < xs.Count - 1; i++) {
          int A = b0 + i * 2, B = A + 1, C = A + 2, D = A + 3;   // A=(xa,0) B=(xa,13) C=(xb,0) D=(xb,13) — mesma ordem da face z=-79,5 (normal -z)
          novos.AddRange(new[] { B, D, A, A, D, C });
        }
        if (nV.Count > 65535) return "ABORTADO: passaria de 65535 vértices";
        m.SetVertices(nV); m.SetNormals(nN); m.SetTangents(nT); m.SetUVs(0, nU); m.SetTriangles(novos, 0); m.RecalculateBounds();
        EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m);
        mc.sharedMesh = null; mc.sharedMesh = m; Physics.SyncTransforms();
        // conferência da face nova: normal geométrica de cada triângulo novo tem que ser -z
        int certos = 0; for (int i = tri.Length; i < novos.Count; i += 3) { var n = Vector3.Cross(nV[novos[i + 1]] - nV[novos[i]], nV[novos[i + 2]] - nV[novos[i]]).normalized; if (Vector3.Dot(n, Vector3.back) > 0.99f) certos++; }
        sb.AppendLine($"acrescentados {nV.Count - b0} vértices e {(novos.Count - tri.Length) / 3} triângulos (normal -z conferida em {certos})");
        string depois = Volta(mc, sb, "DEPOIS");
        EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
        res = $"APLICADO: face z=-110 fechada ({(novos.Count - tri.Length) / 3} triângulos, normais ok {certos}); volta antes {antes} depois {depois}; cena salva {salvo}";
        sb.AppendLine(res);
      }
    } finally {
      System.IO.File.WriteAllText(OUT + "apl_" + ARG + ".txt", sb.ToString());
      if (!ja) EditorSceneManager.CloseScene(cena, true);
    }
    return res;
  }
}
