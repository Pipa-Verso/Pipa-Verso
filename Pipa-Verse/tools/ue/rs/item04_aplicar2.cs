// 02/12/2026 item 04 (rodada 2) — devolve ao Parque as calçadas boas e assenta na grama o que ficou sem chão. Fora do Play, trava "item 04".
// MODO: tools/pedidos_2026-12-02/04_mancha_azul/modo2.txt = "simular" | "aplicar".
//  1. Cria ReeloCityBairros/Bairro_Parque/Calcada_beirarua e .../Calcada_anel_rua (malhas novas em Recortes, geradas por
//     gerar_calcadas_parque.py: só tampo para cima + saia), materiais Rua_Calcada + Meio_fio.001, MeshCollider, layer e flags
//     estáticas copiadas de Bairro_Parque/Rua_anel_asfalto.
//  2. Move para baixo (só y) cada objeto de mover_parque.tsv (caminho, x, z, dy): 57 Predio_* −0,10 (as escadas de agarrar, filhas,
//     vão junto), 311 peças da cerca e 12 pilares de portão −0,08. Objeto achado pelo caminho; se houver mais de um, pelo mais perto
//     de (x, z). Cópia da cena antes em antes/ReeloCity_antes_item04_r2.unity. Log: aplicar2_log.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/04_mancha_azul/";
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string REC = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/";
  const string MAT_CALCADA = "c5bb96f02f2d44c4ab2b4b3a24ce8a5d", MAT_MEIOFIO = "450cba3a90e26b1438d9831f2a6eba6e";
  public static string Run() {
    var sb = new StringBuilder(); sb.AppendLine(System.DateTime.Now.ToString("dd/MM HH:mm:ss") + " item04_aplicar2");
    if (EditorApplication.isPlayingOrWillChangePlaymode) return "EM PLAY — recusado";
    var modo = System.IO.File.Exists(DIR + "modo2.txt") ? System.IO.File.ReadAllText(DIR + "modo2.txt").Trim() : "simular";
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(CENA);
    if (!cena.IsValid() || !cena.isLoaded) return "cena não aberta — recusado";
    if (cena.isDirty && modo == "aplicar") return "cena com alterações não salvas de outro agente — recusado";
    AssetDatabase.Refresh();
    var raiz = cena.GetRootGameObjects();
    var porCaminho = new Dictionary<string, List<Transform>>();
    foreach (var r in raiz) foreach (var t in r.GetComponentsInChildren<Transform>(true)) {
      var c = Caminho(t); if (!porCaminho.TryGetValue(c, out var l)) porCaminho[c] = l = new List<Transform>(); l.Add(t); }
    Transform Um(string c) => porCaminho.TryGetValue(c, out var l) && l.Count == 1 ? l[0] : null;
    var parque = Um("ReeloCityBairros/Bairro_Parque"); var modelo = Um("ReeloCityBairros/Bairro_Parque/Rua_anel_asfalto");
    sb.AppendLine("Bairro_Parque: " + (parque ? "ok" : "FALTA") + " | modelo Rua_anel_asfalto: " + (modelo ? "ok" : "FALTA"));
    if (!parque || !modelo) return sb.ToString();
    var mc = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(MAT_CALCADA));
    var mm = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(MAT_MEIOFIO));
    var novos = new[] { ("Calcada_beirarua", REC + "Bairro_Parque_Calcada_beirarua.asset"), ("Calcada_anel_rua", REC + "Bairro_Parque_Calcada_anel_rua.asset") };
    var malhas = novos.Select(n => AssetDatabase.LoadAssetAtPath<Mesh>(n.Item2)).ToArray();
    for (int i = 0; i < novos.Length; i++) sb.AppendLine($"malha {novos[i].Item2}: " + (malhas[i] ? $"{malhas[i].vertexCount} vértices, {malhas[i].subMeshCount} submalhas" : "FALTA") + (Um("ReeloCityBairros/Bairro_Parque/" + novos[i].Item1) ? " | objeto JÁ EXISTE" : ""));
    if (!mc || !mm || malhas.Any(m => !m)) return sb.ToString() + "recusado: falta material/malha";
    // movimentos
    var mov = new List<(Transform t, float dy, string c)>(); int faltam = 0;
    foreach (var linha in System.IO.File.ReadAllLines(DIR + "mover_parque.tsv")) {
      var p = linha.Split('\t'); if (p.Length < 4) continue;
      float x = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), z = float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), dy = float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture);
      if (!porCaminho.TryGetValue(p[0], out var l)) { faltam++; sb.AppendLine("não achado: " + p[0]); continue; }
      var t = l.OrderBy(q => { var r = q.GetComponent<Renderer>(); var c = r ? r.bounds.center : q.position; return (c.x - x) * (c.x - x) + (c.z - z) * (c.z - z); }).First();
      mov.Add((t, dy, p[0])); }
    sb.AppendLine($"a mover: {mov.Count} (prédios {mov.Count(m => m.dy < -0.09f)}, cerca/portões {mov.Count(m => m.dy > -0.09f)}), não achados {faltam}");
    if (modo != "aplicar") { sb.AppendLine("modo SIMULAR — nada mudou"); Log(sb); return sb.ToString(); }
    var copia = DIR + "antes/ReeloCity_antes_item04_r2.unity";
    if (!System.IO.File.Exists(copia)) System.IO.File.Copy(System.IO.Path.GetFullPath(CENA), copia);
    for (int i = 0; i < novos.Length; i++) {
      if (Um("ReeloCityBairros/Bairro_Parque/" + novos[i].Item1)) continue;
      var go = new GameObject(novos[i].Item1); Undo.RegisterCreatedObjectUndo(go, "item04");
      go.transform.SetParent(parque, false); go.transform.localPosition = modelo.localPosition; go.transform.localRotation = modelo.localRotation; go.transform.localScale = modelo.localScale;
      go.layer = modelo.gameObject.layer; GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(modelo.gameObject));
      go.AddComponent<MeshFilter>().sharedMesh = malhas[i];
      var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { mc, mm };
      var mr0 = modelo.GetComponent<MeshRenderer>(); if (mr0) { mr.shadowCastingMode = mr0.shadowCastingMode; mr.receiveShadows = mr0.receiveShadows; }
      go.AddComponent<MeshCollider>().sharedMesh = malhas[i];
      sb.AppendLine("CRIADO " + Caminho(go.transform)); }
    foreach (var m in mov) { Undo.RecordObject(m.t, "item04"); var p = m.t.position; p.y += m.dy; m.t.position = p; }
    sb.AppendLine($"MOVIDOS {mov.Count}");
    EditorSceneManager.MarkSceneDirty(cena); sb.AppendLine("cena salva=" + EditorSceneManager.SaveScene(cena));
    Log(sb); return sb.ToString();
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static void Log(StringBuilder sb) { System.IO.File.AppendAllText(DIR + "aplicar2_log.txt", sb.ToString() + "\n"); }
}
