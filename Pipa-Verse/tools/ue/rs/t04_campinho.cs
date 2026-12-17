using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  var cp = GameObject.Find("ReeloCityBairros/Bairro_Vila/Campinho_Pinturas").GetComponent<Renderer>();
  sb.AppendLine($"campinho {cp.bounds.min} {cp.bounds.max}");
  var zona = cp.bounds; zona.Expand(new Vector3(30,10,30));
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if (!r.bounds.Intersects(zona)) continue; var b=r.bounds; if (b.size.x>200||b.size.z>200) {sb.AppendLine($"GRANDE {P(r.transform)} {b.min} {b.max}"); continue;}
    var c = r.GetComponent<Collider>(); var mf=r.GetComponent<MeshFilter>();
    sb.AppendLine($"{P(r.transform)} | {b.min} {b.max} sz={b.size} col={(c?c.GetType().Name+(c.enabled?"":"(off)"):"-")} mat={(r.sharedMaterial?r.sharedMaterial.name:"")} v={(mf&&mf.sharedMesh?mf.sharedMesh.vertexCount:0)} lay={LayerMask.LayerToName(r.gameObject.layer)}");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/campinho.txt", sb.ToString());
  return "ok";
}
static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
}
