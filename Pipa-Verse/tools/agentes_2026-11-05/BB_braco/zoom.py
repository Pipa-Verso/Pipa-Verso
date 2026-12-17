# uso: python -I zoom.py entrada.png saida.png x0 y0 x1 y1 (frações da imagem) -> recorte ampliado 3x (prova do punho/dedos)
import sys, cv2, numpy as np
a = sys.argv; im = cv2.imdecode(np.fromfile(a[1], np.uint8), cv2.IMREAD_COLOR); h, w = im.shape[:2]
x0, y0, x1, y1 = [float(v) for v in a[3:7]]
c = im[int(y0 * h):int(y1 * h), int(x0 * w):int(x1 * w)]
c = cv2.resize(c, None, fx=3, fy=3, interpolation=cv2.INTER_CUBIC)
cv2.imencode(".png", c)[1].tofile(a[2]); print(a[2], c.shape)
