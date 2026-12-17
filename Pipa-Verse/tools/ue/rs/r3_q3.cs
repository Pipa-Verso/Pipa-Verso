using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run(){ var sb=new StringBuilder();
  foreach(var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.GetType().Name=="AberturasInstanciadas")){
    var so=new SerializedObject(comp); var pp=so.FindProperty("Pecas"); sb.AppendLine(comp.name+" dados="+AssetDatabase.GetAssetPath(so.FindProperty("Dados").objectReferenceValue));
    for(int i=0;i<pp.arraySize;i++){ var e=pp.GetArrayElementAtIndex(i); var m=e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; var mm=e.FindPropertyRelative("Materiais");
      sb.AppendLine(i+" "+(m?m.name+" v"+m.vertexCount+" t"+m.triangles.Length/3+" sm"+m.subMeshCount+" b="+m.bounds.min.ToString("F2")+".."+m.bounds.max.ToString("F2")+" "+AssetDatabase.GetAssetPath(m):"-")+" mats="+string.Join(",",Enumerable.Range(0,mm.arraySize).Select(k=>{var o=mm.GetArrayElementAtIndex(k).objectReferenceValue; return o?o.name:"null";})));
      if(m && m.name.StartsWith("PlantaGLB")) for(int s=0;s<m.subMeshCount;s++){ var t=m.GetTriangles(s); var v=m.vertices; float a=1e9f,b=-1e9f; foreach(var x in t){a=Mathf.Min(a,v[x].y);b=Mathf.Max(b,v[x].y);} sb.AppendLine($"   sub{s} t{t.Length/3} y {a:F2}..{b:F2}"); } } }
  return sb.ToString(); } }
