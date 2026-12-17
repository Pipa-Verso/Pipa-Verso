using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text; using System.Globalization;
// T08 21/10 (2a tentativa): árvores LOW POLY (folha geométrica triangular, opaca) -> modelo JÁ APROVADO e usado na cidade (LIB_ArvoreGLB_3/4,
// folha recortada; aprovado na troca de 07/10, arvores_grandes_glb.cs). Mesma posição, giro e ALTURA (escala pela altura), base no mesmo chão,
// colisor cápsula com o mesmo tamanho no mundo. Inclui os modelos "grande" da FlorestaReelo (malha perto/longe/impostor do GLB_3/4).
// Backup do estado em tools/agentes_21-10/T08_flores_lowpoly/antes/arvores_estado.csv e floresta_modelos.txt. Termina com SaveScene.
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
  const string ANTES = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/antes/";
  var CI = CultureInfo.InvariantCulture; var velhos = new HashSet<string> { "LIB_Arvore_grande", "LIB_Arvore_grande_claro", "LIB_Arvore_grande_escuro", "ArvGLB_folhas" };
  var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  var g3 = mfs.First(m => m.sharedMesh && m.sharedMesh.name == "LIB_ArvoreGLB_3"); var g4 = mfs.First(m => m.sharedMesh && m.sharedMesh.name == "LIB_ArvoreGLB_4");
  var alvos = mfs.Where(m => m.sharedMesh && velhos.Contains(m.sharedMesh.name)).ToList();
  // backup
  var csv = new StringBuilder("caminho;ativo;mesh;mats;px;py;pz;rx;ry;rz;s;cap_raio;cap_altura;cap_cy\n");
  foreach (var mf in alvos) { var t = mf.transform; var r = mf.GetComponent<MeshRenderer>(); var cap = mf.GetComponent<CapsuleCollider>();
    csv.Append(Cam(t) + ";" + mf.gameObject.activeInHierarchy + ";" + mf.sharedMesh.name + ";" + string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "null")) + ";" + string.Join(";", new[] { t.localPosition.x, t.localPosition.y, t.localPosition.z, t.localEulerAngles.x, t.localEulerAngles.y, t.localEulerAngles.z, t.localScale.x }.Select(v => v.ToString("R", CI))) + ";" + (cap ? cap.radius.ToString("R", CI) + ";" + cap.height.ToString("R", CI) + ";" + cap.center.y.ToString("R", CI) : "-;-;-") + "\n"); }
  System.IO.File.WriteAllText(ANTES + "arvores_estado.csv", csv.ToString());
  int n = 0; var sb = new StringBuilder(); float hMin = 99, hMax = 0;
  foreach (var mf in alvos) {
    var r = mf.GetComponent<MeshRenderer>(); var t = mf.transform; var cap = mf.GetComponent<CapsuleCollider>();
    float hVelha = r.bounds.size.y, baseY = r.bounds.min.y; float sVelha = t.lossyScale.y;
    float capR = cap ? cap.radius * sVelha : 0, capH = cap ? cap.height * sVelha : 0, capCy = cap ? cap.center.y * sVelha : 0;
    var alvo = (Mathf.Abs(Cam(t).GetHashCode()) % 2 == 0) ? g3 : g4;
    Undo.RecordObject(mf, "t08"); Undo.RecordObject(r, "t08"); Undo.RecordObject(t, "t08");
    mf.sharedMesh = alvo.sharedMesh; r.sharedMaterials = alvo.GetComponent<MeshRenderer>().sharedMaterials;
    float hNova = r.bounds.size.y; if (hNova > 0.01f) t.localScale *= hVelha / hNova;
    t.position += Vector3.up * (baseY - r.bounds.min.y);
    if (cap) { Undo.RecordObject(cap, "t08"); float s = t.lossyScale.y; cap.radius = capR / s; cap.height = capH / s; cap.center = new Vector3(cap.center.x, capCy / s, cap.center.z); }
    hMin = Mathf.Min(hMin, Mathf.Abs(r.bounds.size.y - hVelha)); hMax = Mathf.Max(hMax, Mathf.Abs(r.bounds.size.y - hVelha));
    n++;
  }
  sb.Append($"cena: {n} árvores trocadas (dif. altura {hMin:F3}..{hMax:F3} m); ");
  // FlorestaReelo: modelos grande -> malhas/materiais do modelo GLB_3/GLB_4 da própria floresta
  var flo = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x && x.GetType().Name == "FlorestaReelo");
  if (flo) {
    var so = new SerializedObject(flo); var mod = so.FindProperty("Modelos"); var bk = new StringBuilder(); int nf = 0;
    SerializedProperty Achar(string nome) { for (int q = 0; q < mod.arraySize; q++) { var e = mod.GetArrayElementAtIndex(q); var p = e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; if (p && p.name == nome) return e; } return null; }
    var e3 = Achar("LIB_ArvoreGLB_3"); var e4 = Achar("LIB_ArvoreGLB_4");
    for (int q = 0; q < mod.arraySize; q++) {
      var e = mod.GetArrayElementAtIndex(q); var p = e.FindPropertyRelative("Perto").objectReferenceValue as Mesh;
      bk.AppendLine($"{q}\t{(p ? p.name : "null")}\tlonge={Nm(e, "Longe")}\timp={Nm(e, "Impostor")}\timpmat={Nm(e, "ImpostorMaterial")}\tmats={string.Join(",", Enumerable.Range(0, e.FindPropertyRelative("Materiais").arraySize).Select(k => e.FindPropertyRelative("Materiais").GetArrayElementAtIndex(k).objectReferenceValue?.name))}");
      if (!p || !p.name.StartsWith("LIB_Arvore_grande") || e3 == null || e4 == null) continue;
      var src = p.name.EndsWith("claro") ? e4 : e3;
      foreach (var campo in new[] { "Perto", "Longe", "Impostor", "ImpostorMaterial" }) e.FindPropertyRelative(campo).objectReferenceValue = src.FindPropertyRelative(campo).objectReferenceValue;
      var md = e.FindPropertyRelative("Materiais"); var ms = src.FindPropertyRelative("Materiais"); md.arraySize = ms.arraySize;
      for (int k = 0; k < ms.arraySize; k++) md.GetArrayElementAtIndex(k).objectReferenceValue = ms.GetArrayElementAtIndex(k).objectReferenceValue;
      nf++;
    }
    System.IO.File.WriteAllText(ANTES + "floresta_modelos.txt", bk.ToString());
    so.ApplyModifiedProperties(); EditorUtility.SetDirty(flo); sb.Append($"floresta: {nf} modelos trocados; ");
  }
  var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
  return sb + " salvo=" + ok;
}
static string Nm(SerializedProperty e, string c) { var o = e.FindPropertyRelative(c); return o != null && o.objectReferenceValue ? o.objectReferenceValue.name : "-"; }
static string Cam(Transform t) { var l = new List<string>(); while (t) { l.Insert(0, t.name); t = t.parent; } return string.Join("/", l); }
}
