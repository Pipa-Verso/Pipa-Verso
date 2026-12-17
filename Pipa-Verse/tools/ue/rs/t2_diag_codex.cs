using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.SceneManagement; using PipaVerse;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 public static string Run(){ var j=Object.FindFirstObjectByType<Jogo>(); var p=Object.FindFirstObjectByType<Jogador>(); var b=new StringBuilder(); var c=Camera.main;
 b.Append("scene=").Append(SceneManager.GetActiveScene().name).Append(" playing=").Append(Application.isPlaying).Append(" tela=").Append(typeof(Jogo).GetField("tela",F)?.GetValue(j)).Append(" player=").Append(p?.transform.position.ToString("F2")).Append(" bairros=").Append(GameObject.Find("ReeloCityBairros")!=null);
 b.Append(" mainCam=").Append(c?c.name:"null"); if(c) b.Append(" enabled=").Append(c.enabled).Append(" active=").Append(c.gameObject.activeInHierarchy).Append(" clear=").Append(c.clearFlags).Append(" mask=").Append(c.cullingMask).Append(" pos=").Append(c.transform.position.ToString("F2")).Append(" fwd=").Append(c.transform.forward.ToString("F2"));
 var rf=typeof(Jogo).GetField("rig",F); var rig=rf?.GetValue(j); if(rig!=null) b.Append(" rigFirstPerson=").Append(rig.GetType().GetField("primeiraPessoa",F)?.GetValue(rig)).Append(" rigCam=").Append(rig.GetType().GetField("camera",F)?.GetValue(rig));
 b.Append(" cameras="); foreach(var x in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) b.Append(x.name).Append(":").Append(x.enabled).Append(";"); return b.ToString(); }
}
