// diagnóstico (só leitura): tudo que se chama Poste_RE_0561 (inclusive inativo/escondido) e a configuração do pipeline (GPU Resident Drawer)
using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) {
    if (!t.name.StartsWith("Poste_RE_0561")) continue;
    sb.Append(t.name + " cena=" + t.gameObject.scene.name + " valida=" + t.gameObject.scene.IsValid() + " ativo=" + t.gameObject.activeInHierarchy + " flags=" + t.gameObject.hideFlags + " persist=" + EditorUtility.IsPersistent(t) + "\n");
  }
  var rp = GraphicsSettings.currentRenderPipeline; sb.Append("RP " + (rp ? rp.name + " " + rp.GetType().Name : "nenhum") + "\n");
  if (rp) { var so = new SerializedObject(rp); var p = so.FindProperty("m_GPUResidentDrawerMode"); if (p != null) sb.Append("GRD modo " + p.intValue + "\n"); }
  return sb.ToString();
} }
