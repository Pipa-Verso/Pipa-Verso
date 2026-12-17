// o12d (Play): o asset URP na memória do editor ficou com HDR/GRD do teste do mínimo (o código antigo nunca devolvia);
// põe os originais do ARQUIVO (m_SupportsHDR 1, m_GPUResidentDrawerMode 1) nos guardados do PerfilGrafico, para o Devolver do fim do Play.
using System.Reflection; using UnityEngine.Rendering;
public static class Script { public static string Run() { var t = typeof(PipaVerse.Mundo.PerfilGrafico); const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic;
  t.GetField("hdrOrig", F).SetValue(null, true); t.GetField("grdOrig", F).SetValue(null, GPUResidentDrawerMode.InstancedDrawing);
  return "hdrOrig " + t.GetField("hdrOrig", F).GetValue(null) + " grdOrig " + t.GetField("grdOrig", F).GetValue(null) + " atlasOrig " + t.GetField("atlasOrig", F).GetValue(null) + " softOrig " + t.GetField("softOrig", F).GetValue(null); } }
