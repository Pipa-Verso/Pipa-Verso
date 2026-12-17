using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace PipaVerse.Demo
{
    // A cópia Android contém texturas exclusivas de UI. Nunca descarregar o material do avatar.
    public sealed class MiniaturaRoupa : MonoBehaviour
    {
        sealed class Carga
        {
            public int usuarios;
            public ResourceRequest pedido;
        }
        static readonly Dictionary<string,Carga> cargas = new Dictionary<string,Carga>();
        RawImage imagem;
        string chave;
        Carga atual;
        bool visivel;

        public static void Ligar(RawImage alvo,string caminho)
        {
            alvo.raycastTarget = false;
            alvo.color = Color.clear;
            var item = alvo.gameObject.AddComponent<MiniaturaRoupa>();
            item.imagem = alvo;
            item.chave = caminho;
            alvo.onCullStateChanged.AddListener(item.Recorte);
            // RectMask2D resolve as células fora da janela antes do primeiro pedido.
            Canvas.willRenderCanvases += item.PrimeiroQuadro;
        }

        void PrimeiroQuadro()
        {
            Canvas.willRenderCanvases -= PrimeiroQuadro;
            if (isActiveAndEnabled) Recorte(imagem.canvasRenderer.cull);
        }

        void OnEnable()
        {
            if (imagem != null) Canvas.willRenderCanvases += PrimeiroQuadro;
        }

        void Recorte(bool oculta)
        {
            visivel = !oculta && isActiveAndEnabled;
            if (!visivel) { Liberar(); return; }
            if (atual != null) return;
            if (!cargas.TryGetValue(chave,out atual))
            {
                var id = chave;
                var nova = new Carga { pedido = Resources.LoadAsync<Texture2D>(id) };
                cargas.Add(id,nova);
                atual = nova;
                nova.pedido.completed += _ => Descartar(id,nova);
            }
            atual.usuarios++;
            if (atual.pedido.isDone) Exibir(atual.pedido);
            else atual.pedido.completed += Exibir;
        }

        void Exibir(AsyncOperation op)
        {
            if (!this || !visivel || atual?.pedido != op) return;
            imagem.texture = atual.pedido.asset as Texture2D;
            imagem.color = imagem.texture ? Color.white : Color.clear;
        }

        static void Descartar(string id,Carga carga)
        {
            if (carga.usuarios != 0 || !carga.pedido.isDone ||
                !cargas.TryGetValue(id,out var encontrada) || encontrada != carga) return;
            cargas.Remove(id);
            if (carga.pedido.asset != null) Resources.UnloadAsset(carga.pedido.asset);
        }

        void Liberar()
        {
            if (atual == null) return;
            if (imagem) { imagem.texture = null; imagem.color = Color.clear; }
            atual.pedido.completed -= Exibir;
            atual.usuarios--;
            Descartar(chave,atual);
            atual = null;
        }

        void OnDisable()
        {
            Canvas.willRenderCanvases -= PrimeiroQuadro;
            visivel = false;
            Liberar();
        }
        void OnDestroy()
        {
            if (imagem) imagem.onCullStateChanged.RemoveListener(Recorte);
        }
    }
}
