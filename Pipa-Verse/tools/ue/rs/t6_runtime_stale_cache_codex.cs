using System; using System.Reflection; using System.Linq; using UnityEngine; using UnityEngine.SceneManagement; using PipaVerse; using PipaVerse.Demo;
public static class Script {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
 static object Get(object o,string n){for(var t=o.GetType();t!=null;t=t.BaseType){var f=t.GetField(n,F);if(f!=null)return f.GetValue(o);}return null;}
 static void Set(object o,string n,object v){for(var t=o.GetType();t!=null;t=t.BaseType){var f=t.GetField(n,F);if(f!=null){f.SetValue(o,v);return;}}throw new MissingFieldException(n);}
 static MethodInfo Method(object o,string n){for(var t=o.GetType();t!=null;t=t.BaseType){var m=t.GetMethod(n,F);if(m!=null)return m;}throw new MissingMethodException(n);}
 public static string Run(){
  if(!Application.isPlaying||SceneManager.GetActiveScene().name!="ReeloCity"||!EstadoDemo.SemGravar||!EstadoDemo.SemGravarTeste)return "ABORT: Play/scene/save guard";
  var j=UnityEngine.Object.FindFirstObjectByType<Jogo>(); if(j==null)return "ABORT: no Jogo";
  var id="pipa_p40_lapis_07"; var skin=Catalogo.De(id); var p=(Pipa)Get(j,"pipa"); var est=(EstadoDemo)Get(j,"estado"); if(skin==null||p==null||est?.equip==null)return "ABORT: skin/equipment/pipa missing";
  var pe=Equip.PipaEquipada(est.equip); if(pe==null)return "ABORT: equipped item missing";
  var added=!est.equip.skins.Contains(id); var oldSkin=pe.skin; var oldMat=pe.material; var oldCache=(string)Get(j,"pipaModeloAplicado"); var oldModel=p.ModeloAtual; bool recovered=false;
  try{
   if(added)est.equip.skins.Add(id); pe.skin=id; pe.material=skin.material;
   Set(j,"pipaModeloAplicado","ref:"+skin.modeloRef);
   p.TrocarModelo(PipaRealista.PADRAO,null,Color.white,Color.white);
   var forced=p.ModeloAtual; Method(j,"AplicarPipaEquipada").Invoke(j,null);
   var actual=p.ModeloAtual; var expected="ref:"+skin.modeloRef; recovered=actual==expected;
   return $"stale-cache runtime check: cached=ref:{skin.modeloRef}; forcedModel={forced}; expected={expected}; actual={actual}; recovered={recovered}; scene=ReeloCity; SemGravar=True; gameplay action=none";
  }finally{
   pe.skin=oldSkin; pe.material=oldMat; if(added)est.equip.skins.Remove(id);
   Method(j,"AplicarPipaEquipada").Invoke(j,null);
   if(!string.IsNullOrEmpty(oldCache))Set(j,"pipaModeloAplicado",oldCache);
  }
 }
}
