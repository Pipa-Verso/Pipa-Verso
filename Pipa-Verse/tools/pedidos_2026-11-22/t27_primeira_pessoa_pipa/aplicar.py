# 22/11/2026 (T27): edição pontual do CameraRig.cs — primeira pessoa empinando segue a pipa (relê o arquivo do disco na hora).
import sys
P = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/CameraRig.cs"
s = open(P, encoding="utf-8", newline="").read()
if "SeguirPipaPrimeiraPessoa" in s:
    print("já aplicado"); sys.exit(0)

A1 = """        public float nearPrimeiraPessoa = 0.08f;
        float nearTerceira = -1f;
"""
B1 = A1 + """        /// <summary>
        /// 22/11/2026 (T27, Eduardo: "na câmera da primeira pessoa empinando pipa tem que ter como ver a pipa... não dá nem pra ver
        /// a pipa"): em primeira pessoa com a pipa no ar a câmera olha PARA A PIPA (guinada e elevação inteiras, do olho do avatar),
        /// como quem empina olhando para cima. A assistência da terceira pessoa (03/11) segurava o pitch em pitchMaxAssist (20°)
        /// e o mouse só guia a pipa, então a pipa alta ficava acima da tela, atrás da mão. Rapidez (1/s) com que a câmera acompanha.
        /// </summary>
        public float taxaPrimeiraPessoa = 8f;
        /// <summary>
        /// Olhar ao redor empinando em primeira pessoa (setas/analógico): desvio máximo da mira, em fração do meio-campo de visão,
        /// para a pipa nunca sair da tela; sem mexer (atrasoAssistencia) a mira volta para a pipa.
        /// </summary>
        public float folgaPrimeiraPessoa = 0.6f;
        float yawPipaFP, pitchPipaFP; bool seguindoPipaFP;
"""
A2 = """            idleTime += dt;
            if (focus.HasValue && idleTime > atrasoAssistencia)
"""
B2 = """            idleTime += dt;
            if (primeiraPessoa && focus.HasValue) SeguirPipaPrimeiraPessoa(dt, feet, focus.Value);
            else seguindoPipaFP = false;
            if (!primeiraPessoa && focus.HasValue && idleTime > atrasoAssistencia)
"""
A3 = """        void LimitarPitch()
"""
B3 = """        /// <summary>
        /// 22/11/2026 (T27): primeira pessoa com a pipa no ar. A mira base acompanha a pipa vista do olho (sem o limite de 20° da
        /// terceira pessoa); as setas desviam no máximo folgaPrimeiraPessoa do meio-campo de visão e o desvio volta a zero parado.
        /// </summary>
        void SeguirPipaPrimeiraPessoa(float dt, Vector3 feet, Vector3 pipa)
        {
            var olho = olhoPrimeiraPessoa ?? feet + Vector3.up * ALTURA_OLHO;
            var d = pipa - olho;
            float h = Mathf.Sqrt(d.x * d.x + d.z * d.z);
            float alvoYaw = Mathf.Atan2(d.x, -d.z);
            float alvoPitch = Mathf.Clamp(Mathf.Atan2(d.y, Mathf.Max(h, 0.01f)), -1.4f, 1.45f);
            if (!seguindoPipaFP) { yawPipaFP = yaw; pitchPipaFP = pitch; seguindoPipaFP = true; }   // entra deslizando até a pipa
            float k = 1f - Mathf.Exp(-taxaPrimeiraPessoa * dt);
            yawPipaFP += Tri.Wrap(alvoYaw - yawPipaFP) * k;
            pitchPipaFP += (alvoPitch - pitchPipaFP) * k;
            float meioV = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float meioH = Mathf.Atan(Mathf.Tan(meioV) * camera.aspect);
            float desvYaw = Mathf.Clamp(Tri.Wrap(yaw - yawPipaFP), -meioH * folgaPrimeiraPessoa, meioH * folgaPrimeiraPessoa);
            float desvPitch = Mathf.Clamp(pitch - pitchPipaFP, -meioV * folgaPrimeiraPessoa, meioV * folgaPrimeiraPessoa);
            if (idleTime > atrasoAssistencia)
            {
                float kv = 1f - Mathf.Exp(-taxaAssistencia * dt);
                desvYaw -= desvYaw * kv;
                desvPitch -= desvPitch * kv;
            }
            yaw = yawPipaFP + desvYaw;
            pitch = pitchPipaFP + desvPitch;
            LimitarPitch();
        }

""" + A3
NL = "\r\n" if "\r\n" in s else "\n"
for a, b in ((A1, B1), (A2, B2), (A3, B3)):
    a = a.replace("\r\n", "\n").replace("\n", NL); b = b.replace("\r\n", "\n").replace("\n", NL)
    if s.count(a) != 1:
        print("trecho não achado ou repetido:", s.count(a), repr(a[:80])); sys.exit(1)
    s = s.replace(a, b)
open(P, "w", encoding="utf-8", newline="").write(s)
print("aplicado")
