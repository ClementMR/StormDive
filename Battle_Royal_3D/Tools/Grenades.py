# STORMDIVE — blender -b --factory-startup --python-exit-code 1 --python Tools/Grenades.py
# Géométrie, repères, nuancier et export communs à Tools/Pilot.py.
import base64, io, json, math, struct, sys, uuid, zlib
from pathlib import Path
import bpy, bmesh
from mathutils import Vector
from math import cos, sin, pi

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Sillage/Resources/Pilot'
ART = ROOT / 'ArtSource/Pilot'
for d in (OUT, ART):
    d.mkdir(exist_ok=True, parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0

# Couleurs indexées. Les emplacements amber, rust, gold changent par équipage.
PALETTE = dict(
    night='102038', blue='1B344C', ink='0A1627', denim='355877',
    metal='84A7AF', white='FFF3DB', sand='D8BB91', leather='A25A36',
    amber='F9A12B', rust='C54825', gold='FFD565', red='FB4A37',
    petrol='176476', visor='1087A5', cyan='54E5EE', ice='DBFFF9',
    mint='2FC5A6', marine='236DA3', lime='C6DE64', stone='587889',
    shell='D8E6DD', grey='62617A', plum='8C5064', orange='FF822B',
)
COLORS = {name:bytes.fromhex(code) for name,code in PALETTE.items()}
IDX = list(COLORS).index
materials = []
for name, rgb in COLORS.items():
    material = bpy.data.materials.new(name)
    material.diffuse_color = [pow(i/255,2.2) for i in rgb] + [1]
    materials.append(material)
parts = {}
def B(v):
    x,y,z = v
    return Vector((x,z,y))

class Piece:
    def __init__(self, name, pivot):
        self.name, self.pivot = name, pivot
        self.mesh = bmesh.new()
        self.regions = []

    def shape(self, vertices, faces, color, bevel=0):
        obj = bmesh.new()
        verts = [obj.verts.new(B(v)) for v in vertices]
        for face in faces:
            obj.faces.new([verts[j] for j in face])
        bmesh.ops.recalc_face_normals(obj,faces=list(obj.faces))
        if bevel:
            bmesh.ops.bevel(obj, geom=list(obj.edges), offset=bevel, segments=1,
                            affect='EDGES', clamp_overlap=True)
        mapping = {v:self.mesh.verts.new(v.co) for v in obj.verts}
        for f in obj.faces:
            face = self.mesh.faces.new([mapping[v] for v in f.verts])
            face.material_index = IDX(color)
        obj.free()

    def commit(self):
        data = bpy.data.meshes.new(self.name)
        for mat in materials:
            data.materials.append(mat)
        self.mesh.normal_update()
        self.mesh.to_mesh(data)
        self.mesh.free()
        layer = data.uv_layers.new(name='Nuancier')
        for face in data.polygons:
            for loop in face.loop_indices:
                layer.data[loop].uv = ((face.material_index+.5)/len(COLORS),.5)
        data.update()
        assert not data.validate(verbose=True), self.name
        obj = bpy.data.objects.new(self.name, data)
        bpy.context.scene.collection.objects.link(obj)
        obj.location = B(self.pivot)
        parts[self.name] = obj

def begin(name, pivot=(0,0,0)):
    global part
    part = Piece(name, pivot)

def box(center, size, color, bevel=.006, angle=0, axis=(1,0,0)):
    from mathutils import Quaternion
    q = Quaternion(axis, math.radians(angle))
    verts = [Vector(center) + q @ Vector((x*size[0]/2,y*size[1]/2,z*size[2]/2))
             for x,y,z in [(-1,-1,-1),(-1,1,-1),(1,1,-1),(1,-1,-1),
                           (-1,-1,1),(-1,1,1),(1,1,1),(1,-1,1)]]
    loft(verts, 4, color, min(bevel,min(size)*.4))

def loft(verts, sides, color, bevel=0):
    faces = [list(range(sides)),list(range(len(verts)-sides,len(verts)))]
    for start in range(0,len(verts)-sides,sides):
        for i in range(sides):
            a,b = start+i,start+(i+1)%sides
            faces.append((a,b,b+sides,a+sides))
    part.shape(verts,faces,color,bevel)

def profile(rows, color, n=12, center=(0,0,0)):
    # hauteur, demi-largeur, profondeur, décalage longitudinal
    verts=[]
    for y,rx,rz,*z in rows:
        for i in range(n):
            angle = 2*pi*(i+.5)/n
            verts.append(Vector(center)+Vector((sin(angle)*rx,y,cos(angle)*rz+(z[0] if z else 0))))
    loft(verts,n,color)

def rod(start, end, r, color, n=8, r2=None):
    a,b = Vector(start),Vector(end)
    w=(b-a).normalized()
    u=w.orthogonal().normalized()
    v=w.cross(u)
    verts=[p+rad*(u*cos(2*pi*i/n)+v*sin(2*pi*i/n))
           for p,rad in ((a,r),(b,r2 if r2 is not None else r)) for i in range(n)]
    loft(verts,n,color)

def pack():
    # Géométrie locale, normale et indice du nuancier par sommet.
    # Bascule de Y et Z = réflexion, donc ordre des triangles inversé.
    dest=OUT/'Grenades.bytes'
    total=0
    with io.BytesIO() as stream:
        put=stream.write
        put(bytes([len(COLORS)]))
        put(b''.join(COLORS.values()))
        put(bytes([len(parts)]))
        for name,obj in parts.items():
            data=obj.data
            data.calc_loop_triangles()
            lut={}
            ids=[]
            for tri in data.loop_triangles:
                n=B(tri.normal)
                assert .99<n.length<1.01, (name,n)
                for v in reversed(tri.vertices):
                    co=B(data.vertices[v].co)
                    row=struct.pack('<ffffffB',*co,*n,tri.material_index)
                    if row not in lut:
                        lut[row]=len(lut)
                    ids.append(lut[row])
            assert len(lut)<65535
            put(bytes([len(name)])+name.encode('ascii'))
            put(struct.pack('<II',len(lut),len(ids)))
            put(b''.join(lut.keys()))
            put(struct.pack('<'+'H'*len(ids),*ids))
            total+=len(ids)//3
        blob=stream.getvalue()
    if not dest.exists() or dest.read_bytes()!=blob:
        dest.write_bytes(blob)
    print('Packed',len(parts),'parts /',total,'triangles in',dest.stat().st_size,'bytes')

def top(height):
    rod((0,height-.01,0),(0,height+.018,0),.026,'ink')
    box((.012,height+.022,0),(.079,.012,.026),'shell')
    box((.055,height-.011,0),(.011,.078,.021),'metal',.003,16,(0,0,1))
    for k in range(10):
        def vertex(i):
            a=2*pi*i/10
            return (-.03+.017*cos(a),height+.018+.017*sin(a),.018)
        rod(vertex(k),vertex(k+1),.003,'gold',5)

# Coque corail segmentée.
begin('Prop9',(-.25,0,0))
profile([(-.082,.041,.041),(-.048,.079,.079),(.015,.083,.083),(.067,.043,.043)],'night')
for y,r in [(-.062,.062),(-.028,.082),(.007,.084),(.042,.065)]:
    profile([(y-.014,r-.004,r-.004),(y-.009,r+.005,r+.005),(y+.012,r,r)],'red',10)
for k in range(8):
    a=2*pi*k/8
    rod((.07*cos(a),-.063,.07*sin(a)),(.089*cos(a),.009,.089*sin(a)),.004,'ink',5)
top(.063)
part.commit()

# Fumigène cylindrique, double bande et évents d'éjection.
begin('Prop10',(0,0,0))
rod((0,-.106,0),(0,.084,0),.061,'shell',14)
for y,c in [(-.111,'night'),(-.089,'mint'),(-.028,'petrol'),(.0,'petrol'),(.056,'mint'),(.078,'night')]:
    rod((0,y,0),(0,y+.016,0),.065,c,14)
for k in range(8):
    a=2*pi*k/8
    rod((.055*cos(a),.067,.055*sin(a)),(.066*cos(a),.067,.066*sin(a)),.006,'night',6)
top(.092)
part.commit()

# Impulsion, sphère en suspension dans une cage à quatre ailettes.
begin('Prop11',(.25,0,0))
profile([(-.079,.039,.039),(-.05,.069,.069),(0,.08,.08),(.05,.069,.069),(.079,.039,.039)],'cyan',12)
for y in (-.067,.055):
    rod((0,y,0),(0,y+.012,0),.073,'night',12)
for k in range(4):
    a=pi*.5*k
    for side in (-1,1):
        rod((.093*cos(a),0,.093*sin(a)),(.05*cos(a),.086*side,.05*sin(a)),.014,'marine',6)
rod((0,-.012,0),(0,.012,0),.096,'ink',12)
rod((0,-.006,0),(0,.006,0),.098,'ice',12)
top(.08)
part.commit()

bpy.context.view_layer.update()
pack()
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'Grenades.blend'),compress=True)
