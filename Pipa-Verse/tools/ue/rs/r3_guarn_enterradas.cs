// R3 20/10: guarnição ENTERRADA = a abertura dela está atrás da face de outra parede (porta/janela embutida na alvenaria, invisível de fora).
// Teste: raio de fora (0,6 m à frente) para trás em 3 pontos do vão; se bater numa parede antes de chegar à frente da guarnição, ela está dentro da parede -> apaga.
using UnityEngine; using UnityEditor.SceneManagement; using System.Linq; using System.Text;
public static class Script { public static string Run(){ var sb=new StringBuilder(); var r=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes").transform; var matar=new System.Collections.Generic.List<Transform>();
  foreach(Transform t in r){ var b=t.Find("LOD0").GetComponent<MeshFilter>().sharedMesh.bounds; float w=b.size.x*t.localScale.x-0.2f; float h=b.size.y*t.localScale.y; float frente=Vector3.Dot(t.position,t.forward)+b.max.z;
    int dentro=0; foreach(var fx in new[]{-0.3f,0f,0.3f}){ var o=t.position+t.right*(fx*w)+Vector3.up*(h*0.5f)+t.forward*0.6f;
      foreach(var hh in Physics.RaycastAll(o,-t.forward,0.6f+0.5f).OrderBy(x=>x.distance)){ var nn=hh.collider.name; if(!(nn.Contains("_Paredes")||nn.EndsWith("_Tijolo")||nn.Contains("_Liso")||nn.Contains("_Laje"))) continue;
        if(Vector3.Dot(hh.point,t.forward)>frente+0.01f) dentro++; break; } }
    if(dentro>=2){ matar.Add(t); sb.AppendLine($"  {t.name} @{t.position:F2}: vão atrás da face da parede (enterrado) -> apagada"); } }
  foreach(var t in matar) Object.DestroyImmediate(t.gameObject);
  if(matar.Count>0){ var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); }
  return $"guarnições conferidas={r.childCount+matar.Count}, enterradas apagadas={matar.Count}\n"+sb; } }
