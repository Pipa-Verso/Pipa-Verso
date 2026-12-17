using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var sb=new System.Text.StringBuilder();
  foreach (var n in new[]{"Asfalto","Calcadas","Canteiros_centrais","Preenchimento_frestas","Ilhas_rotatorias","Quadras_novas_lotes","Calcada_encosto_T1"}) {
   var t = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(q => q.name==n && q.gameObject.scene.IsValid());
   if (t==null){sb.Append(n+":-- ");continue;}
   sb.Append(n+": layer="+LayerMask.LayerToName(t.gameObject.layer)+" cols="+string.Join(",",t.GetComponents<Collider>().Select(c=>c.GetType().Name+(c is MeshCollider mc && mc.sharedMesh? ":"+mc.sharedMesh.name:"")+(c.enabled?"":"(off)")))+" static="+t.gameObject.isStatic+" | ");
  }
  sb.Append(" mascara="+PipaVerse.Tri.MascaraCenario);
  // teste raycast
  var ci=System.Globalization.CultureInfo.InvariantCulture;
  Physics.SyncTransforms();
  foreach (var p in new[]{new Vector2(-180.96f,81.44f), new Vector2(-194.75f,163f)}) { if (Physics.Raycast(new Vector3(p.x,200,p.y),Vector3.down,out var h,400f,PipaVerse.Tri.MascaraCenario,QueryTriggerInteraction.Ignore)) sb.Append(" hit "+h.collider.name+" y="+h.point.y.ToString("F3")+" tri="+h.triangleIndex); else sb.Append(" nohit"); }
  return sb.ToString(); } }
