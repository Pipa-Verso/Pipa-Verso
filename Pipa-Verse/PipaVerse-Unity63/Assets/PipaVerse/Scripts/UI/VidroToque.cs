using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    // Perfil leve. Um único material uGUI, sem câmera adicional nem cópia de tela.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class VidroToque : MaskableGraphic
    {
        public bool quente, nucleo, aro;
        const int N = 40;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float raio = Mathf.Min(r.width, r.height) * .5f;
            if (raio <= 0) return;
            float esp = Mathf.Min(raio * .16f, 1.25f);
            for (int j = 0; j < 3; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    int lado = i / (N / 2);
                    float ang = (i % (N / 2)) * Mathf.PI / (N / 2 - 1) + (lado == 0 ? -.5f : .5f) * Mathf.PI;
                    Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    Vector2 p = r.center + new Vector2((lado == 0 ? 1 : -1) * (r.width * .5f - raio), 0)
                        + d * (raio - (j == 0 ? 0 : j == 1 ? esp : esp * 2));
                    Color luz = quente ? new Color(1,.88f,.6f,.66f) : new Color(.84f,.94f,1,.78f);
                    Color sombra = quente ? new Color(.96f,.71f,.33f,.23f) : new Color(.07f,.14f,.24f,.62f);
                    float t = Mathf.Clamp01(.5f + .45f * d.y - .12f * d.x);
                    Color cor = j == 0 ? luz : Color.Lerp(sombra, luz, Mathf.Pow(t,3) * (nucleo ? 1f : .55f));
                    if (j == 0) cor.a *= .32f + .68f * t;
                    if (aro && j != 0) cor = Color.clear;
                    vh.AddVert(p, cor * color, Vector2.zero);
                    if (j == 0) continue;
                    int a = (j - 1) * N + i, b = (j - 1) * N + (i + 1) % N;
                    vh.AddTriangle(a, a + N, b);
                    vh.AddTriangle(b, a + N, b + N);
                }
            }
            if (aro) return;
            vh.AddVert(r.center, (nucleo ? new Color(.62f,.76f,.93f,.83f) :
                quente ? new Color(1f,.83f,.49f,.24f) : new Color(.11f,.19f,.31f,.47f)) * color, Vector2.zero);
            for (int i = 0; i < N; i++) vh.AddTriangle(3*N, 2*N+(i+1)%N, 2*N+i);
        }
    }
}
