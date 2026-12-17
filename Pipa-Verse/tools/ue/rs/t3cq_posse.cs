// T3 CORRETOR: ARG "sortear" chama o Aleatório do espelho aberto; ARG "ver" confere as peças vestidas contra a posse (grátis/bag/já salva).
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { const string ARG="@ARG@"; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ if(!Application.isPlaying) return "fora do Play"; var l=PipaVerse.Lobby.LobbyOnline.Atual; if(l==null) return "sem lobby";
  if(ARG=="sortear"){ var c=Object.FindFirstObjectByType<PipaVerse.Demo.CriacaoGenies>(); if(c==null) return "sem criacao"; c.GetType().GetMethod("Aleatorio",F).Invoke(c,null); return "sorteou"; }
  var palco=l.GetType().GetField("palco",F).GetValue(l); var pr=palco.GetType().GetProperty("Principal",F).GetValue(palco);
  string fic=(string)pr.GetType().GetMethod("Definicao",F).Invoke(pr,null); var j=Newtonsoft.Json.Linq.JObject.Parse(fic);
  var posse=l.GetType().GetMethod("Posse",F); var cat=PipaVerse.AvatarProprio.CatalogoAvatar.Instancia; var s=new System.Text.StringBuilder(); int pagas=0, ruins=0;
  foreach(var x in j["equippedAssetIds"]){ var id=(string)x; var e=cat.Entrada(id); int p=e==null?-1:e.precoLoja; bool ok=e==null||(bool)posse.Invoke(l,new object[]{e}); if(p>0) pagas++; if(!ok) ruins++; s.Append(id).Append('(').Append(p).Append(ok?"":" FORA_DA_POSSE").Append(") "); }
  return $"pagas={pagas} fora_da_posse={ruins} | {s}"; } }
