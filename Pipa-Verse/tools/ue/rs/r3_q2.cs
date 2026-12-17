using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run(){ var sb=new StringBuilder(); var g=GameObject.Find("Lojas_Rodas/PF_loja_bikes_vila");
  foreach(var mf in g.GetComponentsInChildren<MeshFilter>()) sb.AppendLine(mf.name+" "+AssetDatabase.GetAssetPath(mf.sharedMesh)+" pos="+mf.transform.position.ToString("F3")+" rot="+mf.transform.rotation.eulerAngles.ToString("F2")+" esc="+mf.transform.lossyScale.ToString("F3"));
  sb.AppendLine("raiz "+g.transform.position.ToString("F3")+" "+g.transform.rotation.eulerAngles+" "+g.transform.lossyScale+" prefab="+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g)); return sb.ToString(); } }
