"""Blender 5.2. Run from the project root with --background --factory-startup --python-exit-code 1 -P ArtSource/Collector/create.py."""
import bpy as b, math, random
from pathlib import Path
from math import pi,sin,cos
from mathutils import Vector as V

out=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.render.engine='CYCLES'
s.cycles.samples=14
s.cycles.use_denoising=True
s.render.resolution_x=2048
s.render.resolution_y=960
s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG'
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
s.world=b.data.worlds.new("Midnight")
s.world.color=(.035,.042,.09)
random.seed(799)
palette=dict(plum='251832',inky='110f23',coal='423255',silk='ffdcaa',ruby='bd2242',
             red='ff4a47',mint='56ffca',sea='15878c',pool='45cdb6',berry='77356b',
             brass='e5a041',honey='ffbc49',fur='ae6740',blush='fc8664',blue='1b3857')
mats={}
for key,value in palette.items():
    m=b.data.materials.new(key)
    m.use_nodes=True
    p=m.node_tree.nodes.get("Principled BSDF")
    color=[(int(value[i:i+2],16)/255)**2.2 for i in (0,2,4)]+[1]
    m.diffuse_color=color
    p.inputs["Base Color"].default_value=color
    p.inputs["Metallic"].default_value=.63 if key in ['brass','coal'] else .02
    p.inputs["Roughness"].default_value=.72 if key in ['fur','silk'] else .32
    if key in ['mint','red']:
        p.inputs["Emission Color"].default_value=color
        p.inputs["Emission Strength"].default_value=2.4 if key=='mint' else .16
    mats[key]=m

def group(name,pos,yaw=0):
    global root,col
    col=b.data.collections.new(name)
    s.collection.children.link(col)
    root=b.data.objects.new(name,None)
    col.objects.link(root)
    root.location=pos
    root.rotation_euler.z=yaw

def finish(c,p,rot=(0,0,0),bevel=0,smooth=False):
    o=b.context.object
    o.parent=root
    o.location=p
    o.rotation_euler=rot
    for old in list(o.users_collection): old.objects.unlink(o)
    col.objects.link(o)
    o.data.materials.append(mats[c])
    if smooth:
        for f in o.data.polygons: f.use_smooth=True
    if bevel:
        mod=o.modifiers.new('Soft edge','BEVEL')
        mod.width=bevel
        mod.segments=3
        o.modifiers.new('Face weights','WEIGHTED_NORMAL')
    return o

def ball(p,r,c,tilt=0):
    b.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=14)
    o=finish(c,p,(0,tilt,0),smooth=True)
    o.scale=(r,r,r) if isinstance(r,(float,int)) else r
    return o

def box(p,d,c,r=.045,rot=(0,0,0)):
    b.ops.mesh.primitive_cube_add(size=1)
    o=finish(c,p,rot,r)
    for v in o.data.vertices:
        for i in range(3): v.co[i]*=d[i]
    return o

front=(pi/2,0,0)
def disc(p,r,h,c,rot=front):
    b.ops.mesh.primitive_cylinder_add(vertices=36,radius=r,depth=h)
    return finish(c,p,rot,min(r*.18,h*.18))

def loop(p,r,w,c,rot=front):
    b.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=w,major_segments=36,minor_segments=10)
    return finish(c,p,rot,smooth=True)

def rod(a,z,r,c):
    d=V(z)-V(a)
    return disc((V(a)+V(z))/2,r,d.length,c,d.to_track_quat('Z','Y').to_euler())

def label(p,txt,size,c):
    b.ops.object.text_add()
    o=finish(c,p,front)
    o.data.body=txt
    o.data.align_x='CENTER'
    o.data.align_y='CENTER'
    o.data.size=size
    o.data.extrude=.013
    o.data.bevel_depth=.004

def wheel(p,r):
    x,y,z=p
    disc(p,r,.31,'inky')
    disc((x,y-.16,z),r*.76,.085,'ruby')
    loop((x,y-.21,z),r*.67,.026,'brass')
    disc((x,y-.25,z),r*.31,.12,'brass')

def block(p,w,c,letter):
    x,y,z=p
    box(p,(w,w,w),c,w*.11)
    box((x,y-w*.495,z),(w*.76,.045,w*.76),'silk')
    label((x,y-w*.54,z),letter,w*.67,'plum')

def button(p,r,color='mint'):
    x,y,z=p
    disc(p,r,.1,'inky')
    loop((x,y-.06,z),r*.86,.024,'brass')
    for k in [-1,1]:
        rod((x-r*.46,y-.094,z-k*r*.46),(x+r*.46,y-.094,z+k*r*.46),.12*r,color)

def head(p,r,c,bunny=False):
    x,y,z=p
    for a in [-1,1]:
        ear=(x+a*r*.71,y,z+r*(1.19 if bunny else .7))
        shape=(.32*r,.28*r,.9*r) if bunny else (.42*r,.26*r,.44*r)
        ball(ear,shape,c,a*.3)
        ball((ear[0],y-.165*r,ear[2]),tuple(t*.71 for t in shape),'blush',a*.3)
    ball(p,(r,r*.78,r*.88),c)
    button((x-r*.42,y-r*.71,z+.095*r),r*.27)
    ball((x+r*.42,y-r*.7,z+.09*r),r*.18,'inky')
    ball((x+r*.44,y-r*.84,z+.11*r),r*.103,'mint')
    ball((x,y-r*.736,z-r*.29),(r*.43,r*.19,r*.31),'silk')
    ball((x,y-r*.925,z-r*.2),(r*.16,r*.085,r*.11),'inky')
    for i in range(-2,3):
        rod((x+r*i*.15,y-r*.92,z-r*.38),(x+r*(i*.15+.06),y-r*.92,z-r*.49),.023*r,'plum')

def spring(p,r,height,turns=5):
    x,y,z=p
    cv=b.data.curves.new("Wound spring",'CURVE')
    cv.dimensions='3D'
    cv.bevel_depth=r*.2
    cv.bevel_resolution=3
    line=cv.splines.new('POLY')
    line.points.add(turns*24)
    for i,q in enumerate(line.points):
        q.co=(r*sin(i*pi/12),r*cos(i*pi/12),height*i/(turns*24),1)
    obj=b.data.objects.new('Spring',cv)
    col.objects.link(obj)
    obj.parent=root
    obj.location=p
    cv.materials.append(mats['brass'])

def key(x,z):
    rod((x,0,z),(x,0,z+.65),.105,'brass')
    for a in [-1,1]: loop((x+a*.31,0,z+.87),.31,.095,'brass')

def finger(a,b,c):
    rod(a,b,.138,'coal')
    ball(b,.17,'brass')
    rod(b,c,.105,'silk')
    ball(c,.11,'red')

# Long asymmetrical limbs built from a train, letter blocks and mismatched plush.
group("01  /  Lost & Found",(-6.55,0,0),.19)
for a in [-1,1]:
    x=a*.68
    box((x,-.22,.47),(1.15,1.65,.71),'sea' if a==1 else 'ruby',.16)
    for j in [-1,1]: wheel((x+j*.33,-1.04,.31),.29)
    spring((x,0,.78),.32,1.14)
    block((x,-.04,1.43),.92,'honey' if a==1 else 'pool','B' if a==1 else 'A')
    rod((x,0,1.92),(x*.83,0,2.78),.32,'coal')
    wheel((x,-.23,2.12),.42)
    box((a*.57,0,2.73),(.88,.98,.95),'ruby' if a>0 else 'sea',.16,(0,a*.21,0))
box((0,0,3.34),(2.17,1.32,1.36),'plum',.19)
for i in range(5): block(((i-2)*.436,-.66,2.93),.45,['ruby','pool','honey','berry','sea'][i],'FOUND'[i])
head((.18,-.53,3.93),.79,'sea',True)
head((-.79,-.53,3.57),.46,'honey')
for a in [-1,1]:
    ball((a*1.28,.02,4.02),.66,'ruby' if a>0 else 'honey')
    wheel((a*1.36,-.49,4.08),.47)
    rod((a*1.44,0,3.9),(a*1.92,-.02,3.1),.36,'coal')
    ball((a*1.94,-.02,3.04),.43,'pool')
    disc((a*2.03,-.12,2.58),.46,.69,'ruby' if a==-1 else 'sea',(0,-a*.22,0))
    for z in [2.31,2.84]: loop((a*2.03,-.12,z),.45,.06,'brass',(0,-a*.22,0))
    if a>0:
        for j in [-1,0,1]:
            finger((2.06,-.13,2.32),(2.19+j*.47,-.2,1.91),(2.16+j*.33,-.48,1.43+abs(j)*.12))
    else:
        head((-2.15,-.21,1.92),.54,'fur')
head((-.15,.08,5.36),1.04,'fur')
loop((-.1,.04,4.68),.8,.16,'ruby',(0,.08,0))
for i in range(7):
    ball((-.86+i*.26,-.7,4.65+.08*cos(i)),.16,'silk' if i%2 else 'red')
disc((-.4,.05,6.2),.52,.12,'plum',(0,-.19,0))
disc((-.45,.05,6.43),.36,.46,'plum',(0,-.19,0))
disc((-.43,.05,6.31),.37,.11,'brass',(0,-.19,0))

# Carnival cage. The gate slides up and the spindly arms compete for loose toys.
group("02  /  Prize Widow",(0,0,0),-.12)
for a in [-1,1]:
    for i in range(3):
        y=(i-1)*1.17
        knee=(a*(2.08+i*.31),y,2.09+i*.49)
        toe=(a*(2.45+i*.31),y-.54,.14)
        rod((a*1.02,0,1.52),knee,.21,'ruby')
        rod(knee,toe,.138,'brass')
        ball(knee,.295,'sea')
        ball(toe,(.29,.38,.14),'red')
        wheel((knee[0],y-.16,knee[2]),.23)
for z,w,h,c in [(1.52,1.62,.48,'sea'),(1.8,1.69,.14,'brass'),(4.38,1.68,.18,'brass'),(4.58,1.74,.26,'ruby')]:
    disc((0,0,z),w,h,c,(0,0,0))
for i in range(13):
    a=i*2*pi/13
    x,y=1.53*cos(a),1.53*sin(a)
    if y<-.7 and abs(x)<.99: continue
    rod((x,y,1.77),(x,y,4.45),.059,'brass')
    ball((x,y,4.56),.12,'mint')
for i in range(16):
    ball((random.uniform(-1.1,1.1),random.uniform(-.65,.8),random.uniform(2,3.22)),.42,random.choice(['blue','red','honey','pool']))
head((-.56,-.61,2.88),.62,'silk',True)
head((.53,-.69,2.52),.64,'fur')
block((0,-1,2.12),.7,'ruby','?')
button((0,-1.68,1.5),.36)
for i in range(16):
    a=i*pi/8
    ball((1.52*cos(a),1.52*sin(a),4.59),(.375,.375,.35),'silk' if i%2 else 'ruby')
b.ops.mesh.primitive_cone_add(vertices=16,radius1=1.76,radius2=.29,depth=1.01)
roof=finish('sea',(0,0,5.12))
roof.data.materials.append(mats['pool'])
for f in roof.data.polygons: f.material_index=f.index%2
key(0,5.46)
for a in [-1,1]:
    disc((.53*a,-1.56,4.56),.4,.24,'inky')
    loop((.53*a,-1.7,4.56),.38,.063,'brass')
    ball((.53*a,-1.72,4.55),.212,'mint')
    box((.53*a,-1.85,4.76),(.83,.18,.16),'plum',.05,(0,-a*.33,0))
    finger((a*.9,-1,1.6),(a*1.47,-1.46,1),(a*.85,-1.62,.45))

# Wind-up trunk on salvaged train wheels, twin detachable sock puppets.
group("03  /  The Toy Trawler",(6.72,0,0),-.27)
box((0,0,.77),(4.46,2.43,1.34),'plum',.36)
for a in [-1,1]:
    for i in range(3): wheel((a*(.36+i*.735),-1.23,.63),.6)
box((0,0,1.88),(4.66,2.58,1.54),'ruby',.16)
for z in [1.23,2.49]: box((0,0,z),(4.78,2.71,.21),'brass')
for a in [-1,1]:
    box((a*1.88,0,1.86),(.27,2.72,1.45),'sea')
    for z in [1.49,2.17]: ball((a*1.88,-1.39,z),.086,'honey')
    box((a*2.27,0,1.85),(.23,2.71,1.36),'brass')
for i in range(5): block(((i-2)*.595,-1.27,1.87),.57,'sea' if i%2 else 'honey','MUNCH'[i])
box((0,.07,2.65),(4.38,2.44,.19),'inky')
for i in range(9):
    box(((i-4)*.47,-1.21,2.79),(.38,.31,.42 if i%2 else .65),'silk',.067,(0,.1*sin(i*13),0))
for i in range(12):
    ball((random.uniform(-1.86,1.86),random.uniform(-.5,.3),random.uniform(2.8,3.17)),.4,random.choice(['sea','honey','plum','berry']))
head((-.65,-.31,3.29),.65,'fur')
head((.74,-.37,3.11),.5,'sea',True)
# A gaping lacquer lid with a luminous cyclops lock.
angle=-.63
box((0,.23,4.09),(4.7,2.7,.78),'ruby',.19,(angle,0,0))
for a in [-1,1]:
    box((a*1.88,.23,4.09),(.29,2.81,.87),'sea',.055,(angle,0,0))
box((0,-.9,4.86),(4.75,.26,.81),'brass',.06,(angle,0,0))
for i in range(9):
    box(((i-4)*.47,-1.19,4.39),(.36,.32,.53 if i%2 else .75),'silk',.08,(-.32,.1*cos(i*17),0))
disc((0,-1.27,4.97),.58,.23,'plum')
loop((0,-1.42,4.97),.51,.07,'brass')
ball((0,-1.44,4.97),(.33,.16,.33),'mint')
ball((0,-1.58,4.97),(.09,.04,.26),'inky')
for a in [-1,1]:
    for j in range(12):
        t=j/11
        ball((a*(1.61+.95*sin(pi*t*.86)),.69-.8*t,3.24+2.61*t),.435-.121*t,['pool','red','silk','berry'][j%4])
    head((a*1.93,-.22,5.89),.58,'sea' if a>0 else 'honey',a>0)
    rod((.32*a,-1.39,5.14),(1.41*a,-1.35,5.49),.131,'plum')
for i in range(6): ball((-.59+i*.22,-1.04,3.2+.29*sin(i*.84)),.135,'red')

group("Presentation",(0,0,0))
box((0,0,-.51),(180,180,.4),'blue',0)
for i,x in enumerate([-6.55,0,6.72]):
    for z,r,h,c in [(-.2,3.18,.23,'plum'),(-.102,3.2,.045,'brass'),(-.052,3.12,.096,'coal')]:
        disc((x,0,z),r,h,c,(0,0,0))
    loop((x,0,.012),2.99,.019,'mint',(0,0,0))

def face(o,point):
    o.rotation_euler=(V(point)-o.location).to_track_quat('-Z','Y').to_euler()
def softbox(pos,aim,watts,size,col):
    b.ops.object.light_add(type='AREA',location=pos)
    o=b.context.object
    o.data.energy=watts
    o.data.color=col
    o.data.shape='DISK'
    o.data.size=size
    face(o,aim)
for x in [-6.55,0,6.72]:
    softbox((x-3,-5,10),(x,0,3),1000,5,(1,.76,.56))
    softbox((x+2,3,7),(x,0,3),1300,4,(.33,.67,1))
softbox((1,-9,5),(0,0,3),550,8,(.56,.69,1))
b.ops.object.camera_add(location=(0,-34,11.7))
cam=s.camera=b.context.object
face(cam,(0,0,3.15))
cam.data.type='ORTHO'
cam.data.ortho_scale=21.4
for screen in b.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_perspective='CAMERA'
            area.spaces.active.overlay.show_overlays=False
            area.spaces.active.shading.color_type='MATERIAL'
b.context.preferences.filepaths.save_version=0
s.render.filepath=str(out/'Lineup.png')
b.ops.wm.save_as_mainfile(filepath=str(out/'Collector.blend'),compress=True)
b.ops.render.render(write_still=True)
