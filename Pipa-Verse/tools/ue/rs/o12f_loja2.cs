using UnityEngine; using System.Reflection;
public static class Script { const string ARG="estado"; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
  if(ARG=="sair"){ var m=t.GetMethod("SairInterior",F); if(m!=null){ m.Invoke(j,null); return "saiu"; } return "sem SairInterior"; }
  if(ARG=="estado"){ var c=Object.FindFirstObjectByType<PipaVerse.UI.InstrucaoLoja>(FindObjectsInactive.Include); var go=c?c.gameObject:null;
    return $"interior={t.GetField("interiorAtual",F)?.GetValue(j)} cartao={(go?go.activeInHierarchy.ToString():"null")} transicao={t.GetField("emTransicao",F)?.GetValue(j)}"; }
  t.GetMethod("EntrarInterior",F).Invoke(j,new object[]{ARG}); return "entrando "+ARG; } }
