// Só LEITURA da cena (modo edição): exporta em OBJ o entorno do campinho da Vila (traves, grama, muros, casas)
// para montar a vista no Blender. Coordenadas Blender = (x_u, z_u, y_u); triângulos invertidos.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.IO; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/campinho/contexto";
  static string P(Transform t){ var s=t.name; while(t.parent!=null){t=t.parent; s=t.name+"/"+s;} return s; }
  static string F(float v)=>v.ToString("0.####",CultureInfo.InvariantCulture);
  public static string Run(){
    var box=new Bounds(new Vector3(37,10,8),new Vector3(64,24,70));
    var obj=new StringBuilder(); var mats=new Dictionary<string,string>(); int vbase=1; int nobj=0, ntri=0;
    foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
      if(!r.enabled||!r.gameObject.activeInHierarchy) continue;
      if(!r.bounds.Intersects(box)) continue;
      var mf=r.GetComponent<MeshFilter>(); if(mf==null||mf.sharedMesh==null) continue;
      var m=mf.sharedMesh; if(!m.isReadable) continue;
      var path=P(r.transform); if(path.StartsWith("Moradores")) continue;
      var tr=r.transform; var vs=m.vertices; var uv=m.uv; var wv=new Vector3[vs.Length]; for(int i=0;i<vs.Length;i++) wv[i]=tr.TransformPoint(vs[i]);
      bool any=false; var sbo=new StringBuilder(); var used=new Dictionary<int,int>(); var faces=new StringBuilder();
      for(int s=0;s<m.subMeshCount;s++){
        var mat= s<r.sharedMaterials.Length? r.sharedMaterials[s]:null; string mn=mat?mat.name:"sem";
        if(mat&&!mats.ContainsKey(mn)){
          Texture t=null; foreach(var p in new[]{"_MapaCor","_BaseMap","_MainTex"}) if(mat.HasProperty(p)&&mat.GetTexture(p)){t=mat.GetTexture(p);break;}
          Color c=Color.white; foreach(var p in new[]{"_Cor","_BaseColor","_Color"}) if(mat.HasProperty(p)){c=mat.GetColor(p);break;}
          float met= mat.HasProperty("_Metros")?mat.GetFloat("_Metros"):0;
          mats[mn]=$"{{\"tex\":\"{(t?Path.GetFullPath(AssetDatabase.GetAssetPath(t)).Replace("\\","/"):"")}\",\"cor\":[{F(c.r)},{F(c.g)},{F(c.b)},{F(c.a)}],\"metros\":{F(met)},\"shader\":\"{mat.shader.name}\"}}";
        }
        var tris=m.GetTriangles(s); bool head=false;
        for(int i=0;i<tris.Length;i+=3){
          var a=wv[tris[i]]; var b=wv[tris[i+1]]; var c=wv[tris[i+2]]; var ce=(a+b+c)/3f;
          if(!box.Contains(ce)) continue;
          if(!head){ faces.AppendLine("usemtl "+mn); head=true; }
          var idx=new[]{tris[i],tris[i+2],tris[i+1]}; var o=new int[3];
          for(int k=0;k<3;k++){ if(!used.TryGetValue(idx[k],out o[k])){ o[k]=vbase+used.Count; used[idx[k]]=o[k]; } }
          faces.AppendLine($"f {o[0]}/{o[0]} {o[1]}/{o[1]} {o[2]}/{o[2]}"); ntri++; any=true;
        }
      }
      if(!any) continue;
      obj.AppendLine("o "+path.Replace(' ','_'));
      foreach(var kv in used.OrderBy(k=>k.Value)){ var w=wv[kv.Key]; obj.AppendLine($"v {F(w.x)} {F(w.z)} {F(w.y)}"); }
      foreach(var kv in used.OrderBy(k=>k.Value)){ var t= uv!=null&&uv.Length>kv.Key? uv[kv.Key]:Vector2.zero; obj.AppendLine($"vt {F(t.x)} {F(t.y)}"); }
      obj.Append(faces); vbase+=used.Count; nobj++;
    }
    Directory.CreateDirectory(SAIDA);
    File.WriteAllText(SAIDA+"/contexto.obj",obj.ToString());
    File.WriteAllText(SAIDA+"/materiais.json","{"+string.Join(",",mats.Select(k=>$"\"{k.Key}\":{k.Value}"))+"}");
    return $"objetos {nobj} triangulos {ntri} materiais {mats.Count}";
  }
}
