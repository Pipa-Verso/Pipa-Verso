using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var j = GameObject.Find("Jogador"); var p0 = j.transform.position;
  var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave;
  go.transform.position = p0 + Vector3.up*0.5f;
  var cc = go.AddComponent<CharacterController>(); cc.radius=0.32f; cc.height=1.84f; cc.center=new Vector3(0,0.92f,0); cc.stepOffset=0.2f; cc.slopeLimit=50; cc.skinWidth=0.02f; cc.minMoveDistance=0;
  Physics.SyncTransforms();
  string s = $"jog={p0} layerJog={j.layer} ";
  for (int i=0;i<50;i++){ var f = cc.Move(new Vector3(0.05f,-0.35f,0)); if(i==0) s+=$"f0={f} gr={cc.isGrounded} "; }
  s += $"fim={go.transform.position} gr={cc.isGrounded}";
  Object.DestroyImmediate(go); return s;
}}
