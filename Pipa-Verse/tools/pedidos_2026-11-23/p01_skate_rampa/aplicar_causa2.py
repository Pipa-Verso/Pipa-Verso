# P01 24/11/2026 20:1x — 2ª passada da causa, medida no bloco 0 da final8 (mesmo Play):
#  - roda enterrada 1–3 mm no pé e no topo da funbox: o apoio rígido lia o chão na vertical das rodas na posição do shape RETO
#    (só a guinada); com o shape inclinado 18° o ponto de baixo de cada roda anda ~1 cm, e na junção rampa × plano o chão ali é
#    mais alto. Agora, depois do caimento, refaz a leitura no ponto de baixo REAL de cada roda (shape já inclinado) e sobe o que faltar.
#  - shape 1,7 mm no topo da funbox: o baixo do shape era sondado só na linha do meio; agora também nas bordas (±8 cm).
#  - pé × pé na remada: o AfastarPes só agia com um pé FORA do shape; o toque acontece quando o pé que empurra volta para cima do
#    shape ao lado do outro (os dois "sobre o shape"). Agora o pé que mexe é o que está mais alto acima da lixa (o que não apoia).
# Ensaio: python aplicar_causa2.py <pasta_com_Skate_e_Skateboard> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")

def editar(nome, trocas):
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_causa2.cs")))
    crlf = "\r\n" in t
    for velho, novo in trocas:
        if crlf: velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
        n = t.count(velho)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {velho[:90]!r}")
        t = t.replace(velho, novo)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome)

editar("Skateboard.cs", [(
'''            for (int k = -6; k <= 6; k++)
            {''',
'''            for (int lado = -1; lado <= 1; lado++)
            for (int k = -6; k <= 6; k++)
            {'''), (
'''                var q = p + rt * xc + fw * z;''',
'''                var q = p + rt * (xc + lado * 0.08f) + fw * z;'''), (
'''            normal = (up - rt * sx - fw * sz).normalized;''',
'''            normal = (up - rt * sx - fw * sz).normalized;
            // P01 24/11 (2ª passada): o ponto de baixo REAL de cada roda (shape já inclinado) não pode ficar abaixo do chão na vertical
            {
                var mediaT = p + rt * xc + fw * zc + up * (hc + sobe);
                var fT = Vector3.ProjectOnPlane(fw, normal); var qT = fT.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(fT.normalized, normal) : rot;
                float maisSobe = 0f;
                foreach (var pr in PosRodas)
                {
                    var w = mediaT + qT * new Vector3(pr.x - xc, pr.y, pr.z - zc);
                    var hs2 = Physics.RaycastAll(w + up * 0.3f, -up, 0.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                    float melhor2 = float.MaxValue, yq = float.NaN;
                    foreach (var h in hs2)
                    {
                        if (h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                        if (h.distance < melhor2) { melhor2 = h.distance; yq = Vector3.Dot(h.point - w, up); }
                    }
                    if (!float.IsNaN(yq) && yq > maisSobe && yq <= 0.05f) maisSobe = yq;
                }
                sobe += maisSobe;
            }''')])

editar("Skate.cs", [(
'''            int fora = float.IsInfinity(FolgaPes[0]) && !float.IsInfinity(FolgaPes[1]) ? 0 : float.IsInfinity(FolgaPes[1]) && !float.IsInfinity(FolgaPes[0]) ? 1 : -1;''',
'''            // o pé que mexe é o que NÃO apoia: fora do shape, ou (os dois sobre o shape) o mais alto acima da lixa
            float f0 = float.IsNaN(FolgaPes[0]) ? float.PositiveInfinity : FolgaPes[0], f1 = float.IsNaN(FolgaPes[1]) ? float.PositiveInfinity : FolgaPes[1];
            int fora = f0 > f1 + 0.01f ? 0 : f1 > f0 + 0.01f ? 1 : -1;'''), (
'''                float ang = Mathf.Min(8f, (pesDistMin - d + 0.002f) / L * Mathf.Rad2Deg);''',
'''                float ang = Mathf.Min(10f, (pesDistMin - d + 0.002f) / L * Mathf.Rad2Deg);''')])
