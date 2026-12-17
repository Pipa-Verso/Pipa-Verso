using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run(){ var sb=new StringBuilder();
  foreach(var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(l=>l.type==LightType.Directional)) sb.AppendLine("luz "+l.name+" rot="+l.transform.eulerAngles+" int="+l.intensity+" cor="+l.color);
  sb.AppendLine("ambiente="+RenderSettings.ambientMode+" "+RenderSettings.ambientLight+" sky="+(RenderSettings.skybox?RenderSettings.skybox.name:"-")+" sol="+(RenderSettings.sun?RenderSettings.sun.name:"-"));
  foreach(var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(m=>m.GetType().Name.Contains("Ciclo")||m.GetType().Name.Contains("DiaNoite"))) sb.AppendLine("ciclo "+m.GetType().FullName+" em "+m.name+" exec="+(m.GetType().GetCustomAttributes(typeof(ExecuteAlways),true).Length>0));
  var g=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes").transform.Cast<Transform>().Where(t=>t.name.Contains("G49")).Select(t=>t.name+t.position.ToString("F2")+t.forward.ToString("F0"));
  sb.AppendLine(string.Join("\n",g)); var p=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Casas/Casa_G49_Porta_06").transform; sb.AppendLine("porta06 pos="+p.position.ToString("F3")+" rot="+p.eulerAngles+" esc="+p.localScale);
  return sb.ToString(); } }
