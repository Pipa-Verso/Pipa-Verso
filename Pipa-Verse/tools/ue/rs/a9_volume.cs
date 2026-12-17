// 12/11 (a9): nível (pico e RMS em dBFS) do "tec" da linha x o "plim" do corte x os sons da cidade que estão tocando agora
using UnityEngine; using System.Text;
public static class Script {
 static string N(AudioClip c, float vol){ if(c==null) return "null"; var d=new float[c.samples*c.channels]; c.GetData(d,0); double s=0; float pk=0; int n=0;
  for(int i=0;i<d.Length;i++){ float a=Mathf.Abs(d[i]); if(a>pk) pk=a; } float lim=pk*0.05f; for(int i=0;i<d.Length;i++){ if(Mathf.Abs(d[i])<lim) continue; s+=d[i]*d[i]; n++; }
  float rms=(float)System.Math.Sqrt(s/Mathf.Max(1,n)); return $"{c.name} dur={c.length:F2}s pico={20*Mathf.Log10(pk*vol+1e-6f):F1}dB rms_ativo={20*Mathf.Log10(rms*vol+1e-6f):F1}dB (vol {vol:F2})"; }
 public static string Run(){ var sb=new StringBuilder();
  var tec=Resources.Load<AudioClip>("Sons/linha_cortando"); sb.Append("TEC: "+N(tec,0.55f)+" | ");
  sb.Append("PLIM: "+N(PipaVerse.Audio.SomPlim.Clip,0.6f)+" | OUTROS: ");
  int k=0; foreach(var a in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)){ if(!a.isPlaying||a.clip==null||k>=8) continue; if(Vector3.Distance(a.transform.position,Camera.main.transform.position)>40f && a.spatialBlend>0.5f) continue; sb.Append(N(a.clip,a.volume)+" esp="+a.spatialBlend.ToString("F1")+"; "); k++; }
  return sb.ToString(); } }
