using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Morador falando ao celular: por cima da pose parada, a mão direita segura o
    /// celular encostado na orelha (IK de dois ossos). A rotação do punho é
    /// definida primeiro (palma virada para o rosto, dedos para cima e para trás)
    /// e o braço é resolvido para essa mão já girada, então o aparelho fica
    /// exatamente entre a palma e a orelha. A orelha é medida na própria malha
    /// da cabeça. De vez em quando a cabeça acompanha a conversa.
    /// </summary>
    // depois da cópia de pose para o avatar Genies (EspelhoHumanoide, 10000): a IK vale nos ossos que se vê
    [DefaultExecutionOrder(10002)]
    public class Telefonando : MonoBehaviour, IPoseVisual
    {
        Transform ombro, cotovelo, pulso, cabeca;
        Mao mao;
        Vector3 orelhaLocal;   // no espaço do osso da cabeça
        float t;

        public void Configurar(Morador m)
        {
            var r = m.transform;
            ombro = Tri.Achar(r, "RightArm"); cotovelo = Tri.Achar(r, "RightForeArm"); pulso = Tri.Achar(r, "RightHand");
            cabeca = Tri.Achar(r, "Head");
            mao = Mao.Medir(r, "RightHand");
            MedirOrelha(r);
            var p = m.GetComponent<Personagem>();
            m.info.espera = p.Tem("idle_peso") ? "idle_peso" : "idle";
            p.Tocar(m.info.espera, 0.2f);
            t = Random.value * 5f;
        }

        /// <summary>Passa a IK para os ossos e a orelha do avatar visível (Genies).</summary>
        public void UsarVisual(Transform r)
        {
            if (r == null) return;
            var o = Tri.Achar(r, "RightArm"); var c = Tri.Achar(r, "RightForeArm"); var p = Tri.Achar(r, "RightHand"); var h = Tri.Achar(r, "Head");
            if (o == null || c == null || p == null || h == null) return;
            ombro = o; cotovelo = c; pulso = p; cabeca = h;
            mao = Mao.Medir(r, "RightHand") ?? mao;
            MedirOrelha(r);
        }

        /// <summary>Orelha direita: centro da cabeça deslocado até a borda da malha, na direção da direita do corpo.</summary>
        void MedirOrelha(Transform r)
        {
            if (cabeca == null) return;
            var dirLocal = cabeca.InverseTransformDirection(r.right).normalized;
            var cima = cabeca.InverseTransformDirection(Vector3.up).normalized;
            var soma = Vector3.zero; int n = 0; float maxLado = 0f;
            var pts = new System.Collections.Generic.List<Vector3>();
            foreach (var smr in r.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // avatar Genies: a malha da cabeça é presa ao "HeadBind" (filho do Head)
                var ob = cabeca;
                int bi = System.Array.IndexOf(smr.bones, cabeca);
                if (bi < 0) { var hb = Tri.Achar(cabeca, "HeadBind"); if (hb != null && (bi = System.Array.IndexOf(smr.bones, hb)) >= 0) ob = hb; }
                if (bi < 0) continue;
                var mesh = smr.sharedMesh; var bw = mesh.boneWeights; var vs = mesh.vertices; var bind = mesh.bindposes[bi];
                for (int i = 0; i < vs.Length; i++)
                {
                    var w = bw[i];
                    float pp = w.boneIndex0 == bi ? w.weight0 : w.boneIndex1 == bi ? w.weight1 : w.boneIndex2 == bi ? w.weight2 : w.boneIndex3 == bi ? w.weight3 : 0f;
                    if (pp < 0.5f) continue;
                    var q = bind.MultiplyPoint3x4(vs[i]);
                    if (ob != cabeca) q = cabeca.InverseTransformPoint(ob.TransformPoint(q));
                    pts.Add(q); soma += q; n++;
                }
            }
            if (n < 16) { orelhaLocal = cabeca.InverseTransformPoint(cabeca.position + r.right * 0.08f + Vector3.up * 0.08f); return; }
            var c = soma / n;
            // largura só na faixa da altura dos olhos/orelhas (evita cabelo e queixo)
            foreach (var q in pts)
                if (Mathf.Abs(Vector3.Dot(q - c, cima)) < 0.03f) maxLado = Mathf.Max(maxLado, Vector3.Dot(q - c, dirLocal));
            if (maxLado <= 0f) maxLado = 0.075f;
            orelhaLocal = c + dirLocal * maxLado;
        }

        void LateUpdate()
        {
            if (ombro == null || cotovelo == null || pulso == null || cabeca == null || mao == null) return;
            t += Time.deltaTime;
            var r = transform;
            float s = r.lossyScale.x;
            var dir = r.right; var frente = r.forward;
            // a cabeça inclina de leve para o lado do telefone e acompanha a conversa
            cabeca.rotation = Quaternion.AngleAxis(-7f + Mathf.Sin(t * 0.6f) * 3f, frente) * Quaternion.AngleAxis(Mathf.Sin(t * 0.37f) * 6f, Vector3.up) * cabeca.rotation;
            var orelha = cabeca.TransformPoint(orelhaLocal);
            var ladoCabeca = (orelha - cabeca.TransformPoint(orelhaLocal - cabeca.InverseTransformDirection(dir) * 0.05f)).normalized;

            // mão: palma encostada no aparelho, que encosta na orelha; dedos para cima e um pouco para trás
            var palmaAlvo = -ladoCabeca;
            var dedosAlvo = Vector3.Lerp(Vector3.up, -frente, 0.35f);
            dedosAlvo = (dedosAlvo - Vector3.Dot(dedosAlvo, palmaAlvo) * palmaAlvo).normalized;
            var rotLocal = Quaternion.LookRotation(mao.palmaLocal, mao.dedosLocal);
            var rotPunho = Quaternion.LookRotation(palmaAlvo, dedosAlvo) * Quaternion.Inverse(rotLocal);
            // centro da mão: ao lado da orelha (espessura do celular + meia mão), um pouco à frente e abaixo
            var alvoMao = orelha + ladoCabeca * (0.035f * s) + frente * (0.025f * s) - Vector3.up * (0.035f * s);

            var dica = ombro.position + dir * 0.35f - Vector3.up * 0.35f + frente * 0.1f;
            for (int i = 0; i < 3; i++)
            {
                pulso.rotation = rotPunho;
                var offset = mao.Centro - pulso.position;
                IK.DoisOssos(ombro, cotovelo, pulso, alvoMao - offset, dica);
            }
            pulso.rotation = rotPunho;
            // dedos levemente fechados em volta do aparelho
            Dedos.Curvar(pulso, mao.Palma, mao.Lateral, 16f, 10f);
        }
    }
}
