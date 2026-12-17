using System.Collections.Generic;
using PipaVerse.AvatarProprio;
using UnityEngine;

namespace PipaVerse.Lobby
{
    /// <summary>
    /// 12/12/2026 (T3, lobby online V4): retratos (rosto e ombros) do perfil, da lista de amigos e do grupo — o MESMO método do
    /// retrato do HUD da cidade (JogoVida.AtualizarRetrato): câmera própria DESLIGADA, só a camada do jogador, fundo de céu, luz de
    /// estúdio acesa só durante a foto e um Render() por foto (nenhuma câmera desenhando a cada quadro). A foto é uma imagem parada;
    /// só é tirada de novo quando a ficha muda. Amigo fora do palco: o avatar dele é montado só para a foto (longe, sem sombra) e
    /// destruído em seguida. Sem ficha (conta sem personagem): sem foto — nunca o Digo no lugar.
    /// </summary>
    public class RetratoLobby : MonoBehaviour
    {
        const int TAM = 192;
        static readonly Vector3 ESTUDIO = new Vector3(0f, -200f, 0f);   // longe do palco: a foto de ficha avulsa não aparece em nada

        Camera cam; Light luz;
        readonly Dictionary<string, (string ficha, RenderTexture rt)> fotos = new Dictionary<string, (string, RenderTexture)>();

        void Garantir()
        {
            if (cam != null) return;
            var go = new GameObject("CameraRetratoLobby");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.56f, 0.76f, 0.94f, 1f);   // o céu do retrato do HUD
            cam.cullingMask = 1 << Tri.CamadaJogador;
            cam.fieldOfView = 26f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 5f;
            cam.allowHDR = false;
            var dc = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            dc.renderPostProcessing = false; dc.renderShadows = false; dc.SetRenderer(1);
            var lg = new GameObject("LuzRetratoLobby");
            lg.transform.SetParent(go.transform, false);
            lg.transform.localRotation = Quaternion.Euler(18f, -20f, 0f);
            luz = lg.AddComponent<Light>();
            luz.type = LightType.Directional; luz.intensity = 1.1f; luz.color = new Color(1f, 0.97f, 0.92f);
            luz.cullingMask = 1 << Tri.CamadaJogador; luz.shadows = LightShadows.None; luz.enabled = false;
        }

        /// <summary>Foto já tirada desta conta com esta ficha (null = ainda não).</summary>
        public RenderTexture Foto(string id, string ficha) => fotos.TryGetValue(id, out var f) && f.ficha == ficha ? f.rt : null;

        /// <summary>Foto do avatar montado (no palco), de frente para o rosto, como o retrato do HUD.</summary>
        public RenderTexture Fotografar(string id, string ficha, Animator anim)
        {
            if (anim == null || !anim.isHuman) return null;
            var cabeca = anim.GetBoneTransform(HumanBodyBones.Head);
            if (cabeca == null) return null;
            Garantir();
            if (!fotos.TryGetValue(id, out var f) || f.rt == null)
                f = (ficha, new RenderTexture(TAM, TAM, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "retrato_lobby_" + id });
            f.ficha = ficha;
            fotos[id] = f;
            var raiz = anim.transform;
            float esc = Mathf.Max(0.3f, raiz.lossyScale.y);
            var frente = raiz.forward; frente.y = 0f; if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward; frente.Normalize();
            var alvo = cabeca.position + Vector3.up * 0.07f * esc;
            cam.transform.position = alvo + frente * 1.3f * esc + Vector3.up * 0.04f * esc;
            cam.transform.rotation = Quaternion.LookRotation(alvo - cam.transform.position, Vector3.up);
            cam.farClipPlane = 1.3f * esc + 0.6f * esc;   // só a pessoa da foto (os outros ficam fora do alcance)
            cam.targetTexture = f.rt;
            luz.enabled = true;
            cam.Render();
            luz.enabled = false;
            cam.targetTexture = null;
            return f.rt;
        }

        /// <summary>
        /// Foto de um amigo que não está no palco: monta a ficha longe de tudo (qualidade normal: a baixa vinha sem cabelo), na pose parada do jogador (1º quadro do idle_peso),
        /// fotografa e destrói. null = sem ficha ou peça faltando.
        /// </summary>
        public RenderTexture FotografarFicha(string id, string ficha)
        {
            if (string.IsNullOrEmpty(ficha)) return null;
            var pronta = Foto(id, ficha);
            if (pronta != null) return pronta;
            GameObject go = null;
            try { go = MontadorAvatar.Montar(ficha, "RetratoLobby", null, false); }
            catch (System.Exception e) { Debug.LogWarning("[Lobby] retrato: " + e.Message); }
            if (go == null) return null;
            try
            {
                go.transform.position = ESTUDIO;
                go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Tri.CamadaJogador;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var anim = go.GetComponentInChildren<Animator>();
                if (anim == null || !anim.isHuman) return null;
                var parado = PosePadrao();
                if (parado != null) { anim.applyRootMotion = false; parado.SampleAnimation(anim.gameObject, 0f); }
                return Fotografar(id, ficha, anim);
            }
            finally { Destroy(go); }
        }

        static AnimationClip idle;
        static AnimationClip PosePadrao()
        {
            if (idle != null) return idle;
            foreach (var c in Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies"))
                if (c.name == "idle_peso") { idle = c; break; }
            return idle;
        }

        public void Esquecer(string id)
        {
            if (fotos.TryGetValue(id, out var f) && f.rt != null) { f.rt.Release(); Destroy(f.rt); }
            fotos.Remove(id);
        }

        void OnDestroy()
        {
            foreach (var f in fotos.Values) if (f.rt != null) { f.rt.Release(); Destroy(f.rt); }
            fotos.Clear();
        }
    }
}
