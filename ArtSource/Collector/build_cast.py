"""Render the Collector compositions from current Unity meshes and materials."""
import json
import math
from pathlib import Path

import bpy
from mathutils import Quaternion, Vector

directory = Path(__file__).resolve().parent
project = directory.parent.parent
layout = json.loads((directory / 'CastLayout.json').read_text())
source = json.loads(Path('/tmp/zombtoy-collector-cast.json').read_text())['cast']
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 18
scene.cycles.use_denoising = True
scene.render.resolution_x = 1720
scene.render.resolution_y = 780
scene.render.resolution_percentage = 100
scene.view_settings.view_transform = 'AgX'
scene.world = bpy.data.worlds.new('Bedroom light')
scene.world.color = (.014, .016, .027)
scene.view_settings.look = 'AgX - Medium High Contrast'
scene.view_settings.exposure = -0.65

def art_material(data):
    material = bpy.data.materials.get(data['name'])
    if material:
        return material
    material = bpy.data.materials.new(data['name'])
    material.use_nodes = True
    nodes = material.node_tree.nodes
    shader = nodes.get('Principled BSDF')
    for name, color in [('Base Color', data['color']), ('Emission Color', data['emission'])]:
        shader.inputs[name].default_value = tuple(color[c] for c in 'rgba')
    shader.inputs['Roughness'].default_value = .6
    shader.inputs['Emission Strength'].default_value = 1
    for key, socket in [('diffuse', 'Base Color'), ('glow', 'Emission Color')]:
        if not data[key]:
            continue
        texture = nodes.new('ShaderNodeTexImage')
        texture.image = bpy.data.images.load(str(project / data[key]), check_existing=True)
        texture.image.pack()
        material.node_tree.links.new(texture.outputs['Color'], shader.inputs[socket])
    return material

meshes = {}
for actor in source:
    vertices = [Vector(v[c] for c in 'xyz') for v in actor['vertices']]
    low = [min(v[i] for v in vertices) for i in range(3)]
    high = [max(v[i] for v in vertices) for i in range(3)]
    pivot = Vector(((low[0]+high[0])/2, low[1], (low[2]+high[2])/2))
    def mapped(v):
        x, y, z = v - pivot
        return (x, -z, y)
    faces, ids = [], []
    for i, section in enumerate(actor['sections']):
        tris = section['triangles']
        for j in range(0, len(tris), 3):
            faces.append(tuple(reversed(tris[j:j+3])))
            ids.append(i)
    mesh = bpy.data.meshes.new(actor['name'])
    mesh.from_pydata([mapped(v) for v in vertices], [], faces)
    mesh.update()
    for data in actor['materials']:
        mesh.materials.append(art_material(data))
    uv = mesh.uv_layers.new()
    for loop in mesh.loops:
        coordinate = actor['uv'][loop.vertex_index]
        uv.data[loop.index].uv = (coordinate['x'], coordinate['y'])
    for face, index in zip(mesh.polygons, ids):
        face.material_index = index
        face.use_smooth = True
    meshes[actor['name']] = (mesh, high[1]-low[1])

for number,(name, pieces) in enumerate(layout.items()):
    collection = bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    side = (number-1)*6.85
    root = bpy.data.objects.new(name,None)
    collection.objects.link(root)
    root.location.x = side
    root.rotation_euler.z = [0.17,-.08,-.18][number]
    for kind,x,y,z,height,yaw,roll,pitch in pieces:
        mesh, natural = meshes[kind]
        model = bpy.data.objects.new(kind,mesh)
        collection.objects.link(model)
        model.parent = root
        model.location = (x,-z,y)
        model.scale = (height / natural,) * 3
        model.rotation_mode = 'QUATERNION'
        model.rotation_quaternion = (Quaternion((0,0,1),math.radians(yaw))
                                     @ Quaternion((1,0,0),math.radians(pitch))
                                     @ Quaternion((0,-1,0),math.radians(roll)))

floor = bpy.data.materials.new('Blue-black backdrop')
floor.diffuse_color = (.005,.012,.03,1)
bpy.ops.mesh.primitive_plane_add(size=150, location=(0,0,-.16))
bpy.context.object.data.materials.append(floor)
def point(camera, target):
    camera.rotation_euler = (Vector(target) - camera.location).to_track_quat('-Z','Y').to_euler()
for x in [-6.85,0,6.85]:
    for delta, watts, size, color in [
            ((-3,-5,8), 625, 5, (.86,.94,1)),
            ((2,3,6), 1040, 4, (.31,.64,1)),
            ((2,-3,2), 240, 4, (.74,.43,1))]:
        bpy.ops.object.light_add(type='AREA',location=(x+delta[0],delta[1],delta[2]))
        light = bpy.context.object
        light.data.energy = watts
        light.data.size = size
        light.data.color = color
        point(light,(x,0,2.5))

bpy.ops.object.camera_add(location=(0,-32,9.7))
scene.camera = bpy.context.object
point(scene.camera,(0,0,3))
scene.camera.data.type = 'ORTHO'
scene.camera.data.ortho_scale = 20.8
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == 'VIEW_3D':
            area.spaces.active.region_3d.view_perspective = 'CAMERA'
            area.spaces.active.overlay.show_overlays = False
bpy.context.preferences.filepaths.save_version = 0
scene.render.filepath = str(directory / 'Original Cast Lineup.png')
bpy.ops.wm.save_as_mainfile(filepath=str(directory / 'Original Cast.blend'), compress=True)
bpy.ops.render.render(write_still=True)
