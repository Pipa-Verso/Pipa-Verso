import bpy, os
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
n = 0
for i in bpy.data.images:
    p = i.filepath
    if i.source == 'FILE' and p and not os.path.exists(bpy.path.abspath(p)):
        q = p.replace("/", "\\")
        while q.startswith("//") or q.startswith("..\\") or q.startswith("\\"): q = q.lstrip("/").lstrip("\\")[3:] if q.lstrip("/\\").startswith("..") else q.lstrip("/\\")
        cand = os.path.join(RAIZ, q)
        if os.path.exists(cand): i.filepath = cand; i.reload(); n += 1
        else: print("não achei", p)
print("religadas", n)
bpy.ops.wm.save_mainfile()
