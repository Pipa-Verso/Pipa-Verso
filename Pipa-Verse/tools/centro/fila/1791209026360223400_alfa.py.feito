import bpy, numpy as np
for n in ("Image_0.011", "Image_1.009", "Image_0.002"):
    im = bpy.data.images[n]; px = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(px); a = px[3::4]
    print(n, im.size[:], "alfa<0.1:", round(float((a < 0.1).mean()), 3), "alfa<0.5:", round(float((a < 0.5).mean()), 3), "min", round(float(a.min()),3))
m = bpy.data.materials["Palm_Tree_by_00amza.001"]
for l in m.node_tree.links: print("  ", l.from_node.type, l.from_socket.name, "->", l.to_node.type, l.to_socket.name, getattr(l.to_node, "operation", ""))
