import re,sys,subprocess,base64,hashlib
from pathlib import Path
work=Path(sys.argv[1])
src=Path(sys.argv[2]).read_text(encoding='utf8')
shapes=src.split('function paintIcons()')[1].split('const shapes = ')[1].split(';')[0]
assert re.fullmatch(r"[\s\w\-\.,:{}']+",shapes)
h=work/'atlas.html'
h.write_text("""<body><canvas width=256 height=256></canvas><script>let shapes="""+shapes+""";const c=document.querySelector('canvas'),ctx=c.getContext('2d');
let icons='bag camera menu jump kite pull feed stow interact wind coin gem tension height shield pin'.split(' ');
icons.forEach((k,i)=>{ctx.save();ctx.translate((i%4)*64+2,Math.floor(i/4)*64+2);ctx.scale(2.5,2.5);ctx.strokeStyle='white';ctx.lineWidth=1.6;ctx.lineCap=ctx.lineJoin='round';ctx.stroke(new Path2D(shapes[k]));ctx.restore()});document.body.innerText=c.toDataURL()</script>""")
def chrome(*args):
 return subprocess.check_output(['C:/Program Files/Google/Chrome/Application/chrome.exe','--headless','--disable-gpu','--disable-background-networking','--no-first-run','--user-data-dir='+str(work/'chrome'),*args],stderr=subprocess.DEVNULL,creationflags=subprocess.CREATE_NO_WINDOW,timeout=40)
res=chrome('--dump-dom',h.as_uri())
data=base64.b64decode(res.split(b'base64,')[1].split(b'<')[0])
p=Path('PipaVerse-Unity63/Assets/PipaVerse/Resources/IconesToque.png')
assert not p.exists()
p.write_bytes(data)
print(len(data))
chrome('--window-size=960,710','--screenshot='+str(work/'ref.png'),'--virtual-time-budget=1500',Path(sys.argv[2]).as_uri())
