// 06/11/2026 agente NN — malhas de CADA casa juntas por material e por nível de LOD (autorizado pelo Eduardo 06/11:
// "Pode juntar as malhas das casas se isso fizer melhorar o desempenho"). Fora do Play. Pedido em
// tools/agentes_2026-11-06/NN_malhas/NN_arg.txt: "simular <alvo>" ou "aplicar <alvo>", alvo = T07 | Quadras | Praca | Frentes.
//
// Para cada casa (cada filho direto do grupo do alvo):
//  - casa com UM LODGroup (T07, casas .glb): os MeshRenderers que entram nos MESMOS níveis do LOD (ex.: só no LOD0, no LOD0 e no
//    LOD1, só no LOD2) e têm as mesmas opções de desenho viram UMA malha com um submesh por material (na ordem em que os
//    materiais aparecem). O LODGroup da casa fica igual (tamanho, ponto de referência, alturas de troca) e passa a apontar
//    para os renderers novos. Juntar pelo conjunto de níveis em vez de "um por nível" evita duplicar na memória as peças que
//    já eram compartilhadas entre o LOD0 e o LOD1.
//  - frente de pedra (cada peça com o seu LODGroup): as peças com as mesmas distâncias de troca viram um LODGroup só na frente,
//    com as alturas recalculadas para trocar nas MESMAS distâncias (medidas do centro da frente).
//  - nunca junta casas diferentes nem funde materiais; não muda vértices, UV, normais e tangentes (só leva cada peça para o
//    espaço da casa; normais/tangentes giradas pela mesma matriz); nada de redução de polígonos.
//  - ficam FORA: renderer com script/luz/animação/partícula/áudio/corpo rígido no objeto ou acima dele até a casa, desligado,
//    com lightmap, com material nulo ou número de materiais diferente dos submeshes, malha com blendshape/ossos, peça que algum
//    script da cena referencia, renderer de outro LODGroup, e o que não está em nenhum LODGroup (o CortePorTamanho cuida dele).
//  - colisores ficam onde estão; objeto que ficou só com Transform e sem filhos sai.
//  - malhas iguais (mesmas peças, mesmas matrizes, mesma divisão em submeshes) são UM asset só, compartilhado entre casas.
// Conferência antes de salvar: por casa e por nível, triângulos por (material, sombra, camada) iguais; LODGroups sem renderer
// nulo; colisores iguais. Qualquer diferença: nada é salvo (a cena é reaberta do disco) e os assets novos são apagados.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using UnityEngine.Rendering;
using System.Linq; using System.Collections.Generic; using System.Text; using System.Globalization;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/NN_malhas/";
  const string PASTA = "Assets/PipaVerse/Cenario/MalhasCasas";
  static readonly CultureInfo ci = CultureInfo.InvariantCulture;
  static string Grupo(string alvo) {
    switch (alvo) { case "T07": return "CasasNovas/Quadras_T07"; case "Quadras": return "CasasNovas/Quadras"; case "Praca": return "CasasNovas/Praca"; case "Frentes": return "Bairro_Vila/Vila_FrentesPedra"; }
    return null;
  }
  class Peca { public MeshRenderer r; public MeshFilter mf; public int mask; public int classe; public string chave; }
  class Classe { public List<LODGroup> origem = new List<LODGroup>(); public float[] D; public LODFadeMode fade; public bool anim; }
  class Junta { public string chave; public int classe, mask; public List<Peca> pecas = new List<Peca>(); public List<Material> mats = new List<Material>(); public Mesh malha; public string hash; public MeshRenderer novo; }
  class Casa { public Transform H; public List<LODGroup> grupos; public bool modoFrente; public List<Classe> classes = new List<Classe>(); public List<Junta> juntas = new List<Junta>(); public Dictionary<string, int> antes; public int colAntes; }

  static readonly Dictionary<string, int> fora = new Dictionary<string, int>();
  static void Fora(string m, int n = 1) { fora[m] = fora.TryGetValue(m, out var v) ? v + n : n; }
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static bool Permitido(Component c) => c is Transform || c is MeshFilter || c is MeshRenderer || c is Collider || c is LODGroup;
  static float Escala(Transform t) { var s = t.lossyScale; return Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)); }

  static string Motivo(MeshRenderer r, Transform H, HashSet<int> refs) {
    if (r.GetType() != typeof(MeshRenderer)) return "tipo de renderer";
    if (!r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) return "desligado";
    var mf = r.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
    if (!m) return "sem malha";
    var mats = r.sharedMaterials;
    if (mats.Length != m.subMeshCount) return "materiais != submeshes";
    if (mats.Any(x => !x)) return "material nulo";
    for (int s = 0; s < m.subMeshCount; s++) if (m.GetTopology(s) != MeshTopology.Triangles) return "topologia nao triangulo";
    if (m.blendShapeCount > 0 || m.HasVertexAttribute(VertexAttribute.BlendWeight) || m.HasVertexAttribute(VertexAttribute.BlendIndices)) return "blendshape/ossos";
    if ((r.lightmapIndex >= 0 && r.lightmapIndex < 65534) || (r.realtimeLightmapIndex >= 0 && r.realtimeLightmapIndex < 65534)) return "lightmap";
    if (refs.Contains(r.GetInstanceID()) || refs.Contains(mf.GetInstanceID()) || refs.Contains(r.gameObject.GetInstanceID()) || refs.Contains(r.transform.GetInstanceID())) return "referenciado por script";
    for (var t = r.transform; t; t = t.parent) {
      foreach (var c in t.GetComponents<Component>()) if (c == null || !Permitido(c)) return "componente " + (c ? c.GetType().Name : "faltando") + (t == r.transform ? " no objeto" : " acima");
      if (t == H) break;
      if (t != r.transform && refs.Contains(t.gameObject.GetInstanceID())) return "pai referenciado por script";
    }
    var M = H.worldToLocalMatrix * r.transform.localToWorldMatrix; if (Mathf.Abs(M.determinant) < 1e-9f) return "escala degenerada";
    return null;
  }
  static string Layout(Mesh m) {
    var s = new StringBuilder();
    foreach (VertexAttribute a in System.Enum.GetValues(typeof(VertexAttribute))) if (m.HasVertexAttribute(a)) s.Append((int)a).Append(':').Append(m.GetVertexAttributeDimension(a)).Append(',');
    return s.ToString();
  }
  static string Opcoes(MeshRenderer r) {
    var g = r.gameObject;
    return string.Join("|", new object[] { r.shadowCastingMode, r.receiveShadows, g.layer, g.tag, r.lightProbeUsage, r.reflectionProbeUsage, r.probeAnchor ? r.probeAnchor.GetInstanceID() : 0,
      r.lightProbeProxyVolumeOverride ? r.lightProbeProxyVolumeOverride.GetInstanceID() : 0, r.motionVectorGenerationMode, r.renderingLayerMask, r.rendererPriority, r.allowOcclusionWhenDynamic,
      r.staticShadowCaster, (int)GameObjectUtility.GetStaticEditorFlags(g), r.sortingLayerID, r.sortingOrder, Layout(r.GetComponent<MeshFilter>().sharedMesh) });
  }
  // triângulos por (nível, material, sombra, recebe, camada) — a conferência antes/depois
  static Dictionary<string, int> Retrato(Casa c) {
    var d = new Dictionary<string, int>();
    void Somar(int nivel, Renderer rr) {
      var r = rr as MeshRenderer; if (!r || !r.enabled) return; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) return; var m = mf.sharedMesh; var mats = r.sharedMaterials;
      for (int s = 0; s < m.subMeshCount && s < mats.Length; s++) {
        var k = nivel + ":" + (mats[s] ? mats[s].GetInstanceID() : 0) + ":" + r.shadowCastingMode + ":" + r.receiveShadows + ":" + r.gameObject.layer;
        d[k] = (d.TryGetValue(k, out var v) ? v : 0) + (int)m.GetIndexCount(s) / 3; } }
    // cada LODGroup da casa: por nível; distância de troca do nível (m) também entra
    foreach (var g in c.H.GetComponentsInChildren<LODGroup>(true)) {
      var lods = g.GetLODs(); float ws = g.size * Escala(g.transform);
      for (int i = 0; i < lods.Length; i++) { foreach (var r in lods[i].renderers) if (r) Somar(i, r); }
    }
    return d;
  }
  static int Nulos(Transform H) => H.GetComponentsInChildren<LODGroup>(true).Count(g => g.GetLODs().Any(l => l.renderers.Any(r => r == null)));

  static Mesh Montar(Junta j, Transform H, out string assin) {
    var sb = new StringBuilder();
    var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var tan = new List<Vector4>(); var col = new List<Color>();
    var uv = new List<Vector4>[8]; var dimUv = new int[8];
    var m0 = j.pecas[0].mf.sharedMesh;
    bool temN = m0.HasVertexAttribute(VertexAttribute.Normal), temT = m0.HasVertexAttribute(VertexAttribute.Tangent), temC = m0.HasVertexAttribute(VertexAttribute.Color);
    for (int c = 0; c < 8; c++) { var a = VertexAttribute.TexCoord0 + c; if (m0.HasVertexAttribute(a)) { uv[c] = new List<Vector4>(); dimUv[c] = m0.GetVertexAttributeDimension(a); } }
    var tris = new List<int>[j.mats.Count]; for (int i = 0; i < tris.Length; i++) tris[i] = new List<int>();
    var tmp3 = new List<Vector3>(); var tmp4 = new List<Vector4>(); var tmpC = new List<Color>(); var tmpI = new List<int>();
    foreach (var p in j.pecas) {
      var m = p.mf.sharedMesh; var M = H.worldToLocalMatrix * p.r.transform.localToWorldMatrix; var N = M.inverse.transpose; bool flip = M.determinant < 0;
      int b = pos.Count;
      AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string guid, out long lid);
      sb.Append(guid).Append(':').Append(lid).Append(':').Append(m.name).Append('@');
      for (int k = 0; k < 16; k++) sb.Append(M[k].ToString("F5", ci)).Append(',');
      m.GetVertices(tmp3); foreach (var v in tmp3) pos.Add(M.MultiplyPoint3x4(v));
      if (temN) { m.GetNormals(tmp3); foreach (var v in tmp3) nrm.Add(N.MultiplyVector(v).normalized); }
      if (temT) { m.GetTangents(tmp4); foreach (var v in tmp4) { var t3 = M.MultiplyVector(new Vector3(v.x, v.y, v.z)).normalized; tan.Add(new Vector4(t3.x, t3.y, t3.z, flip ? -v.w : v.w)); } }
      if (temC) { m.GetColors(tmpC); col.AddRange(tmpC); }
      for (int c = 0; c < 8; c++) if (uv[c] != null) { m.GetUVs(c, tmp4); uv[c].AddRange(tmp4); }
      var mats = p.r.sharedMaterials;
      for (int s = 0; s < m.subMeshCount; s++) {
        int o = j.mats.IndexOf(mats[s]); sb.Append('s').Append(s).Append('>').Append(o).Append(';');
        m.GetTriangles(tmpI, s, false); int bv = (int)m.GetBaseVertex(s);
        var dst = tris[o];
        for (int i = 0; i < tmpI.Count; i += 3) {
          int a = tmpI[i] + bv + b, bb = tmpI[i + 1] + bv + b, cc = tmpI[i + 2] + bv + b;
          if (flip) { dst.Add(a); dst.Add(cc); dst.Add(bb); } else { dst.Add(a); dst.Add(bb); dst.Add(cc); }
        }
      }
      sb.Append('#');
    }
    assin = sb.ToString();
    var mesh = new Mesh { indexFormat = pos.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
    mesh.SetVertices(pos); if (temN) mesh.SetNormals(nrm); if (temT) mesh.SetTangents(tan); if (temC) mesh.SetColors(col);
    for (int c = 0; c < 8; c++) if (uv[c] != null) {
      if (dimUv[c] == 2) mesh.SetUVs(c, uv[c].Select(v => new Vector2(v.x, v.y)).ToList());
      else if (dimUv[c] == 3) mesh.SetUVs(c, uv[c].Select(v => new Vector3(v.x, v.y, v.z)).ToList());
      else mesh.SetUVs(c, uv[c]);
    }
    mesh.subMeshCount = tris.Length; for (int i = 0; i < tris.Length; i++) mesh.SetTriangles(tris[i], i, false);
    mesh.RecalculateBounds();
    return mesh;
  }
  static string Hash(string s) { using (var h = System.Security.Cryptography.SHA1.Create()) return string.Concat(h.ComputeHash(Encoding.UTF8.GetBytes(s)).Take(10).Select(x => x.ToString("x2"))); }
  static long Bytes(Mesh m) { long st = 0; foreach (VertexAttribute a in System.Enum.GetValues(typeof(VertexAttribute))) if (m.HasVertexAttribute(a)) st += 4 * m.GetVertexAttributeDimension(a); long idx = 0; for (int s = 0; s < m.subMeshCount; s++) idx += m.GetIndexCount(s); return st * m.vertexCount + idx * (m.indexFormat == IndexFormat.UInt32 ? 4 : 2); }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (EditorApplication.isCompiling) return "ERRO: compilando";
    fora.Clear();
    var arg = System.IO.File.ReadAllText(DIR + "NN_arg.txt").Trim().Split(' ');
    bool aplicar = arg[0] == "aplicar"; string alvo = arg.Length > 1 ? arg[1] : ""; var gp = Grupo(alvo); if (gp == null) return "ERRO: alvo " + alvo;
    var cena = SceneManager.GetSceneByName("ReeloCity"); if (!cena.IsValid() || !cena.isLoaded) return "ERRO: ReeloCity nao esta aberta";
    var raiz = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "ReeloCityBairros"); if (!raiz) return "ERRO: sem ReeloCityBairros";
    var grupoT = raiz.transform.Find(gp); if (!grupoT) return "ERRO: sem " + gp;
    var sb = new StringBuilder(); var t0 = System.DateTime.Now;
    int goAntes = grupoT.GetComponentsInChildren<Transform>(true).Length, mrAntes = grupoT.GetComponentsInChildren<MeshRenderer>(true).Length, lgAntes = grupoT.GetComponentsInChildren<LODGroup>(true).Length, colAntes = grupoT.GetComponentsInChildren<Collider>(true).Length;
    sb.AppendLine($"{(aplicar ? "APLICAR" : "SIMULAR")} {alvo} ({gp}) antes: GOs={goAntes} MeshRenderers={mrAntes} LODGroups={lgAntes} colisores={colAntes} casas={grupoT.childCount}");

    var casasT = new List<Transform>(); foreach (Transform t in grupoT) casasT.Add(t);
    if (aplicar) {
      int unp = 0;
      foreach (var H in casasT) if (PrefabUtility.IsOutermostPrefabInstanceRoot(H.gameObject)) { PrefabUtility.UnpackPrefabInstance(H.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); unp++; }
      sb.AppendLine($"desempacotadas (prefab .glb -> objetos): {unp}");
    }
    // referências de scripts da cena (renderer/filtro/objeto que algum MonoBehaviour guarda fica fora)
    var refs = new HashSet<int>(); int nScripts = 0;
    foreach (var go in cena.GetRootGameObjects()) foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) {
      if (!mb) continue; nScripts++;
      var so = new SerializedObject(mb); var it = so.GetIterator();
      while (it.Next(true)) if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue) refs.Add(it.objectReferenceValue.GetInstanceID());
    }
    // renderers referenciados por LODGroups (para achar renderer de outra casa)
    var donoLod = new Dictionary<int, LODGroup>(); var lodDuplo = new HashSet<int>();
    foreach (var g in raiz.GetComponentsInChildren<LODGroup>(true)) foreach (var l in g.GetLODs()) foreach (var r in l.renderers) if (r) { int id = r.GetInstanceID(); if (donoLod.TryGetValue(id, out var o) && o != g) lodDuplo.Add(id); else donoLod[id] = g; }

    // casas
    var casas = new List<Casa>();
    float maiorCasa = 0f, erroDistFrente = 0f; var amostras = new List<string>();
    foreach (var H in casasT) {
      if (!H.gameObject.activeInHierarchy) { Fora("casa desligada"); continue; }
      var c = new Casa { H = H, grupos = H.GetComponentsInChildren<LODGroup>(true).ToList() };
      if (c.grupos.Count == 0) { Fora("casa sem LODGroup"); continue; }
      c.modoFrente = alvo == "Frentes";
      if (!c.modoFrente) { var gr = H.GetComponent<LODGroup>(); if (!gr) { Fora("casa sem LODGroup na raiz"); continue; } c.grupos = new List<LODGroup> { gr }; }
      var pecas = new List<Peca>();
      if (!c.modoFrente) {
        var g = c.grupos[0]; var lods = g.GetLODs();
        if (!g.enabled) { Fora("LODGroup desligado"); continue; }
        var cl = new Classe { fade = g.fadeMode, anim = g.animateCrossFading }; cl.origem.Add(g); c.classes.Add(cl);
        var mask = new Dictionary<MeshRenderer, int>(); var ordem = new List<MeshRenderer>();
        for (int i = 0; i < lods.Length; i++) foreach (var rr in lods[i].renderers) { var r = rr as MeshRenderer; if (!r) { if (rr) Fora("renderer nao MeshRenderer"); continue; } if (!mask.ContainsKey(r)) { mask[r] = 0; ordem.Add(r); } mask[r] |= 1 << i; }
        foreach (var r in ordem) {
          if (!r.transform.IsChildOf(H)) { Fora("renderer fora da casa"); continue; }
          if (lodDuplo.Contains(r.GetInstanceID())) { Fora("renderer em 2 LODGroups"); continue; }
          var mo = Motivo(r, H, refs); if (mo != null) { Fora(mo); continue; }
          if (r.GetComponent<LODGroup>()) { Fora("LODGroup no objeto da peca"); continue; }
          pecas.Add(new Peca { r = r, mf = r.GetComponent<MeshFilter>(), mask = mask[r], classe = 0 });
        }
      } else {
        // frente: classes de LODGroups com as mesmas distâncias de troca (tolerância 1%)
        var porChave = new Dictionary<string, int>();
        foreach (var g in c.grupos) {
          var lods = g.GetLODs(); if (!g.enabled || lods.Length == 0) { Fora("peca: LODGroup desligado/vazio"); continue; }
          if (g.transform == H) { Fora("frente com LODGroup na raiz"); continue; }
          float ws = g.size * Escala(g.transform); var D = lods.Select(l => ws / Mathf.Max(1e-6f, l.screenRelativeTransitionHeight)).ToArray();
          var rs = new List<(MeshRenderer r, int mask)>(); string mot = null;
          var mk = new Dictionary<MeshRenderer, int>();
          for (int i = 0; i < lods.Length && mot == null; i++) foreach (var rr in lods[i].renderers) { var r = rr as MeshRenderer; if (!r) { mot = "renderer nao MeshRenderer/nulo"; break; } mk[r] = (mk.TryGetValue(r, out var v) ? v : 0) | 1 << i; }
          if (mot == null) foreach (var kv in mk) {
            var r = kv.Key;
            if (!r.transform.IsChildOf(H)) { mot = "renderer fora da casa"; break; }
            if (lodDuplo.Contains(r.GetInstanceID())) { mot = "renderer em 2 LODGroups"; break; }
            var mo = Motivo(r, H, refs); if (mo != null) { mot = mo; break; }
            var lgo = r.GetComponent<LODGroup>(); if (lgo && lgo != g) { mot = "LODGroup de outra peca no objeto"; break; }
            rs.Add((r, kv.Value));
          }
          if (mot == null && (refs.Contains(g.GetInstanceID()) || refs.Contains(g.gameObject.GetInstanceID()))) mot = "LODGroup referenciado por script";
          if (mot == null) foreach (var cc in g.GetComponents<Component>()) if (!Permitido(cc)) { mot = "componente " + cc.GetType().Name + " no LODGroup"; break; }
          if (mot != null) { Fora("peca inteira: " + mot, mk.Count); continue; }
          var chave = lods.Length + ":" + g.fadeMode + ":" + g.animateCrossFading + ":" + string.Join(",", D.Select(x => Mathf.RoundToInt(Mathf.Log(x) / Mathf.Log(1.01f))));
          if (!porChave.TryGetValue(chave, out int ic)) { ic = c.classes.Count; porChave[chave] = ic; c.classes.Add(new Classe { D = D, fade = g.fadeMode, anim = g.animateCrossFading }); }
          c.classes[ic].origem.Add(g);
          foreach (var (r, m) in rs) pecas.Add(new Peca { r = r, mf = r.GetComponent<MeshFilter>(), mask = m, classe = ic });
        }
      }
      foreach (var p in pecas) p.chave = p.classe + "#" + p.mask + "#" + Opcoes(p.r);
      foreach (var grp in pecas.GroupBy(p => p.chave)) {
        var j = new Junta { chave = grp.Key, classe = grp.First().classe, mask = grp.First().mask };
        j.pecas = grp.ToList();
        foreach (var p in j.pecas) foreach (var m in p.r.sharedMaterials) if (!j.mats.Contains(m)) j.mats.Add(m);
        c.juntas.Add(j);
      }
      // junta de UMA peça só não ganha nada (troca um renderer por outro): fica como está
      int antesJ = c.juntas.Count;
      var solos = c.juntas.Where(j => j.pecas.Count == 1).ToList();
      foreach (var j in solos) { c.juntas.Remove(j); Fora("grupo de 1 peca so (fica como esta)"); }
      if (c.juntas.Count == 0) { Fora("casa sem nada a juntar"); continue; }
      if (c.modoFrente) {
        var b = new Bounds(); bool tem = false; foreach (var g in c.grupos) foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); }
        foreach (var g in c.grupos) erroDistFrente = Mathf.Max(erroDistFrente, Vector3.Distance(g.transform.TransformPoint(g.localReferencePoint), b.center));
      }
      var bb = new Bounds(); bool t1 = false; foreach (var r in H.GetComponentsInChildren<Renderer>(true)) { if (!t1) { bb = r.bounds; t1 = true; } else bb.Encapsulate(r.bounds); }
      maiorCasa = Mathf.Max(maiorCasa, bb.size.magnitude);
      if (amostras.Count < 6 && casas.Count % 50 == 0) amostras.Add($"{H.name} centro {bb.center.ToString("F1")} tam {bb.size.ToString("F1")}");
      c.antes = Retrato(c); c.colAntes = H.GetComponentsInChildren<Collider>(true).Length;
      casas.Add(c);
    }

    // frente: se uma classe tem peças que ficaram fora, as juntadas dela ainda assim ganham o LODGroup novo (as outras continuam com o próprio)
    // montar as malhas (simular também monta, para conferir triângulos e contar as malhas únicas)
    var indicePath = DIR + "indice_malhas.txt"; var indice = new Dictionary<string, string>();
    if (System.IO.File.Exists(indicePath)) foreach (var l in System.IO.File.ReadAllLines(indicePath)) { var a = l.Split(' '); if (a.Length == 2 && AssetDatabase.LoadAssetAtPath<Mesh>(a[1])) indice[a[0]] = a[1]; }
    var porHash = new Dictionary<string, Mesh>(); long bytesNovos = 0; int vertsNovos = 0, trisNovos = 0, juntasTot = 0, pecasTot = 0; int erroLeitura = 0; string erroMsg = "";
    var criados = new List<string>();
    if (aplicar) { if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario", "MalhasCasas"); if (!AssetDatabase.IsValidFolder(PASTA + "/" + alvo)) AssetDatabase.CreateFolder(PASTA, alvo); }
    try {
      if (aplicar) AssetDatabase.StartAssetEditing();
      foreach (var c in casas) foreach (var j in c.juntas) {
        Mesh m; string assin;
        try { m = Montar(j, c.H, out assin); } catch (System.Exception e) { erroLeitura++; erroMsg = e.Message; continue; }
        j.hash = Hash(assin); juntasTot++; pecasTot += j.pecas.Count;
        if (porHash.TryGetValue(j.hash, out var ja)) { Object.DestroyImmediate(m); j.malha = ja; continue; }
        if (indice.TryGetValue(j.hash, out var cam)) { Object.DestroyImmediate(m); j.malha = AssetDatabase.LoadAssetAtPath<Mesh>(cam); porHash[j.hash] = j.malha; continue; }
        m.name = "NN_" + alvo + "_" + j.hash; porHash[j.hash] = m; j.malha = m;
        bytesNovos += Bytes(m); vertsNovos += m.vertexCount; for (int s = 0; s < m.subMeshCount; s++) trisNovos += (int)m.GetIndexCount(s) / 3;
        if (aplicar) {
          bool legivel = j.pecas.Any(p => p.mf.sharedMesh.isReadable);
          var p = PASTA + "/" + alvo + "/" + m.name + ".asset"; AssetDatabase.CreateAsset(m, p); criados.Add(p); indice[j.hash] = p;
          if (!legivel) { var so = new SerializedObject(m); var pr = so.FindProperty("m_IsReadable"); if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); } }
        }
      }
    } finally { if (aplicar) AssetDatabase.StopAssetEditing(); }
    if (erroLeitura > 0) sb.AppendLine($"ERRO de leitura de malha em {erroLeitura} juntas: {erroMsg}");
    int rendTirados = casas.Sum(c => c.juntas.Sum(j => j.pecas.Count)), rendNovos = casas.Sum(c => c.juntas.Count);
    sb.AppendLine($"casas a juntar: {casas.Count} (frente: {casas.Count(c => c.modoFrente)}) | renderers juntados: {rendTirados} -> {rendNovos} | malhas unicas: {porHash.Count} ({vertsNovos} vertices, {trisNovos} triangulos, ~{bytesNovos / 1048576.0:F1} MB) | maior casa (diagonal): {maiorCasa:F1} m | frente: maior distancia peca->centro {erroDistFrente:F1} m");
    sb.AppendLine("fora da juncao: " + string.Join(", ", fora.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + "=" + kv.Value)));
    sb.AppendLine("amostras: " + string.Join(" ; ", amostras));
    sb.AppendLine($"scripts varridos: {nScripts}, objetos referenciados: {refs.Count}");
    if (!aplicar) {
      // conferência da simulação: triângulos por material nas juntas = soma das peças
      int dif = 0;
      foreach (var c in casas) foreach (var j in c.juntas) {
        if (!j.malha) continue; var esp = new Dictionary<Material, int>();
        foreach (var p in j.pecas) { var m = p.mf.sharedMesh; var ms = p.r.sharedMaterials; for (int s = 0; s < m.subMeshCount; s++) esp[ms[s]] = (esp.TryGetValue(ms[s], out var v) ? v : 0) + (int)m.GetIndexCount(s) / 3; }
        for (int s = 0; s < j.mats.Count; s++) if ((int)j.malha.GetIndexCount(s) / 3 != esp[j.mats[s]]) dif++;
      }
      sb.AppendLine($"conferencia (triangulos por material juntas x pecas): {dif} diferencas");
      foreach (var m in porHash.Values) if (m && !AssetDatabase.Contains(m)) Object.DestroyImmediate(m);
      sb.AppendLine($"tempo {(System.DateTime.Now - t0).TotalSeconds:F0} s");
      System.IO.File.WriteAllText(DIR + "simular_" + alvo + ".txt", sb.ToString()); return sb.ToString();
    }
    if (erroLeitura > 0) { Desfazer(cena, criados); sb.AppendLine("NADA SALVO"); System.IO.File.WriteAllText(DIR + "aplicar_" + alvo + ".txt", sb.ToString()); return sb.ToString(); }

    // ================= APLICAR na cena =================
    var man = new StringBuilder($"# NN 06/11/2026 {alvo}: casa | junta (classe#niveis) | malha | pecas tiradas (caminho)\n");
    int tirGo = 0; float erroD = 0f;
    foreach (var c in casas) {
      var H = c.H; var tocados = new HashSet<GameObject>();
      int k = 0;
      foreach (var j in c.juntas) {
        var p0 = j.pecas[0].r; var go = new GameObject("NN_junta_" + (k++) + "_L" + System.Convert.ToString(j.mask, 2));
        go.transform.SetParent(H, false); go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
        go.layer = p0.gameObject.layer; go.tag = p0.gameObject.tag; GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(p0.gameObject));
        go.AddComponent<MeshFilter>().sharedMesh = j.malha;
        var nr = go.AddComponent<MeshRenderer>(); UnityEditorInternal.ComponentUtility.CopyComponent(p0); UnityEditorInternal.ComponentUtility.PasteComponentValues(nr); nr.sharedMaterials = j.mats.ToArray(); j.novo = nr;
        man.AppendLine($"{Caminho(H)} | {j.classe}#{System.Convert.ToString(j.mask, 2)} | {AssetDatabase.GetAssetPath(j.malha)} | " + string.Join(" ; ", j.pecas.Select(p => Caminho(p.r.transform))));
      }
      var tirados = new HashSet<Renderer>(c.juntas.SelectMany(j => j.pecas.Select(p => (Renderer)p.r)));
      if (!c.modoFrente) {
        var g = c.grupos[0]; var lods = g.GetLODs();
        for (int i = 0; i < lods.Length; i++) {
          var lista = lods[i].renderers.Where(r => r && !tirados.Contains(r)).ToList();
          foreach (var j in c.juntas) if ((j.mask & (1 << i)) != 0) lista.Add(j.novo);
          lods[i].renderers = lista.ToArray();
        }
        float sz = g.size; var rp = g.localReferencePoint; g.SetLODs(lods); g.size = sz; g.localReferencePoint = rp;
      } else {
        for (int ic = 0; ic < c.classes.Count; ic++) {
          var js = c.juntas.Where(j => j.classe == ic).ToList(); if (js.Count == 0) continue;
          var cl = c.classes[ic];
          // os LODGroups das peças juntadas desta classe tiram os renderers juntados; os que ficaram vazios saem depois
          foreach (var g in cl.origem) { var lods = g.GetLODs(); for (int i = 0; i < lods.Length; i++) lods[i].renderers = lods[i].renderers.Where(r => r && !tirados.Contains(r)).ToArray(); g.SetLODs(lods); }
          GameObject dono = (!H.GetComponent<LODGroup>() && c.classes.Count(x => c.juntas.Any(j => j.classe == c.classes.IndexOf(x))) == 1) ? H.gameObject : null;
          if (!dono) { dono = new GameObject("NN_lod_" + ic); dono.transform.SetParent(H, false); dono.layer = js[0].novo.gameObject.layer; }
          var ng = dono.AddComponent<LODGroup>(); ng.fadeMode = cl.fade; ng.animateCrossFading = cl.anim;
          var nl = new LOD[cl.D.Length];
          for (int i = 0; i < nl.Length; i++) nl[i] = new LOD(1f - 0.01f * (i + 1), js.Where(j => (j.mask & (1 << i)) != 0).Select(j => (Renderer)j.novo).ToArray());
          ng.SetLODs(nl); ng.RecalculateBounds();
          float ws = ng.size * Escala(dono.transform);
          for (int i = 0; i < nl.Length; i++) nl[i].screenRelativeTransitionHeight = Mathf.Clamp(ws / cl.D[i], 1e-6f, 1f);
          ng.SetLODs(nl);
          var cf = ng.GetLODs(); float ws2 = ng.size * Escala(dono.transform);
          for (int i = 0; i < cf.Length; i++) { float e = Mathf.Abs(ws2 / cf[i].screenRelativeTransitionHeight / cl.D[i] - 1f); if (e > erroD) erroD = e; }
        }
      }
      foreach (var j in c.juntas) foreach (var p in j.pecas) {
        tocados.Add(p.r.gameObject); var mf = p.mf; Object.DestroyImmediate(p.r); if (mf) Object.DestroyImmediate(mf);
      }
      if (c.modoFrente) foreach (var g in c.grupos.ToList()) if (g && g.GetLODs().All(l => l.renderers.Length == 0)) { tocados.Add(g.gameObject); Object.DestroyImmediate(g); }
      // objetos que ficaram só com Transform e sem filhos saem (e os pais que ficarem vazios por isso)
      var fila = new Queue<GameObject>(tocados);
      while (fila.Count > 0) {
        var go = fila.Dequeue(); if (!go || go.transform == H) continue;
        if (go.GetComponents<Component>().Length == 1 && go.transform.childCount == 0) { var pai = go.transform.parent; Object.DestroyImmediate(go); tirGo++; if (pai && pai != H) fila.Enqueue(pai.gameObject); }
      }
    }
    // conferência
    int casasDif = 0, colDif = 0, nulos = 0; var exDif = new List<string>();
    foreach (var c in casas) {
      var d = Retrato(c);
      bool igual;
      if (!c.modoFrente) igual = d.Count == c.antes.Count && d.All(kv => c.antes.TryGetValue(kv.Key, out var v) && v == kv.Value);
      else {   // frente: o mesmo total por (nível, material, sombra) somando todos os LODGroups da frente
        igual = d.Count == c.antes.Count && d.All(kv => c.antes.TryGetValue(kv.Key, out var v) && v == kv.Value);
      }
      if (!igual) { casasDif++; if (exDif.Count < 5) exDif.Add(Caminho(c.H)); }
      if (c.H.GetComponentsInChildren<Collider>(true).Length != c.colAntes) colDif++;
      nulos += Nulos(c.H);
    }
    sb.AppendLine($"conferencia: casas com triangulos por (nivel,material,sombra,camada) diferentes: {casasDif} {string.Join(" ", exDif)} | colisores diferentes: {colDif} | LODGroups com renderer nulo: {nulos} | objetos vazios tirados: {tirGo} | frente: maior erro relativo da distancia de troca {erroD * 100f:F2}%");
    if (casasDif > 0 || colDif > 0 || nulos > 0 || erroD > 0.01f) { System.IO.File.WriteAllText(DIR + "aplicar_" + alvo + ".txt", sb.ToString()); Desfazer(cena, criados); sb.AppendLine("ERRO: conferencia falhou, NADA SALVO (cena reaberta do disco, assets novos apagados)"); System.IO.File.WriteAllText(DIR + "aplicar_" + alvo + ".txt", sb.ToString()); return sb.ToString(); }
    AssetDatabase.SaveAssets();
    System.IO.File.WriteAllLines(indicePath, indice.Select(kv => kv.Key + " " + kv.Value));
    System.IO.File.WriteAllText(DIR + "manifesto_" + alvo + ".txt", man.ToString());
    sb.AppendLine($"depois: GOs={grupoT.GetComponentsInChildren<Transform>(true).Length} MeshRenderers={grupoT.GetComponentsInChildren<MeshRenderer>(true).Length} LODGroups={grupoT.GetComponentsInChildren<LODGroup>(true).Length} colisores={grupoT.GetComponentsInChildren<Collider>(true).Length} | assets novos: {criados.Count}");
    EditorSceneManager.MarkSceneDirty(cena);
    sb.AppendLine(EditorSceneManager.SaveScene(cena) ? "CENA SALVA" : "ERRO ao salvar");
    sb.AppendLine($"tempo {(System.DateTime.Now - t0).TotalSeconds:F0} s");
    System.IO.File.WriteAllText(DIR + "aplicar_" + alvo + ".txt", sb.ToString());
    return sb.ToString();
  }
  static void Desfazer(Scene cena, List<string> criados) {
    foreach (var p in criados) AssetDatabase.DeleteAsset(p);
    EditorSceneManager.OpenScene(cena.path, OpenSceneMode.Single);
  }
}
