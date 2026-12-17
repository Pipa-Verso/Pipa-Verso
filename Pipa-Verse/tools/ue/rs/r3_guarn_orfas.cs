// R3 20/10: acha as guarnições sem abertura casada; se não há porta/janela (cena ou instanciada) dentro delas, apaga. Salva a cena se apagar.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run(){
  if(EditorApplication.isPlaying) return "Play"; var sb=new StringBuilder();
  var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); var g=vila.transform.Find("Vila_Guarnicoes").Cast<Transform>().ToList();
  var ab=new List<(Vector3 c,float w,string n)>();
  foreach(var r in vila.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Casa_")&&r.name.Contains("_Porta_"))){ var b=r.bounds; ab.Add((b.center,Mathf.Max(b.size.x,b.size.z),r.name)); }
  foreach(var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.GetType().Name=="AberturasInstanciadas")){
    var so=new SerializedObject(comp); var pp=so.FindProperty("Pecas"); var d=so.FindProperty("Dados").objectReferenceValue as TextAsset; if(!d) continue; var bt=d.bytes; int p=0;
    for(int q=0;q<pp.arraySize&&p<bt.Length;q++){ var m=pp.GetArrayElementAtIndex(q).FindPropertyRelative("Perto").objectReferenceValue as Mesh; int n=System.BitConverter.ToInt32(bt,p); p+=4;
      for(int i=0;i<n;i++){ var M=new Matrix4x4(); for(int k=0;k<16;k++){ M[k/4,k%4]=System.BitConverter.ToSingle(bt,p); p+=4; } if(!m||!(m.name.StartsWith("AbGLB_janela")||m.name.StartsWith("AbGLB_porta"))) continue;
        ab.Add((M.MultiplyPoint3x4(m.bounds.center), m.bounds.size.x*M.MultiplyVector(Vector3.right).magnitude, m.name)); } } }
  int apag=0; var matar=new List<Transform>();
  foreach(var t in g){ var perto=ab.Where(a=>Mathf.Abs(Vector3.Dot(a.c-t.position,t.forward))<0.3f && Mathf.Abs(Vector3.Dot(a.c-t.position,t.right))<0.25f && a.c.y>t.position.y && a.c.y<t.position.y+2.6f).ToList();
    bool casou=perto.Any(a=>Mathf.Abs(Vector3.Dot(a.c-t.position,t.right))<0.005f);
    if(casou) continue;
    if(perto.Count==0){ sb.AppendLine($"  {t.name} @{t.position:F2}: sem porta/janela -> apagada"); matar.Add(t); }
    else { var a=perto.OrderBy(x=>Mathf.Abs(Vector3.Dot(x.c-t.position,t.right))).First(); sb.AppendLine($"  {t.name} @{t.position:F2}: abertura {a.n} desvio centro {Mathf.Abs(Vector3.Dot(a.c-t.position,t.right))*1000:F1} mm, alturas pé guarn {t.position.y:F2} centro abertura {a.c.y:F2}"); } }
  foreach(var t in matar){ Object.DestroyImmediate(t.gameObject); apag++; }
  if(apag>0){ var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); }
  return $"guarnições={g.Count} apagadas={apag}\n"+sb; } }
