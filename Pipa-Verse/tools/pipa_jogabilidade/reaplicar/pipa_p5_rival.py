import sys
p = sys.argv[1]; s = open(p, encoding='utf-8').read()
old = '''            if (phase == 0)
            {
                k.assistActive = false;
                c.release = Mathf.Sin(timer * 3f) > 0.2f;
                // caiu no telhado/chão logo na subida: uma puxada tira de lá
                if (k.state == EstadoPipa.Caida) { c.pull = true; c.release = false; }
                if (k.lineLength > 24f && height > 12f) phase = 1;
            }'''
new = '''            if (phase == 0)
            {
                // 30/10/2026: a subida vai pelo corredor da mão até o lugar dela no céu (alcance/altura/desvio, que o EspacoPipas já
                // conferiu livre de prédio, árvore, poste e fio). Solta ao vento, a pipa subia baixa e atravessava a fiação da rua:
                // enroscava logo na subida e, 15 s depois, de novo (64 pipas em 90 s no teste em Play)
                var ladoSubida = Tri.Cruz(Vector3.up, windDir).normalized;
                var lugar = hand + windDir * alcance + ladoSubida * desvio; lugar.y = hand.y + altura;
                var corredor = lugar - hand; float L = corredor.magnitude;
                k.assistActive = true;
                k.assistTarget = hand + corredor / L * Mathf.Min(L, Mathf.Max(6f, k.lineLength + 4f));
                k.assistSpeed = assist;
                k.assistStrength = firmeza;
                c.release = k.lineLength < L;
                // caiu no telhado/chão logo na subida: uma puxada tira de lá
                if (k.state == EstadoPipa.Caida) { c.pull = true; c.release = false; }
                if (k.lineLength > Mathf.Min(24f, L - 2f) && height > Mathf.Min(12f, altura - 2f)) phase = 1;
            }'''
assert s.count(old) == 1, "trecho da fase 0 não encontrado"
open(p, 'w', encoding='utf-8').write(s.replace(old, new)); print("ok", p)
