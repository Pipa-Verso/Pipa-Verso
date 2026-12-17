// T3 CORRETOR: posições extras no quadro 1672x941 (centro do avatar na tela, amigos, placas, vaga, cartões, evento) + rotação/inclinação.
using UnityEngine;
public static class Script { public static string Run(){ if(!Application.isPlaying) return "fora do Play";
  var lobby=GameObject.Find("LobbyOnline/Lobby/quadro"); if(lobby==null) return "sem quadro"; var q=(RectTransform)lobby.transform; var s=new System.Text.StringBuilder(); var c=new Vector3[4];
  float sc=Mathf.Min(Screen.width/1672f,Screen.height/941f); s.Append($"tela={Screen.width}x{Screen.height} s={sc:F3} quadroEscala={q.lossyScale.x:F3} | ");
  foreach(Transform t0 in q){ var t=t0 as RectTransform; if(t==null||!t.gameObject.activeInHierarchy) continue; t.GetWorldCorners(c); var a=q.InverseTransformPoint(c[1]); var b=q.InverseTransformPoint(c[3]);
   s.Append($"{t.name}={a.x+836f:F0},{470.5f-a.y:F0} {b.x-a.x:F0}x{a.y-b.y:F0} rot={t.localEulerAngles.z:F1} | "); }
  var cam=Camera.allCameras; foreach(var k in cam) s.Append("cam:").Append(k.name).Append(' ');
  foreach(var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)){ var cm=Camera.main; if(cm==null) break; var bb=r.bounds; var p=cm.WorldToScreenPoint(bb.center); var lo=cm.WorldToScreenPoint(new Vector3(bb.center.x,bb.min.y,bb.center.z)); var hi=cm.WorldToScreenPoint(new Vector3(bb.center.x,bb.max.y,bb.center.z));
   s.Append($"| SMR {r.transform.root.name}/{r.name} xRef={p.x/sc:F0} pésRef={(Screen.height-lo.y)/sc:F0} cabeçaRef={(Screen.height-hi.y)/sc:F0} sombra={r.shadowCastingMode} "); if(s.Length>7000) break; }
  return s.ToString(); } }
