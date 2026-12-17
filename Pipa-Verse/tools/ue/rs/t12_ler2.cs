// [20/10/2026] T12 — só leitura: todos os triângulos (menos casas/rede elétrica) na caixa x 28..118, z 292..348 + colisores
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var I=System.Globalization.CultureInfo.InvariantCulture; string D="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T12/";
    var tri=new StringBuilder(); var inf=new StringBuilder(); int nt=0;
    foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
      if(!r.enabled||!r.gameObject.activeInHierarchy) continue; var cam=P(r.transform);
      if(cam.Contains("CasasNovas")||cam.Contains("RedeEletrica")) continue;
      var b=r.bounds; if(b.max.x<28||b.min.x>118||b.max.z<292||b.min.z>348) continue;
      var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; var m=mf.sharedMesh;
      var mc=r.GetComponent<MeshCollider>();
      inf.Append(cam).Append('\t').Append(m.name).Append('\t').Append(AssetDatabase.GetAssetPath(m)).Append('\t').Append(m.isReadable).Append('\t').Append(m.vertexCount).Append('\t').Append(mc?(mc.sharedMesh?mc.sharedMesh.name:"null"):"-").Append('\t').Append(r.transform.localToWorldMatrix.ToString()).Append('\n');
      if(!m.isReadable) continue;
      var V=m.vertices; var M=r.transform.localToWorldMatrix;
      for(int s=0;s<m.subMeshCount&&s<r.sharedMaterials.Length;s++){ var mn=r.sharedMaterials[s]?r.sharedMaterials[s].name:"null"; var T=m.GetTriangles(s);
        for(int i=0;i<T.Length;i+=3){ var a=M.MultiplyPoint3x4(V[T[i]]); var b2=M.MultiplyPoint3x4(V[T[i+1]]); var c=M.MultiplyPoint3x4(V[T[i+2]]);
          var cc=(a+b2+c)/3; if(cc.x<28||cc.x>118||cc.z<292||cc.z>348) continue;
          tri.Append(r.name).Append('\t').Append(mn).Append('\t').Append(s).Append('\t').Append(string.Format(I,"{0:F3}\t{1:F3}\t{2:F3}\t{3:F3}\t{4:F3}\t{5:F3}\t{6:F3}\t{7:F3}\t{8:F3}",a.x,a.y,a.z,b2.x,b2.y,b2.z,c.x,c.y,c.z)).Append('\n'); nt++; } }
    }
    System.IO.File.WriteAllText(D+"zona_info.tsv",inf.ToString()); System.IO.File.WriteAllText(D+"zona_tris.tsv",tri.ToString());
    return "tris "+nt;
  }
}
