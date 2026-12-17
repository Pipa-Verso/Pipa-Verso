import sys
from PIL import Image
b = sys.argv[1]
ims = [Image.open(f'{b}_{k}.png') for k in ['a_frente', 'b_lado', 'c_pose_frente', 'd_pose_lado']]
c = Image.new('RGB', (sum(i.width for i in ims), ims[0].height), 'white')
x = 0
for i in ims:
    c.paste(i, (x, 0)); x += i.width
c.save(f'{b}_todas.png')
