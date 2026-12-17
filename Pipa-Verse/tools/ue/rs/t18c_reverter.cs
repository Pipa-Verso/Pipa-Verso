using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Globalization;
// T18 rodada 3: desfaz o t18c_corrigir.cs (volta malhas e posição listadas em tools/agentes_21-10/T18_piso_lojas/antes2/estado_antes2.tsv)
public static class Script { public static string Run() { var sb=new StringBuilder(); var CI=CultureInfo.InvariantCulture;
  foreach (var l in System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/antes2/estado_antes2.tsv")) { var c=l.Split('\t'); if (c.Length<4) continue; var go=GameObject.Find(c[0]); if(!go){ sb.AppendLine("nao achei "+c[0]); continue; }
    if (c[1].StartsWith("lp=")) { var v=c[1].Substring(3).Split(','); go.transform.localPosition=new Vector3(float.Parse(v[0],CI),float.Parse(v[1],CI),float.Parse(v[2],CI)); PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform); sb.AppendLine("ok pos "+c[0]); continue; }
    GlobalObjectId id; if(!GlobalObjectId.TryParse(c[3].Substring(4),out id)){ sb.AppendLine("gid ruim "+c[0]); continue; } var m=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Mesh; if(!m){ sb.AppendLine("malha nao achada "+c[0]); continue; }
    var mf=go.GetComponent<MeshFilter>(); mf.sharedMesh=m; PrefabUtility.RecordPrefabInstancePropertyModifications(mf); EditorUtility.SetDirty(mf); sb.AppendLine("ok "+c[0]+" <- "+m.name); }
  var cena=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); sb.AppendLine("salva="+EditorSceneManager.SaveScene(cena)); return sb.ToString(); } }
