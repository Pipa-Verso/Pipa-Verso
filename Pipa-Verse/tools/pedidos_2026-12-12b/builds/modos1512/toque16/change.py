from pathlib import Path
import sys
s=Path(sys.argv[1])
def read(file):return (s/(file+'.cs')).read_text(encoding='utf-8-sig')
def save(file,t):
 p=s/(file+'.cs');orig=p.read_bytes();p.write_bytes((b'\xef\xbb\xbf' if orig.startswith(b'\xef\xbb\xbf') else b'')+t.replace('\n','\r\n' if b'\r\n' in orig else '\n').encode('utf8'))
p='UI/ControleToque';t=read(p).replace('public bool IsRaycastLocationValid(Vector2 ponto, Camera camera) =>\n            comando != "olhar" || !reservaMapa.Contains(ponto);','''internal RectTransform[] paineis;
        public bool IsRaycastLocationValid(Vector2 ponto, Camera camera)
        {
            if (comando != "olhar") return true;
            if (reservaMapa.Contains(ponto)) return false;
            if (paineis != null)
                foreach (var painel in paineis)
                    if (painel.gameObject.activeInHierarchy &&
                        RectTransformUtility.RectangleContainsScreenPoint(painel, ponto, camera)) return false;
            return true;
        }''');save(p,t)
p='UI/HudToque';t=read(p).replace('UIUtil.Esticar(objetivoMovel.rectTransform,5);','UIUtil.Esticar(objetivoMovel.rectTransform,5);\n            olhar.paineis = new[] { perfil, painel, menu, ventoMovel, faixa, avisos, objetivos };');save(p,t)
p='../Editor/TesteToqueAndroid';t=read(p).replace('var olhar=B("olhar");','''var olhar=B("olhar");
                var caixa=(RectTransform)B("camera").transform;
                Exigir(!olhar.IsRaycastLocationValid(caixa.TransformPoint(caixa.rect.center),null),"câmera fora dos atalhos");''');save(p,t)
