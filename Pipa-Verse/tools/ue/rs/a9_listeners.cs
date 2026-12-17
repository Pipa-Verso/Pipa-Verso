using UnityEngine; using UnityEngine.InputSystem; using System.Reflection; using System.Linq;
public static class Script { public static string Run(){ var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
 var mgr=typeof(InputSystem).GetField("s_Manager",F)?.GetValue(null) ?? typeof(InputSystem).GetProperty("manager",F)?.GetValue(null); if(mgr==null) return "sem manager";
 string s=""; foreach(var f in mgr.GetType().GetFields(F)){ if(!f.Name.ToLower().Contains("beforeupdate")) continue; var v=f.GetValue(mgr); s+=f.Name+":"+v?.GetType().Name+" ";
  foreach(var ff in v?.GetType().GetFields(F)??new FieldInfo[0]) s+=" {"+ff.Name+"}"; var cb=v?.GetType().GetField("m_Callbacks",F)?.GetValue(v); var arr=cb?.GetType().GetField("firstValue",F)?.GetValue(cb) as System.Delegate; if(arr!=null) s+=" first="+arr.Method.DeclaringType.Assembly.GetName().Name+"."+arr.Method.Name; var other=cb?.GetType().GetField("additionalValues",F)?.GetValue(cb) as System.Array; System.Array arr2=other; var len=(object)null;
  if(arr2!=null) for(int i=0;i<arr2.Length;i++){ var d=arr2.GetValue(i) as System.Delegate; if(d!=null) s+=" ["+d.Method.DeclaringType.Assembly.GetName().Name+"."+d.Method.Name+"]"; } }
 return s; } }
