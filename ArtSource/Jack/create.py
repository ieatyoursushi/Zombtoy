"""Run with blender -b -t 6 --factory-startup --python-exit-code 1 -P ArtSource/Jack/create.py"""
import bpy as b, math, random
from math import pi, sin, cos, sqrt
from mathutils import Vector as V
from pathlib import Path
out=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
random.seed(11)
tau=pi*2
palette=dict(Ink='161126',Velvet='ab193e',Wine='541336',Gold='e99938',Bright='ffcf70',Ivory='ffe3b2',Teal='125161',Sea='22848b',Night='231d40',Metal='755d77',Neon='40ff98',Cherry='f13842')
mats={}
for name,h in palette.items():
    m=mats[name]=b.data.materials.new(name)
    m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    col=[(int(h[i:i+2],16)/255)**2.2 for i in (0,2,4)]+[1]
    m.diffuse_color=col
    p.inputs['Base Color'].default_value=col
    p.inputs['Metallic'].default_value=.65 if name in ('Gold','Metal','Bright') else .03
    p.inputs['Roughness'].default_value=.31 if name in ('Gold','Metal','Cherry') else .54
    if name=='Neon':
        p.inputs['Emission Color'].default_value=col
        p.inputs['Emission Strength'].default_value=3
groups={}
def add(o,c,bevel=0):
    o.data.materials.append(mats[c])
    groups.setdefault(part,[]).append(o)
    if bevel:
        mod=o.modifiers.new('Soft edge','BEVEL')
        mod.width=bevel
        mod.segments=3
        o.modifiers.new('Normals','WEIGHTED_NORMAL')
    return o
def box(pos,d,c,r=.015,rot=(0,0,0)):
    b.ops.mesh.primitive_cube_add(size=1,location=pos,rotation=rot)
    o=b.context.object
    for v in o.data.vertices:v.co=V(tuple(v.co[i]*d[i] for i in range(3)))
    return add(o,c,r)
def ball(pos,d,c,rot=(0,0,0),n=16):
    b.ops.mesh.primitive_uv_sphere_add(segments=n,ring_count=max(6,n//2),location=pos,rotation=rot)
    o=b.context.object
    for v in o.data.vertices:v.co=V(tuple(v.co[i]*d[i] for i in range(3)))
    for f in o.data.polygons:f.use_smooth=True
    return add(o,c)
def geo(v,f,c,smooth=False):
    m=b.data.meshes.new(c)
    m.from_pydata(v,[],f)
    m.update()
    for p in m.polygons:p.use_smooth=smooth
    o=b.data.objects.new(c,m)
    b.context.collection.objects.link(o)
    return add(o,c)
def tube(points,r,c,n=8):
    pts=list(map(V,points))
    verts=[]; faces=[]
    u=V((0,1,0))
    for i,p in enumerate(pts):
        t=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized()
        if abs(t.dot(u))>.999:u=V((1,0,0)) if abs(t.x)<.98 else V((0,0,1))
        v=t.cross(u).normalized();u=v.cross(t)
        radius=r[i] if isinstance(r,list) else r
        for j in range(n):
            a=tau*j/n
            verts.append(p+radius*(u*cos(a)+v*sin(a)))
            if i:
                k=i*n+j;l=i*n+(j+1)%n
                faces.append((k-n,l-n,l,k))
    faces.extend([tuple(reversed(range(n))),tuple(range(len(verts)-n,len(verts)))])
    return geo(verts,faces,c,True)
def ring(x,y,z,r,w,c,vertical=True):
    tube([(x+r*cos(a),y if vertical else y+r*sin(a),z+r*sin(a) if vertical else z) for a in [tau*i/40 for i in range(41)]],w,c)
def badge(x,y,z,r,c,n=5):
    v=[(x,y-.026,z)]+[(x+r*sin(i*pi/n)*(1 if i%2==0 else .47),y,z+r*cos(i*pi/n)*(1 if i%2==0 else .47)) for i in range(2*n)]
    geo(v,[(0,(i+1)%(2*n)+1,i+1) for i in range(2*n)],c)
part='Chest'
box((0,0,.52),(1.24,1.18,.89),'Wine',.075)
box((0,0,.965),(1.15,1.09,.03),'Ink')
for z in (.12,.935):
    box((0,0,z),(1.35,1.29,.105),'Teal',.035)
    box((0,0,z),(1.361,1.301,.031),'Gold',.012)
for s in [-1,1]:
    for t in [-1,1]:
        box((s*.56,t*.54,.528),(.148,.14,.78),'Gold',.022)
        ball((s*.51,t*.48,.071),(.105,.105,.07),'Gold')
        for z in (.25,.805):ball((s*.56,t*.613,z),(.026,.016,.026),'Bright',n=10)
    box((0,s*.585,.53),(1.00,.055,.68),'Velvet',.024)
    box((s*.62,0,.53),(.04,.94,.69),'Teal')
    for i in range(-2,3):
        box((s*.64,i*.182,.53),(.017,.126,.126),'Gold',.005,(pi/4,0,0))
    for x in [-.38,-.19,0,.19,.38]:
        for z in [.268,.79]:
            box((x,s*.616,z),(.082,.019,.082),'Bright',.004,(0,pi/4,0))
    for z in [.35,.705]:
        box((0,s*.619,z),(.96,.02,.017),'Gold',.004)
for i in range(16):
    a=i*tau/16
    box((.33*sin(a),-.622,.53+.22*cos(a)),(.033,.017,.11),'Wine',.006,(0,a,0))
for r,y,c in [(.287,-.64,'Gold'),(.245,-.662,'Night')]:
    ball((0,y,.53),(r,.037,r),c,n=32)
ring(0,-.69,.53,.235,.01,'Bright')
badge(0,-.703,.53,.209,'Neon')
for s in [-1,1]:
    badge(s*.384,-.641,.53,.097,'Bright',4)
ball((0,0,.99),(.48,.48,.019),"Ink",n=40)
ring(0,0,.994,.476,.019,"Gold",False)
ring(0,0,1.004,.33,.009,"Neon",False)
part='Lid'
box((0,0,1.053),(1.35,1.29,.132),'Velvet',.04)
box((0,0,1.053),(1.361,1.301,.035),'Gold')
for s in [-1,1]:
    tube([(s*.24,.612,1),(s*.52,.612,1)],.062,'Gold',16)
    box((s*.545,0,1.12),(.071,1.21,.019),'Gold')
for z in [1.117,.987]:
    ball((0,0,z),(.415,.415,.028),'Teal',n=32)
    ring(0,0,z,.405,.022,'Gold',False)
    for i in range(8):
        a=i*pi/4
        box((.235*sin(a),.235*cos(a),z+(.025 if z>1 else -.025)),(.087,.16,.018),'Bright',.005,(0,0,-a))
part='Crank'
tube([(.62,0,.54),(.8,0,.54)],.085,'Gold',20)
tube([(.79,0,.54),(.79,0,.84)],.037,'Bright')
ball((.79,0,.84),(.053,)*3,'Gold')
tube([(.79,0,.84),(1.08,0,.84)],.03,'Gold')
ball((.968,0,.84),(.14,.065,.065),'Cherry')
part='Coil'
for r,w,c in [(.2,.042,'Metal'),(.23,.011,'Neon')]:
    tube([(r*cos(i*pi/18),r*sin(i*pi/18),.966+.78*i/180) for i in range(181)],w,c)
part='Mask'
# Pleated two-tone ruff
for i in range(20):
    a=tau*i/20
    ball((.328*sin(a),.328*cos(a),1.765+.045*cos(6*a)),(.085,.202,.075),'Ivory' if i%2 else 'Velvet',(0,0,-a))
ring(0,0,1.72,.269,.049,'Gold',False)
ball((0,0,2.195),(.556,.488,.513),'Ivory',n=48)
def face(x,z,off=.0):
    return (x,-.488*sqrt(max(.015,1-(x/.556)**2-((z-2.195)/.513)**2))-off,z)
for s in [-1,1]:
    ball((s*.512,0,2.16),(.095,.08,.132),'Gold')
    ball((s*.52,-.046,2.163),(.056,.052,.094),'Wine')
    ball(face(s*.362,2.096),(.079,.032,.079),'Cherry',(0,0,s*.67))
    # Painted spades stretching above and below eye sockets
    tube([face(s*x,z,.004) for x,z in [(.235,2.55),(.21,2.32),(.218,2.22),(.245,2.088)]],[.002,.047,.044,.004],'Wine')
    rot=(0,-s*.27,s*.37)
    ball(face(.207*s,2.289,.008),(.158,.064,.132),'Ink',rot,n=28)
    if s==-1:
        ball(face(-.207,2.286,.069),(.073,.033,.083),'Neon',rot,n=24)
        ball(face(-.206,2.286,.104),(.019,.01,.064),'Ink',rot)
    else:
        for t in (-1,1):
            tube([face(.21+i*.06*t,2.29+i*.056,.086) for i in (-1,0,1)],.019,'Neon')
    tube([face(s*x,z,.025) for x,z in [(.065,2.35),(.18,2.414),(.31,2.447),(.39,2.44)]],[.025,.042,.022,.002],'Ink')
ball((0,-.506,2.163),(.111,.115,.099),'Cherry',n=28)
ball((-.038,-.606,2.195),(.023,.011,.015),'Ivory')
# Recessed grin with individually cut luminous teeth
def lip(t,upper):
    return 1.899+.161*t*t+(.114*(1-t*t) if upper else 0)
v=[]
for i in range(33):
    t=i/16-1
    for j in range(2):v.append(face(t*.35,lip(t,j),.014))
geo(v,[(i,i+2,i+3,i+1) for i in range(0,64,2)],'Ink')
for i in range(11):
    a=(i+.08)/5.5-1;d=a+.84/5.5
    for j in (0,1):
        t=(a+d)/2
        pts=[face(.35*k,lip(k,j),.024) for k in (a,d)]+[face(.35*t,lip(t,j)*.41+lip(t,1-j)*.59,.027)]
        geo(pts,[(0,1,2) if not j else (2,1,0)],'Neon')
for s in (-1,1):
    tube([face(s*x,z,.012) for x,z in [(.32,2.045),(.404,2.04),(.388,2.002),(.437,1.986)]],.008,'Wine')
    for x in [.351,.392]:
        tube([face(s*x,z,.018) for z in (2.01,2.063)],.009,'Ink')
for xzs in [[(-.084,2.558),(-.05,2.48),(-.114,2.439),(-.094,2.392)],[(.29,2.39),(.381,2.387),(.394,2.34),(.489,2.328)]]:
    tube([face(x,z,.01) for x,z in xzs],.009,'Ink')
# Cap and curved, candy-striped horns
ball((0,.024,2.51),(.526,.478,.231),'Night',n=32)
ring(0,0,2.514,.461,.057,'Velvet',False)
ring(0,0,2.481,.454,.023,'Gold',False)
for i in range(16):
    a=tau*i/16
    ball((.518*cos(a),.518*sin(a),2.517),(.019,)*3,'Bright',n=10)
badge(0,-.539,2.542,.116,'Gold')
for s in (-1,0,1):
    if s==0:
        path=[(0,.09,2.56),(-.05,.11,2.81),(-.003,.1,3.04),(.141,.06,3.172),(.265,0,3.153),(.33,-.04,3.054)]
    else:
        path=[(s*x,y,z+(.09 if s<0 and x>.4 else 0)) for x,y,z in [(.236,.016,2.561),(.39,0,2.747),(.565,.001,2.851),(.71,0,2.831),(.815,-.039,2.71),(.834,-.089,2.52)]]
    radii=[.237,.2,.153,.113,.069,.014]
    o=tube(path,radii,'Teal' if s==1 else 'Velvet',24)
    o.data.materials.append(mats['Night' if s==1 else 'Wine'])
    for k,f in enumerate(o.data.polygons):f.material_index=int(k//24 in (1,3))
    tube([(x,y-r,z) for (x,y,z),r in zip(path,radii)],.009,'Gold')
    x,y,z=path[-1]
    ball((x,y,z-.079),(.093,)*3,'Gold')
    ring(x,y,z-.079,.091,.01,'Bright',False)
    ball((x,y-.087,z-.098),(.024,.013,.024),'Ink')
for s in (-1,1):
    part='PawR' if s>0 else 'PawL'
    def P(x,y,z):return (s*x,y,z)
    for a,d in [((.28,0,1.73),(.62,-.067,1.525)),((.62,-.067,1.525),(.793,-.28,1.811))]:
        start,end=V(P(*a)),V(P(*d))
        tube([start,end],.085,'Night',16)
        for j in range(3):
            tube([start.lerp(end,j/3),start.lerp(end,(j+.79)/3)],.095,'Velvet' if j%2==0 else 'Ivory',16)
    ball(P(.62,-.067,1.525),(.118,)*3,'Gold')
    tube([P(.755,-.241,1.766),P(.81,-.31,1.848)],.138,'Teal',18)
    tube([P(.79,-.29,1.82),P(.8,-.3,1.83)],.143,'Neon',18)
    ball(P(.83,-.345,1.928),(.154,.109,.15),'Ivory')
    for i in range(3):
        x=.732+.103*i
        tube([P(x,-.36,1.97),P(x+(i-1)*.033,-.375,2.108+.06*(i%2)),P(x+(i-1)*.03,-.459,2.134+.06*(i%2)),P(x,-.502,2.081+.06*(i%2))],[.055,.056,.045,.022],'Ivory',12)
    ball(P(.702,-.43,1.941),(.069,.071,.104),'Ivory',(0,-s*.76,0))
    badge(s*.84,-.455,1.929,.071,'Wine',4)

def select(objs):
    b.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    b.context.view_layer.objects.active=objs[0]
# Retain editable parts in the blend. Join only the export copy in memory.
scene=b.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.render.resolution_x=630
scene.render.resolution_y=820
scene.render.resolution_percentage=100
scene.world=b.data.worlds.new('Midnight')
scene.world.color=(.024,.015,.055)
def aim(o):
    o.rotation_euler=(V((0,0,1.6))-o.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(3,-8,3.35))
scene.camera=b.context.object
scene.camera.data.lens=73
aim(scene.camera)
for loc,color,power in [((-3,-4,5),(1,.83,.69),405),((2,2,4),(.34,.8,1),600),((3,-3,2),(.84,.5,1),105)]:
    b.ops.object.light_add(type='AREA',location=loc)
    o=b.context.object
    o.data.energy=power;o.data.color=color;o.data.shape='DISK';o.data.size=3
    aim(o)
for name,objs in groups.items():
    coll=b.data.collections.new(name)
    scene.collection.children.link(coll)
    for o in objs:
        for cc in list(o.users_collection):cc.objects.unlink(o)
        coll.objects.link(o)
b.ops.object.select_all(action="DESELECT")
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(out/'Jack.blend'))
for name,objs in groups.items():
    select(objs)
    b.ops.object.convert(target='MESH')
    if len(objs)>1:b.ops.object.join()
    o=b.context.object
    o.name=name
    b.ops.object.transform_apply(location=True,rotation=True,scale=True)
    b.ops.object.material_slot_remove_unused()
b.ops.export_scene.fbx(filepath=str(out/'Jack.fbx'),object_types={'MESH'},bake_anim=False,bake_space_transform=True,add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL')
from mathutils import Matrix
pivot=V((0,.612,1))
b.data.objects['Lid'].matrix_world=Matrix.Translation(pivot)@Matrix.Rotation(-1.93,4,'X')@Matrix.Translation(-pivot)
scene.render.filepath=str(out/'Concept.png')
b.ops.render.render(write_still=True)
