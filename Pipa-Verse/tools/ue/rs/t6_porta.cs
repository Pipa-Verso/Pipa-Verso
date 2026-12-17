using System.Collections; using System.Reflection; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script { static readonly BindingFlags BF=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic; static bool e;
 static void B(){ if(!Application.isPlaying){InputSystem.onBeforeUpdate-=B;return;} if(InputState.currentUpdateType!=InputUpdateType.Dynamic) return; var kb=Keyboard.current; if(kb!=null) InputState.Change(kb, e? new KeyboardState(Key.E): new KeyboardState(), InputUpdateType.Dynamic); }
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); PipaVerse.Demo.Interativo p=null;
  foreach(var i in PipaVerse.Demo.Interativo.Todos) if(i!=null&&i.ativo&&i.name.StartsWith("interativo_prologo_Porta")) p=i; if(p==null) return "sem porta";
  var jog=PipaVerse.Jogador.Atual; var cs=(Vector3)typeof(PipaVerse.Jogo).GetMethod("TesteCentroDaSala",BF).Invoke(j,null);
  var d=new Vector3(cs.x-p.transform.position.x,0,cs.z-p.transform.position.z).normalized; var f=p.transform.position+d*0.6f;
  jog.Teleportar(new Vector3(f.x,p.transform.position.y,f.z)); jog.transform.rotation=Quaternion.LookRotation(-d); jog.facing=PipaVerse.Tri.YawDe(jog.transform.forward);
  InputSystem.onBeforeUpdate-=B; InputSystem.onBeforeUpdate+=B; j.StartCoroutine(C()); return "porta em "+p.transform.position.ToString("F2"); }
 static IEnumerator C(){ yield return new WaitForSecondsRealtime(1.2f); e=true; yield return null; yield return null; e=false; yield return null; yield return null; InputSystem.onBeforeUpdate-=B; } }
