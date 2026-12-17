using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run(){ var sb=new StringBuilder(); var r=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes");
  foreach(Transform t in r.transform){ var m=t.Find("LOD0").GetComponent<MeshRenderer>().sharedMaterial; sb.AppendLine(t.name+" "+m.name+" "+m.GetColor("_BaseColor")+" "+AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap"))); }
  foreach(var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.GetType().Name=="AberturasInstanciadas")){ var so=new SerializedObject(comp); var pp=so.FindProperty("Pecas");
    for(int i=0;i<pp.arraySize;i++){ var e=pp.GetArrayElementAtIndex(i); var mm=e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; if(!mm||!mm.name.StartsWith("AbGLB_janela_casa")) continue; var ma=e.FindPropertyRelative("Materiais");
      for(int k=0;k<ma.arraySize;k++){ var mt=ma.GetArrayElementAtIndex(k).objectReferenceValue as Material; sb.AppendLine(" janela mat "+k+" "+AssetDatabase.GetAssetPath(mt)+" sh="+mt.shader.name+" base="+(mt.HasProperty("_BaseColor")?mt.GetColor("_BaseColor").ToString():"-")+" tex="+(mt.HasProperty("_BaseMap")&&mt.GetTexture("_BaseMap")?AssetDatabase.GetAssetPath(mt.GetTexture("_BaseMap")):"-")); } break; } }
  return sb.ToString(); } }
