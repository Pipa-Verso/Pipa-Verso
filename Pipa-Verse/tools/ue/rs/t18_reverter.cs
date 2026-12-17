using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq;
// T18: devolve as malhas originais (lista em tools/agentes_21-10/T18_piso_lojas/antes/estado_malhas_antes.tsv)
public static class Script { public static string Run() {
  var sb=new StringBuilder(); var L=System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/antes/estado_malhas_antes.tsv");
  foreach (var l in L) { var c=l.Split('\t'); if (c.Length<4) continue; var go=GameObject.Find(c[0]); var gid=c[3].Substring(4);
    if(!go){ sb.AppendLine("nao achei "+c[0]); continue; } GlobalObjectId id; if(!GlobalObjectId.TryParse(gid,out id)){ sb.AppendLine("gid ruim "+c[0]); continue; }
    var m=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Mesh; if(!m){ sb.AppendLine("malha nao achada "+c[0]); continue; }
    var mf=go.GetComponent<MeshFilter>(); mf.sharedMesh=m; PrefabUtility.RecordPrefabInstancePropertyModifications(mf); EditorUtility.SetDirty(mf); sb.AppendLine("ok "+c[0]+" <- "+m.name); }
  var cena=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); sb.AppendLine("salva="+EditorSceneManager.SaveScene(cena)); return sb.ToString(); } }
