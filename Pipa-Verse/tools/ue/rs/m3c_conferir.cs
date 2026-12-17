// 11/11/2026 (mãos do Digo, leitura): confere ANTES de montar que as juntas antigas do Blender batem com as bindposes do
// catálogo e com o esqueleto do prefab atual, e mostra as localPosition novas. Não grava nada.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO;
using Newtonsoft.Json.Linq; using PipaVerse.AvatarProprio;
public static class Script {
  static Vector3 V3(JToken t) => new Vector3((float)t[0], (float)t[1], (float)t[2]);
  static bool Colado(Transform b) => b.parent != null && !b.parent.name.EndsWith("Bind") && b.localPosition.sqrMagnitude < 1e-10f && Quaternion.Angle(b.localRotation, Quaternion.identity) < 0.01f;
  static string NomeBind(Transform t, Dictionary<string, Matrix4x4> bp) {
    if (bp.ContainsKey(t.name)) return t.name;
    if (bp.ContainsKey(t.name + "Bind")) return t.name + "Bind";
    foreach (Transform c in t) if (c.name.EndsWith("Bind") && Colado(c) && bp.ContainsKey(c.name)) return c.name;
    return null;
  }
  public static string Run() {
    var sb = new StringBuilder(); sb.AppendLine($"play={EditorApplication.isPlaying}");
    var basePeca = AssetDatabase.LoadAssetAtPath<PecaAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Pecas/AvatarBase_recmdZ4c4ENEO817.asset");
    var partes = basePeca.partesMasculino.Count > 0 ? basePeca.partesMasculino : basePeca.partes;
    var bp = new Dictionary<string, Matrix4x4>();
    foreach (var pa in partes) { if (pa.malha == null) continue; var b = pa.malha.bindposes; for (int i = 0; i < pa.ossos.Length && i < b.Length; i++) if (pa.ossos[i] != null && !bp.ContainsKey(pa.ossos[i])) bp[pa.ossos[i]] = b[i]; }
    var bpA = new Dictionary<string, Matrix4x4>(bp);
    var j = JObject.Parse(File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/digo_genies/unity/@ARG@"));
    float e1 = 0, e2 = 0;
    foreach (var kv in j) { var a = V3(kv.Value["antes"]); var d = V3(kv.Value["depois"]); e1 = Mathf.Max(e1, ((Vector3)bp[kv.Key].inverse.GetColumn(3) - a).magnitude); bp[kv.Key] = bp[kv.Key] * Matrix4x4.Translate(-(d - a)); }
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/DigoGenies2/Digo_genies2.prefab");
    var por = new Dictionary<string, Transform>(); foreach (var t in pf.GetComponentsInChildren<Transform>(true)) if (!por.ContainsKey(t.name)) por[t.name] = t;
    foreach (var kv in j) {
      var hb = por[kv.Key];
      var alvo = Colado(hb) ? hb.parent : hb;
      var pai = alvo.parent; string nPai = NomeBind(pai, bpA);
      if (nPai == null) { sb.AppendLine("SEM PAI " + kv.Key + " <- " + pai.name); continue; }
      var pA = bpA[nPai]; var pN = bp[nPai];
      var err = (pA.MultiplyPoint3x4(V3(kv.Value["antes"])) - alvo.localPosition).magnitude; e2 = Mathf.Max(e2, err);
      sb.AppendLine($"{alvo.name} (pai {pai.name}) local {alvo.localPosition.ToString("F4")} -> {pN.MultiplyPoint3x4(V3(kv.Value["depois"])).ToString("F4")} err {err * 1000:F2} mm");
    }
    sb.Insert(0, $"antes x catálogo {e1 * 1000:F2} mm | antes x prefab {e2 * 1000:F2} mm\n");
    return sb.ToString();
  }
}
