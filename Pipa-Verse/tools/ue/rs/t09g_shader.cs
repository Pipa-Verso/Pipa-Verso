using UnityEngine; using UnityEditor;
// T09 (29/10): importa a cópia CapimCartao_GramaCurta e põe no material só da grama curta (o da Laje Nova não muda)
public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "recusado";
  const string P="Assets/PipaVerse/Shaders/CapimCartao_GramaCurta.shader";
  System.IO.File.Copy("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/grama3d/unity/CapimCartao_GramaCurta.shader", "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/"+P, true);
  AssetDatabase.ImportAsset(P); var sh=AssetDatabase.LoadAssetAtPath<Shader>(P); if(!sh) return "shader não importou";
  var erros=ShaderUtil.GetShaderMessageCount(sh); var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/GramaCurta/GramaCurta_Campao.mat");
  var t=m.GetColor("_Tinta"); m.shader=sh; m.SetColor("_Tinta",t); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
  return "shader "+sh.name+" mensagens="+erros+" suportado="+sh.isSupported+" material="+m.shader.name+" tinta="+m.GetColor("_Tinta"); } }
