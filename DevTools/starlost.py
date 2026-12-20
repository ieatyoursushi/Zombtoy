"""Original Zombtoy floor lamp. Run from the repository root in Blender background mode."""
import math
from pathlib import Path

import bpy

bpy.ops.wm.read_factory_settings(use_empty=True)
shell, glow, ink = [bpy.data.materials.new(n) for n in ("Shell", "Glow", "Ink")]


def mould(name, points, z, thickness, bevel, material):
    n = len(points)
    verts = [(x, y, h) for h in (z, z + thickness) for x, y in points]
    faces = [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
    faces.extend((i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(material)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    edge = obj.modifiers.new("Rounded edges", 'BEVEL')
    edge.width, edge.segments = bevel, 3
    bpy.ops.object.modifier_apply(modifier=edge.name)


def star(size):
    for i in range(10):
        angle = math.pi / 2 + i * math.pi / 5
        radius = size * (.59 if i % 2 else 1)
        yield radius * math.cos(angle), radius * math.sin(angle)


def stitch(x, y, length, angle):
    c, s = math.cos(angle), math.sin(angle)
    mould("Stitch", [(x + a*c - b*s, y + a*s + b*c) for a, b in
                     [(-length,-.023),(length,-.023),(length,.023),(-length,.023)]],
          .405, .025, .009, ink)


mould("Casing", list(star(1)), 0, .28, .095, shell)
mould("Diffuser", list(star(.84)), .24, .17, .065, glow)
stitch(-.19, .085, .119, .83)
stitch(-.19, .085, .119, -.83)
mould("Button", [(.19 + .1*math.cos(i*math.pi/10), .085 + .1*math.sin(i*math.pi/10))
                 for i in range(20)], .405, .04, .016, ink)
for x in (.155, .225):
    mould("Thread", [(x + .017*math.cos(i*math.pi/5), .085 + .017*math.sin(i*math.pi/5))
                     for i in range(10)], .442, .009, .003, glow)
stitch(0, -.19, .133, .12)
for x in (-.064, .064):
    stitch(x, -.19 + .12*x, .05, 1.7)

bpy.ops.object.join()
obj = bpy.context.object
obj.name = obj.data.name = "Starlost"
out = Path("Builds/Arena/Starlost.fbx").resolve()
out.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(out), use_selection=True, bake_anim=False,
                         bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL')
print(obj.dimensions[:], [m.name for m in obj.data.materials])
