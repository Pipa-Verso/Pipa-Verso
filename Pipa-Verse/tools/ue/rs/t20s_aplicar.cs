// 12/11/2026 t20 (vídeo "Malha em cima da outra parecendo sombra bugada no chão", Alameda do Parque).
// Causa (medida do disco, tools/agentes_12-11/t20_sombra_chao/py): as trilhas/ligações/contorno do Parque (Malhas/Caminhos.asset e
// Recortes/Trilha_Alameda_2.001_zf.asset) estão com a malha AO AVESSO (topo com a normal para baixo; material Piso_* é dupla face,
// então o topo aparece iluminado por baixo = escuro, "sombra") e várias ficam no MESMO plano (y 0,08) de outra malha de piso
// (Alameda_piso, outra trilha) = briga de profundidade: a parte escura aparece e some em manchas conforme a câmera anda.
// Conserto: 1) desvira (inverte a ordem dos triângulos, normal × -1, tangente.w × -1); 2) separa as alturas: o topo (vértices em
// y 0,08) da malha que está POR BAIXO desce para a altura da tabela; a de cima fica onde está. Recalcula os limites. Só malhas.
// Desfazer: copiar tools/agentes_12-11/t20_sombra_chao/antes/*.asset de volta.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "ABORTADO: em Play";
  const string CAM = "Assets/PipaVerse/Cenario/ReeloCity/Malhas/Caminhos.asset";
  const string ZF = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Trilha_Alameda_2.001_zf.asset";
  // nome -> altura nova do topo (NaN = não mexe na altura, só desvira)
  var alvo = new Dictionary<string, float> {
    { "Contorno_campo.001", float.NaN }, { "Trilha_Oeste.001", float.NaN }, { "Passeio_lago.001", float.NaN }, { "Ligacao_portao_norte.001", float.NaN },
    { "Trilha_bosque_circuito.001", 0.07f },
    { "Trilha_Alameda_1.001", 0.06f }, { "Trilha_Alameda_2.001_zf", 0.06f }, { "Trilha_Sul.001", 0.06f }, { "Trilha_Palco.001", 0.06f },
    { "Ligacao_lago_contorno.001", 0.06f }, { "Ligacao_portao_lago.001", 0.065f }, { "Ligacao_pavilhao.001", 0.055f },
  };
  var sb = new StringBuilder(); var feitos = new HashSet<string>();
  var malhas = new List<Mesh>();
  foreach (var o in AssetDatabase.LoadAllAssetsAtPath(CAM)) if (o is Mesh m) malhas.Add(m);
  foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ZF)) if (o is Mesh m) malhas.Add(m);
  foreach (var m in malhas) {
    if (!alvo.TryGetValue(m.name, out float yTopo)) continue;
    var V = m.vertices; var N = m.normals; var T = m.tangents;
    int abaixoAntes = ContaTopoParaBaixo(m, V);
    // 1) desvira
    for (int s = 0; s < m.subMeshCount; s++) {
      var tri = m.GetTriangles(s);
      for (int k = 0; k < tri.Length; k += 3) { int x = tri[k + 1]; tri[k + 1] = tri[k + 2]; tri[k + 2] = x; }
      m.SetTriangles(tri, s, false);
    }
    for (int i = 0; i < N.Length; i++) N[i] = -N[i];
    for (int i = 0; i < T.Length; i++) T[i] = new Vector4(T[i].x, T[i].y, T[i].z, -T[i].w);
    // 2) separa a altura do topo
    int mov = 0;
    if (!float.IsNaN(yTopo)) for (int i = 0; i < V.Length; i++) if (Mathf.Abs(V[i].y - 0.08f) < 0.002f) { V[i].y = yTopo; mov++; }
    m.vertices = V; m.normals = N; if (T.Length == V.Length) m.tangents = T;
    m.RecalculateBounds(); EditorUtility.SetDirty(m);
    int abaixoDepois = ContaTopoParaBaixo(m, V);
    sb.Append($"{m.name}: topo p/ baixo {abaixoAntes}->{abaixoDepois}, topo y {(float.IsNaN(yTopo) ? "0.08 (igual)" : yTopo.ToString("F3"))} ({mov} vért.) | ");
    feitos.Add(m.name);
  }
  AssetDatabase.SaveAssets();
  foreach (var k in alvo.Keys) if (!feitos.Contains(k)) sb.Append("NÃO ACHEI " + k + " | ");
  return sb.ToString();
}
  // triângulos deitados (|n.y|>0,9) acima de y 0 cuja face aponta para baixo
  static int ContaTopoParaBaixo(Mesh m, Vector3[] V) {
    int n = 0;
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s);
      for (int k = 0; k < t.Length; k += 3) { var a = V[t[k]]; var b = V[t[k + 1]]; var c = V[t[k + 2]];
        var g = Vector3.Cross(b - a, c - a).normalized; if (Mathf.Abs(g.y) > 0.9f && (a.y + b.y + c.y) / 3f > 0f && g.y < 0f) n++; } }
    return n;
  }
}
