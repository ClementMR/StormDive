"""SILLAGE. Run with Blender 4.2 -b --factory-startup --python Tools/Scenery.py.
The .blend contains original editable scenery modules and hidden box colliders.
To export manual edits only: open that file and run this script with -- export.
Check the source geometry: blender -b ArtSource/Scenery.blend --python Tools/Scenery.py -- check
Render an architectural preview from that file by replacing check with preview.
Dimensions in metres. Blender XYZ = level X, -Z, Y. Pivot at foot of each module.
"""
import bpy
import bmesh
import math
import random
import sys
import struct
from pathlib import Path
from mathutils import Vector, Matrix, Euler

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets" / "Sillage" / "Resources" / "Scenery"
OUT.mkdir(exist_ok=True, parents=True)
rng = random.Random(72)
pi = math.pi
rad = math.radians
V = Vector

# Art palette in sRGB
milk = 'fff4d8'
cream = 'ffe4b2'
sand = 'e4b580'
stone = 'd8c29e'
terracotta = 'cc5939'
roof = 'a63e2c'
ochre = 'f7a930'
lemon = 'ffd65a'
jade = '17a697'
sea = '24667b'
blue = '285483'
shadow = '173548'
iron = '314254'
brown = '784734'
wood = 'a96843'
oak = 'ce9061'
red = 'ed4b32'
mats = {}
models = []
cloud = bmesh.new()
bmesh.ops.create_icosphere(cloud, subdivisions=1, radius=1)
ico_pts = [p.co.copy() for p in cloud.verts]
ico_faces = [[p.index for p in f.verts] for f in cloud.faces]
cloud.free()


def srgb(code):
    return [int(code[i:i+2],16)/255 for i in (0,2,4)]


def linear(x):
    return x/12.92 if x<0.04045 else ((x+0.055)/1.055)**2.4


def model(name):
    global pts, faces, colors, colliders, key
    pts, faces, colors, colliders, key = [], [], [], [], name


def finish():
    data = bpy.data.meshes.new(key)
    data.from_pydata([(x,-z,y) for x,y,z in pts], [], faces)
    data.update()
    shape = bpy.data.objects.new(key,data)
    bpy.context.collection.objects.link(shape)
    shape.location = ((len(models)%5)*32, 30*(len(models)//5), 0)
    models.append(shape)
    shape['sillage_scenery'] = True
    slots = {}
    uv = data.uv_layers.new(name='Local')
    for f, c in zip(data.polygons, colors):
        if c not in mats:
            m = bpy.data.materials.new('Pigment_' + c)
            m.diffuse_color = [linear(v) for v in srgb(c)] + [1]
            mats[c] = m
        if c not in slots:
            slots[c] = len(data.materials)
            data.materials.append(mats[c])
        f.material_index = slots[c]
        axes = sorted(range(3),key=lambda j: abs(f.normal[j]))[:2]
        for i in f.loop_indices:
            p = data.vertices[data.loops[i].vertex_index].co
            uv.data[i].uv = p[axes[0]],p[axes[1]]
    for i, (p, s, rot) in enumerate(colliders):
        proxy = bpy.data.objects.new(key + '_solid_%02d'%i, None)
        bpy.context.collection.objects.link(proxy)
        proxy.parent = shape
        proxy.location = (p[0], -p[2], p[1])
        proxy.scale = (s[0]/2,s[2]/2,s[1]/2)
        proxy.rotation_euler = (rad(rot[0]),-rad(rot[2]),rad(rot[1]))
        proxy.empty_display_type = 'CUBE'
        proxy.empty_display_size = 1
        proxy.hide_set(True)


def add(local, polygons, p, c, rot=(0,0,0)):
    r = rot if isinstance(rot, Matrix) else Euler(tuple(rad(a) for a in rot)).to_matrix()
    k = len(pts)
    pts.extend(V(p)+r@V(v) for v in local)
    for f in polygons:
        faces.append(tuple(k+i for i in f))
        colors.append(c)


def solid(p,s,rot=(0,0,0)):
    colliders.append((p,s,rot))


def box(p,s,c,rot=(0,0,0),hit=False):
    x,y,z = [a/2 for a in s]
    add([(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),
         (-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)],
        [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)], p,c,rot)
    if hit:
        solid(p,s,rot)


def drum(p,rb,rt,h,c,n=10,rot=(0,0,0)):
    rings = [(r*math.cos(2*pi*i/n),y,r*math.sin(2*pi*i/n))
             for r,y in ((rb,-h/2),(rt,h/2)) for i in range(n)]
    polys = [list(range(n)), list(reversed(range(n,2*n)))]
    for i in range(n):
        j = (i+1)%n
        polys.append((i,i+n,j+n,j))
    add(rings,polys,p,c,rot)


def span(a,b,r,c,top=None,n=7):
    d = V(b)-V(a)
    drum((V(a)+V(b))/2,r,r if top is None else top,d.length,c,n,
         V((0,1,0)).rotation_difference(d).to_matrix())


def lump(p,r,c,rough=.15):
    add([V((v.x*r[0],v.y*r[1],v.z*r[2]))*rng.uniform(1-rough,1+rough) for v in ico_pts],
        ico_faces,p,c,(0,rng.uniform(0,180),0))


def lantern(x,y,z):
    box((x,y+.16,z),(.32,.08,.28),iron)
    box((x,y,z),(.24,.27,.25),lemon)
    box((x,y-.16,z),(.32,.08,.28),iron)


def pot(x,y,z):
    drum((x,y+.33,z),.22,.35,.66,terracotta)
    drum((x,y+.60,z),.37,.37,.11,roof)
    for j in range(6):
        a = j*pi/3
        span((x,y+.58,z),(x+.36*math.cos(a),y+rng.uniform(.9,1.3),z+.36*math.sin(a)),
             .12,rng.choice(('4f8e51','71a953','358362')), .013,4)


def stairs():
    # Optical steps over a single 25 degree ramp collider.
    for j in range(18):
        h = (j+1)*.23
        z = -4.25 + .5*j
        box((6.96,h/2-.04,z),(2.28,h+.08,.50),stone)
        box((6.96,h-.025,z),(2.32,.05,.535),milk)
    angle = -math.degrees(math.atan2(4.14,9))
    solid((6.96,2.01,0),(2.28,.27,9.94),(angle,0,0))
    solid((6.96,.79,2.32),(2.26,1.69,4.34))
    solid((6.96,2.39,3.54),(2.26,1.59,1.86))


def house(name,plaster,paint,flat,awning):
    model(name)
    box((0,-.045,0),(11.95,.28,9.95),stone,hit=True)
    for s in (-1,1):
        # The two doorways and open side windows allow through-shots.
        x,z = s*5.65, s*4.76
        box((x,.49,0),(.38,1.15,9.9),plaster,hit=True)
        box((x,3.37,0),(.38,1.30,9.9),plaster,hit=True)
        for t in (-1,1):
            box((x,1.89,t*3.20),(.38,1.68,3.46),plaster,hit=True)
            box((t*3.47,1.97,z),(4.17,4.09,.39),plaster,hit=True)
            box((t*3.47,.38,z),(4.24,.60,.44),paint)
            box((t*5.64,1.98,z),(.5,4.1,.5),cream)
            box((t*1.41,1.60,s*4.99),(.20,3.18,.16),paint)
            # Shutters set into the rendered facade
            z0 = s*5.005
            cx = t*3.54
            box((cx,2.18,z0),(2.12,1.70,.14),milk)
            box((cx,2.18,z0+s*.087),(1.85,1.45,.07),shadow)
            for d in (-1,1):
                box((cx+d*.49,2.18,z0+s*.167),(.87,1.43,.10),paint)
                for j in range(3):
                    box((cx+d*.49,1.66+j*.53,z0+s*.222),(.76,.071,.04),sea)
            box((cx,1.31,z0+s*.18),(2.23,.12,.39),sand)
        box((x,1.07,0),(.68,.11,3.13),paint)
        box((0,3.53,z),(2.8,.99,.39),plaster,hit=True)
        box((0,3.1,s*5.01),(3.1,.19,.23),paint)
        lantern(-s*1.83,2.73,s*5.11)
        pot(s*1.94,.04,s*5.54)
        box((0,3.91,s*4.91),(11.74,.19,.36),cream)
    # Interior beams, table, shelving, patterned floor runner
    for x in (-5.1,-3,0,3,5.1):
        box((x,3.84,0),(.17,.24,9.35),brown)
    box((0,.103,0),(2.5,.015,6.65),terracotta)
    for x in (-1.09,1.09):
        box((x,.115,0),(.12,.012,6.65),ochre)
    box((-3.9,.95,2.71),(2.6,.15,1.15),oak)
    solid((-3.9,.49,2.71),(2.6,1.0,1.15))
    for x in (-4.94,-2.86):
        for z in (2.31,3.11):
            box((x,.49,z),(.14,.90,.14),brown)
    pot(-4.84,1.03,2.67)
    box((4.1,.75,-3.77),(2.28,1.37,.96),wood,hit=True)
    for y in (.32,.74,1.14):
        box((4.1,y,-3.24),(2.09,.35,.12),oak)
        box((4.1,y,-3.15),(.22,.063,.11),iron)
    box((0,4.02,0),(12.05,.24,10.05),terracotta if flat else wood,hit=True)
    if flat:
        stairs()
        for s in (-1,1):
            box((0,4.32,s*4.87),(12,.46,.31),milk,hit=True)
        box((-5.80,4.32,0),(.31,.46,9.6),milk,hit=True)
        box((5.80,4.32,-1.34),(.31,.46,6.84),milk,hit=True)
        for x in (-5.16,-1.29):
            for z in (-3.82,3.82):
                box((x,5.53,z),(.15,2.85,.15),wood)
        for x in (-5.16,-1.29):
            box((x,6.94,0),(.17,.16,8.48),brown)
        for z in (-3.84,0,3.84):
            box((-3.2,6.91,z),(4.43,.21,.17),wood)
        for j in range(9):
            box((-5.12+j*.48,7.035,0),(.485,.05,8.1),awning if j%3!=1 else milk)
        solid((-3.2,7.02,0),(4.34,.1,8.1))
        pot(-4.14,4.14,-3.27)
        pot(-3.23,4.14,-3.76)
    else:
        for x in (-5.68,5.68):
            # Gable infill
            add([(-.2,0,-4.95),(-.2,0,4.95),(-.2,1.78,0),
                 (.2,0,-4.95),(.2,0,4.95),(.2,1.78,0)],
                [(0,1,2),(3,5,4),(0,3,4,1),(1,4,5,2),(2,5,3,0)],(x,4.06,0),plaster)
        for s in (-1,1):
            tilt = 19*s
            box((0,4.96,s*2.7),(12.63,.24,5.77),terracotta,(tilt,0,0),True)
            for j in range(26):
                box((-6.18+.492*j,5.094,s*2.7),(.114,.113,5.72),
                    rng.choice((roof,'e37440','cb552c')),(tilt,0,0))
        span((-6.42,5.99,0),(6.42,5.99,0),.21,roof)
        box((-4.34,5.49,2.1),(1.04,2.35,.96),cream,hit=True)
        box((-4.34,6.68,2.1),(1.25,.25,1.17),roof)
    finish()


def phare():
    model('Phare')
    drum((0,.48,0),5.24,4.76,1.12,stone,16)
    for i,c in enumerate((milk,red,milk,red,milk)):
        y = 3.2+i*4.4
        drum((0,y,0),4.1-.29*i,3.81-.29*i,4.40,c,16)
        # Approximate octagonal collision by 2 overlapping rotated squares.
        for a in (0,45):
            r = (4.0-.29*i)*1.79
            solid((0,y,0),(r,4.41,r),(0,a,0))
        for t in range(3):
            a = (i*37+t*120)*pi/180
            box((math.sin(a)*(3.92-.29*i),y,math.cos(a)*(3.92-.29*i)),(.70,1.69,.32),shadow,(0,math.degrees(a),0))
    solid((0,.48,0),(8.44,1.12,8.44))
    solid((0,.48,0),(8.44,1.12,8.44),(0,45,0))
    box((0,2.77,-4.01),(2.14,3.65,.29),sea)
    box((0,4.63,-4.08),(2.49,.18,.72),cream)
    lantern(0,4.23,-4.25)
    drum((0,23.38,0),2.68,4.51,1.05,cream,16)
    drum((0,24.01,0),4.51,4.51,.30,iron,16)
    for a in (0,45):
        solid((0,23.88,0),(7.63,.57,7.63),(0,a,0))
    for j in range(16):
        a,b = j*pi/8,(j+1)*pi/8
        x,z = 4.28*math.cos(a),4.28*math.sin(a)
        span((x,24.10,z),(x,25.39,z),.065,iron)
        span((x,25.39,z),(4.28*math.cos(b),25.39,4.28*math.sin(b)),.077,iron)
    drum((0,24.72,0),2.58,2.47,1.26,red,16)
    drum((0,26.67,0),2.25,2.28,3,lemon,12)
    for i in range(12):
        a = i*pi/6
        span((2.26*math.cos(a),25.35,2.26*math.sin(a)),(2.26*math.cos(a),28.24,2.26*math.sin(a)),.12,iron)
    for y in (25.35,26.83,28.17):
        drum((0,y,0),2.51,2.51,.18,iron,12)
    drum((0,29,0),3,.29,1.59,red,16)
    solid((0,26.64,0),(4.21,5.04,4.21))
    drum((0,30.99,0),.15,.053,2.73,iron)
    span((0,31.42,0),(3.36,31.14,0),.73,ochre,.06,4)
    finish()


def salt():
    model('Hangar')
    for s in (-1,1):
        for t in (-1,1):
            box((s*6.10,3,t*12),(5.8,6.18,.44),sea,hit=True)
            box((s*6.10,4.56,t*12),(5.84,.77,.48),ochre)
            box((s*3.22,2.48,t*12),(.25,5.11,.63),iron)
        box((0,5.49,s*12),(6.4,1.16,.44),jade,hit=True)
        box((0,4.99,s*12),(6.68,.22,.71),iron)
        box((s*8.83,2.97,0),(.36,6.19,24),sea,hit=True)
        box((s*8.83,4.56,0),(.39,.77,24),ochre)
        box((s*8.83,.40,0),(.56,1,24),stone)
        for j in range(13):
            box((s*8.83,2.97,j*2-12),(.49,6.19,.16),jade)
        for z in (-10,-6,-2,2,6,10):
            box((s*9.1,3.43,z),(.23,1.36,2.82),shadow)
            for k in (-1,0,1):
                box((s*9.22,3.43,z+k*.87),(.19,1.11,.75),'8dd2d7')
        box((s*4.55,7.15,0),(9.63,.27,25.5),jade,(0,0,-s*13),True)
        for j in range(13):
            box((s*4.55,7.27,j*2.08-12.48),(9.63,.19,.16),sea,(0,0,-s*13))
        add([(-9,0,-.18),(9,0,-.18),(0,2.3,-.18),(-9,0,.18),(9,0,.18),(0,2.3,.18)],
            [(0,2,1),(3,4,5),(0,1,4,3),(1,2,5,4),(2,0,3,5)],(0,5.99,12*s),milk)
    for z in (-10,-5,0,5,10):
        box((0,5.99,z),(17.62,.24,.25),iron)
        lantern(0,5.67,z)
    finish()

    model('Jetty')
    for i in range(34):
        box((0,.226,i*.52-8.58),(2.54,.20,.51),rng.choice((oak,wood,'c38754')))
    for i in (-8,-4,0,4,8):
        for s in (-1,1):
            box((1.27*s,.16,i),(.22,.88,.25),brown)
            box((1.27*s,.48,i),(.24,.14,.27),milk)
    solid((0,.211,0),(2.54,.24,17.7))
    finish()


def market():
    model('Stall')
    for s in (-1,1):
        for t in (-1,1):
            box((s*2.1,1.56,t*1.35),(.15,3.25,.17),wood)
        box((s*2.1,3.02,0),(.24,.16,3.43),brown)
    for j in range(9):
        x = (j-4)*.54
        c = ochre if j%3!=1 else milk
        box((x,3.22,0),(.543,.085,3.93),c,(-6,0,0))
        box((x,2.86,-1.92),(.54,.42,.09),c)
        box((x,3.24,1.92),(.54,.39,.09),c)
    solid((0,3.22,0),(4.86,.10,3.93),(-6,0,0))
    box((0,.58,-1),(4.73,1.19,1.14),oak,hit=True)
    for x in (-1.6,-.53,.53,1.6):
        box((x,1.18,-1),(.98,.21,.92),wood)
        for j in range(7):
            lump((x+rng.uniform(-.35,.35),1.33,-1+rng.uniform(-.29,.29)),(.165,.18,.165),
                 lemon if abs(x)>1 else red)
    finish()

    model('Garland')
    for s in (-1,1):
        box((s*7,3.25,0),(.15,6.72,.15),wood)
        box((s*7,6.5,0),(.22,.22,.21),lemon)
    def cord(t): return (t,4.87+t*t*.032,0)
    for j in range(16):
        a,b = cord(-7+.875*j),cord(-7+.875*(j+1))
        span(a,b,.021,iron,n=4)
        p = (V(a)+V(b))/2+V((.15,-.79,.19))
        add((a,b,p),((0,1,2),(0,2,1)),(0,0,0),[ochre,red,milk,jade][j%4])
    finish()

    model('Crate')
    box((0,.79,0),(1.59,1.59,1.59),wood)
    for s in (-1,1):
        for y in (.16,.81,1.44):
            box((0,y,.82*s),(1.73,.19,.12),oak)
            box((.82*s,y,0),(.12,.19,1.73),oak)
        for t in (-1,1):
            box((.749*s,.80,.749*t),(.18,1.69,.19),brown)
        box((.45*s,.81,0),(.14,1.69,1.82),sea)
    solid((0,.76,0),(1.70,1.81,1.70))
    finish()

    model('Wall')
    box((0,.25,0),(5.8,1.80,.64),stone)
    for j in range(3):
        for k in range(5):
            box(((k-2)*1.13,.14+j*.41,0),(1.11,.39,.68),rng.choice((cream,'f0d7b6','e7c196')))
    box((0,1.15,0),(5.93,.16,.82),milk)
    solid((0,.25,0),(5.86,1.91,.73))
    finish()


def pines():
    model('Pine')
    span((0,-.8,0),(.32,2.54,0),.52,brown,.35,8)
    span((.32,2.34,0),(-.78,4.79,.17),.37,wood,.21)
    solid((.11,1.14,0),(.82,3.81,.8))
    solid((-.28,3.41,.03),(.57,2.19,.61),(0,0,24))
    for x,y,z in ((-2.37,4.74,.44),(-2.01,5.5,-1.09),(1.09,4.34,.07),(-.21,5.06,1.41),(-.79,6.17,.16)):
        span((.08,3.25,.09),(x,y,z),.18,brown,.074,5)
        lump((x,y,z),(2.49,1.16,1.94),'236856')
        lump((x-.22,y+.51,z),(2.45,1.13,1.99),rng.choice(('4f924c','519a54','74a948')))
    finish()
    model('Cypress')
    span((0,-.53,0),(0,2,0),.29,brown,.17)
    for x,y,z,r,h,c in [(0,2.7,0,1.22,2.51,'246051'),(-.1,4,0,1.07,2.86,'247452'),
                          (-.23,5.62,0,.96,2.31,'378852'),(-.41,6.8,0,.61,1.79,'4f924c')]:
        lump((x,y,z),(r,h,r),c,.077)
    solid((0,3,0),(1.25,7,1.29))
    finish()
    model('Rock')
    drum((0,.31,0),1.99,1.62,2.14,'d4b68f',7)
    drum((0,1.46,0),1.69,1.21,.57,'f4dfb8',7)
    lump((-1.02,.37,.31),(1.41,1.06,1.12),'ebcc98',.07)
    solid((0,.37,0),(2.76,2.61,2.79),(0,-18,0))
    finish()
    model('Agave')
    for j in range(9):
        a = j*2*pi/9
        span((0,-.1,0),(.66*math.cos(a),rng.uniform(.38,.96),.67*math.sin(a)),.16,
             rng.choice(('438659','70a253','689854')),.011,4)
    finish()
    model('Grass')
    for j in range(7):
        a = j*2*pi/7
        p = .32*math.cos(a)
        q = .32*math.sin(a)
        add(((-.16,-.1,0),(.16,-.1,0),(-.14,rng.uniform(.35,.68),.16)),
            ((0,1,2),(0,2,1)),(p,-.015,q),rng.choice(('c8b757','d6ce71','ada84b')),(0,j*54,0))
    finish()


def turbine():
    model('Mast')
    drum((0,.6,0),2.22,1.61,2.45,stone,10)
    drum((0,6.81,0),.93,.41,10.36,milk)
    drum((0,3,0),.92,.84,1.1,ochre)
    drum((0,11.43,0),.52,.51,.73,red)
    drum((0,12,0),1,.71,2.66,sea,10,(90,0,0))
    solid((0,.61,0),(3.52,2.51,3.5))
    solid((0,6.76,0),(1.29,11.84,1.31))
    finish()
    model('Rotor')
    for i in range(3):
        a = 120*i
        p = -math.sin(rad(a)),math.cos(rad(a))
        span((0,0,0),(p[0]*6.11,p[1]*6.11,0),.22,iron,.087)
        add(((0,1,0),(-1.22,4.36,.41),(-.46,6.09,.04),(0,5.93,0)),
            ((0,1,2,3),(3,2,1,0)),(0,0,0),ochre,(0,0,a))
        add(((0,1,0),(-1.22,4.36,.41),(-1.09,4.92,.28),(0,1.98,0)),
            ((0,1,2,3),(3,2,1,0)),(0,0,0),milk,(0,0,a))
    drum((0,0,0),.73,.38,1.17,red,10,(90,0,0))
    finish()


def lateen():
    model('Lateen')
    # A shallow wooden skiff. The gold lateen sail curls away from the spar.
    stations = [(-4.3,.76,1.04),(-2.75,1.38,.86),(1.34,1.43,.93),
                (3.15,.85,1.17),(4.34,.04,1.47)]
    for (z,w,h),(z2,w2,h2) in zip(stations,stations[1:]):
        for side in (-1,1):
            x,x2 = w*side,w2*side
            quad = [(x*.7,-.39,z),(x,h,z),(x2,h2,z2),(x2*.7,-.39,z2)]
            add(quad,((0,1,2,3),(3,2,1,0)),(0,0,0),sea)
            span((x,h,z),(x2,h2,z2),.11,milk,n=5)
            span((x*.96,h-.25,z),(x2*.96,h2-.25,z2),.082,red,n=5)
        add(((-w,h,z),(w,h,z),(w2,h2,z2),(-w2,h2,z2)),((0,3,2,1),),(0,0,0),oak)
    box((0,.29,-4.29),(1.57,1.53,.1),sea)
    solid((0,.41,-1.02),(2.48,1.02,5.47))
    solid((0,.51,2.4),(1.58,1.01,1.54))
    for z in (-2.74,-1.3,1.34):
        box((0,1.02,z),(2.59,.18,.44),milk)
    span((0,.77,0),(0,7.36,0),.134,brown,.08)
    span((0,8.48,-3.93),(0,1.98,4.14),.08,wood,.11)
    edge = [(0,8.18,-3.63),(.76,5.56,-3.33),(.78,2.73,-3.19),
            (.06,1.72,-2.99),(.58,1.83,-.35),(.66,1.97,1.58),(.04,2.07,3.98)]
    for k in range(len(edge)-1):
        add([edge[k],edge[k+1],(1.09,4.37,-.91)],
            ((0,1,2),(2,1,0)),(0,0,0),lemon if k%3==2 else ochre)
    span((0,7.26,0),(0,1.36,-4.26),.023,brown,n=4)
    span((0,6.98,0),(0,1.46,4.32),.026,brown,n=4)
    span((0,8.37,-3.84),(-1.83,8.43,-3.98),.34,red,.01,4)
    finish()


def export():
    objects = [o for o in bpy.context.scene.objects if o.get('sillage_scenery')]
    with (OUT / 'Modules.bytes').open('wb') as out:
        out.write(struct.pack('<i',len(objects)))
        for obj in objects:
            mesh = obj.data
            mesh.calc_loop_triangles()
            col = [o for o in obj.children if o.type=='EMPTY']
            name = obj.name.encode('utf-8')
            out.write(struct.pack('<B',len(name)) + name)
            out.write(struct.pack('<iii',len(mesh.loops),len(mesh.loop_triangles)*3,len(col)))
            uv = mesh.uv_layers.active
            for poly in mesh.polygons:
                c = mesh.materials[poly.material_index].diffuse_color
                for i in poly.loop_indices:
                    p = mesh.vertices[mesh.loops[i].vertex_index].co
                    n = poly.normal
                    out.write(struct.pack('<8f4B',p.x,p.z,-p.y,n.x,n.z,-n.y,*uv.data[i].uv,
                                          *(int(round(255*min(max(v,0),1))) for v in c)))
            for f in mesh.loop_triangles:
                out.write(struct.pack('<3i',*f.loops))
            for o in col:
                p,r,s = o.location,o.rotation_euler,o.scale
                out.write(struct.pack('<9f',p.x,p.z,-p.y,s.x*2,s.z*2,s.y*2,
                                      *(math.degrees(v) for v in (r.x,r.z,-r.y))))
            print(obj.name,len(mesh.loop_triangles),'tris',len(col),'boxes')


def check():
    objects = [o for o in bpy.context.scene.objects if o.get('sillage_scenery')]
    if not objects:
        raise ValueError('Open ArtSource/Scenery.blend first.')
    for obj in objects:
        mesh = obj.data
        if not mesh.uv_layers.active or not mesh.materials:
            raise ValueError('Missing UV or palette: ' + obj.name)
        if any(f.area < 1e-8 or f.normal.length < .99 for f in mesh.polygons):
            raise ValueError('Invalid face: ' + obj.name)
        if any(min(child.scale) <= 0 for child in obj.children if child.type == 'EMPTY'):
            raise ValueError('Invalid solid: ' + obj.name)
    print(len(objects), 'scenery modules checked.')


def preview():
    s=bpy.context.scene
    s.render.engine='CYCLES'
    s.cycles.samples=16
    s.cycles.use_denoising=True
    s.render.resolution_x=1440
    s.render.resolution_y=740
    s.render.resolution_percentage=100
    s.render.threads_mode='FIXED'
    s.render.threads=2
    s.view_settings.view_transform='Standard'
    s.world=bpy.data.worlds.new("Sky")
    s.world.color=(.43,.67,.91)
    for o in bpy.data.objects:
        o.hide_render=True
    def show(name,x,y,z=0,r=0):
        ob=bpy.data.objects[name]
        ob.location=(x,y,z)
        ob.rotation_euler.z=r
        ob.hide_render=False
    show("Villa",-8,1)
    show("Maison",7,1)
    show("Patio",21,0)
    show("Stall",0,10)
    show("Pine",-15,10)
    show("Crate",3,11)
    show("Garland",0,8)
    show("Cypress",14,7)
    show("Phare",-18,-32)
    show("Hangar",13,-23)
    show("Wall",-6,11)
    show("Rock",-19,7)
    show("Agave",-16,9)

    show("Rotor",26,-9,12)
    show("Mast",26,-10.65)
    bpy.ops.object.light_add(type='SUN',location=(22,11,45))
    lamp=bpy.context.object
    lamp.data.energy=2.3
    lamp.rotation_euler=(.5,.57,.53)
    bpy.ops.mesh.primitive_plane_add(size=1000)
    base=bpy.context.object
    sand=bpy.data.materials.new(name='ground')
    sand.diffuse_color=(.72,.49,.26,1)
    base.data.materials.append(sand)
    bpy.ops.object.camera_add()
    cam=bpy.context.object
    s.camera=cam
    cam.location=(14,55,16)
    cam.rotation_euler=(Vector((2,0,10))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.lens=30
    s.render.filepath=str(ROOT/'ArtSource'/'SceneryPreview.png')
    print(s.render.filepath)
    bpy.ops.render.render(write_still=True)


args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
if not args:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    house('Villa',milk,sea,True,ochre)
    house('Maison',cream,jade,False,ochre)
    house('Patio','ffac79',blue,True,'de6340')
    phare()
    salt()
    market()
    pines()
    turbine()
    lateen()
    check()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'ArtSource' / 'Scenery.blend'),compress=True)
    export()
else:
    check()
    if 'export' in args:
        export()
    if 'preview' in args:
        preview()

