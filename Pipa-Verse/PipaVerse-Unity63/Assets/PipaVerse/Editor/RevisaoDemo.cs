using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

namespace PipaVerse.Editor
{
    public static class RevisaoDemo
    {
        const string Pasta = "Assets/PipaVerse/Cenario/RevisaoBlender";
        [Serializable] class Dados { public Malha[] malhas; }
        [Serializable] class Malha { public string nome; public float[] vertices; public int[] triangulos; public bool metal; }
        [MenuItem("Pipa Verse/Revisao/Aplicar assets Blender")]
        public static void Aplicar()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Saia do Play Mode para salvar a cena.");
            var data = JsonUtility.FromJson<Dados>(File.ReadAllText(Pasta + "/escadas_blender.json"));
            if (data.malhas == null || data.malhas.Length < 12) throw new Exception("Exportacao Blender incompleta");
            var old = GameObject.Find("EscadasBlender");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject("EscadasBlender");
            foreach (var m in data.malhas)
            {
                var mesh = new Mesh { name = m.nome, indexFormat = IndexFormat.UInt32 };
                var v = new Vector3[m.vertices.Length / 3];
                for (int i = 0; i < v.Length; i++) v[i] = new Vector3(m.vertices[3*i],m.vertices[3*i+1],m.vertices[3*i+2]);
                mesh.vertices = v; mesh.triangles = m.triangulos; mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var path = Pasta + "/" + m.nome + ".asset";
                var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (saved == null) { AssetDatabase.CreateAsset(mesh,path); saved = mesh; }
                else { EditorUtility.CopySerialized(mesh,saved); EditorUtility.SetDirty(saved); UnityEngine.Object.DestroyImmediate(mesh); }
                var go = new GameObject(m.nome); go.transform.SetParent(root.transform,false); go.isStatic = true;
                go.AddComponent<MeshFilter>().sharedMesh = saved;
                go.AddComponent<MeshRenderer>().sharedMaterial = Material(m.metal);
                go.AddComponent<MeshCollider>().sharedMesh = saved;
            }
            // Replace building accesses only when they are present in this Blender export.
            if(data.malhas.Any(x=>x.nome.StartsWith("Escada_") && int.Parse(x.nome.Substring(7))>1466))
            {
                var predios = GameObject.Find("EscadasPredios"); if(predios!=null) predios.SetActive(false);
            }
            ImportadorVasos.Colocar();
            AssetDatabase.SaveAssets(); Physics.SyncTransforms();
            VerificarEscadas();
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
            Debug.Log("REVISAO_APLICADA malhas="+data.malhas.Length);
        }
        static Material Material(bool metal)
        {
            var path=Pasta+(metal?"/Corrimao.mat":"/Concreto.mat");
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",metal?new Color(.12f,.14f,.15f):new Color(.55f,.49f,.4f));m.SetFloat("_Smoothness",metal?.3f:.08f);EditorUtility.SetDirty(m);return m;
        }
        [MenuItem("Pipa Verse/Revisao/Verificar escadas")]
        public static void VerificarEscadas()
        {
            int samples=0;
            foreach(var e in Escadas.Todas)
            {
                var go=GameObject.Find("Escada_"+e.id);if(go==null)throw new Exception("Escada ausente "+e.id);
                var col=go.GetComponent<MeshCollider>();
                for(int k=0;k<e.degraus;k++)
                {
                    float y=e.baseY+(k+1)*e.espelho;
                    var p=e.Ponto(e.sIni+(k+.5f)*e.piso,0,y+.2f);
                    if(!col.Raycast(new Ray(p,Vector3.down),out var hit,.35f)||Mathf.Abs(hit.point.y-y)>.015f)throw new Exception("Piso/colisao divergente "+e.id+" degrau "+k);
                    samples++;
                }
                if(GameObject.Find("Corrimao_"+e.id)==null)throw new Exception("Corrimao ausente "+e.id);
            }
            Debug.Log("ESCADAS_OK degraus="+samples);
        }
        [MenuItem("Pipa Verse/Revisao/Testar combate")]
        public static void TestarCombate()
        {
            var field=typeof(Pipa).GetField("linePts",BindingFlags.Instance|BindingFlags.NonPublic);
            var rootField=typeof(Pipa).GetField("raiz",BindingFlags.Instance|BindingFlags.NonPublic);
            var created=new List<Pipa>();
            Pipa Kite(Vector3 start,Vector3 end,float rate)
            {
                var p=new Pipa(null,Color.white){state=EstadoPipa.Voando,position=end,lineRate=rate,slack=false};created.Add(p);
                var pts=(Vector3[])field.GetValue(p);for(int i=0;i<pts.Length;i++)pts[i]=Vector3.Lerp(start,end,i/(float)(pts.Length-1));return p;
            }
            try
            {
                for(int npc=0;npc<10;npc++)
                {
                    var player=Kite(new Vector3(-5,10,0),new Vector3(5,10,0),-5);
                    var target=Kite(new Vector3(0,10,-5),new Vector3(0,10,5),0);
                    var all=new List<Pipa>{player,target};
                    for(int i=0;i<10;i++)all.Add(Kite(new Vector3(20+i*3,10,20),new Vector3(20+i*3,20,20),0));
                    var combat=new CombateLinha();bool cut=false;
                    for(int step=0;step<180&&!cut;step++)cut=combat.Update(1f/60f,all.ToArray()).Any(e=>e.corte&&e.loser==target&&e.winner==player);
                    if(!cut)throw new Exception("NPC nao cortavel "+npc);
                }
                var a=Kite(new Vector3(-5,30,0),new Vector3(5,30,0),0);
                var b=Kite(new Vector3(0,30,-5),new Vector3(0,30,5),-5);
                var c=new CombateLinha();bool playerCut=false;for(int i=0;i<180&&!playerCut;i++)playerCut=c.Update(1f/60f,new[]{a,b}).Any(e=>e.corte&&e.loser==a);
                if(!playerCut)throw new Exception("Jogador invulneravel");
                Debug.Log("COMBATE_OK 10 NPCs com pipas distantes + jogador cortavel");
            }
            finally{foreach(var p in created)UnityEngine.Object.DestroyImmediate((GameObject)rootField.GetValue(p));}
        }
        public static void Foto(string nome,Vector3 position,Vector3 target)
        {
            var go=new GameObject("CameraVerificacao");var cam=go.AddComponent<Camera>();cam.transform.position=position;cam.transform.LookAt(target);cam.fieldOfView=52;cam.nearClipPlane=.05f;cam.farClipPlane=300;
            go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(1);
            var rt=new RenderTexture(1280,960,24);cam.targetTexture=rt;var prev=RenderTexture.active;
            try{cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,960,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,960),0,0);tex.Apply();Directory.CreateDirectory("../production/revisao-2026-09-27");File.WriteAllBytes("../production/revisao-2026-09-27/"+nome+".png",tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);}
            finally{RenderTexture.active=prev;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);}
        }
    }
}

