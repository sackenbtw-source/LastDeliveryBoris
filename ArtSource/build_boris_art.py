import bpy, bmesh, math, random, sys
from mathutils import Vector, Quaternion
from pathlib import Path
random.seed(45)
SRC=Path(__file__).resolve().parent
OUT=SRC.parent/'LastDeliveryBoris/Assets/Game/Art/Models';OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def material(name,color,metal=0,rough=.8):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;return m
M={
 'wood':material('Timber / weathered honey',(.25,.15,.085)), 'board':material('Timber / grey endgrain',(.37,.29,.19)),
 'darkwood':material('Timber / seams',(.10,.07,.045)), 'snow':material('Snow / blue white',(.72,.83,.87)),
 'blue':material('Enamel / faded petrol',(.07,.18,.21),.3,.55), 'orange':material('Primer / muted orange',(.55,.17,.045),.25),
 'iron':material('Galvanised iron',(.20,.25,.27),.7,.55), 'black':material('Rubber and shadow',(.025,.035,.04)),
 'glass':material('Window / warm interior',(.9,.48,.16),0,.4), 'rock':material('Rock / slate',(.21,.27,.3)),
 'rocklight':material('Rock / weathered facet',(.32,.37,.38)), 'rockdark':material('Rock / wet facet',(.13,.19,.22)),
 'green':material('Spruce / shadow',(.035,.105,.09)), 'greenlight':material('Spruce / needles',(.08,.19,.14))}
glass=M['glass'].node_tree.nodes.get('Principled BSDF');glass.inputs['Emission Color'].default_value=(1,.38,.08,1);glass.inputs['Emission Strength'].default_value=.6
def v(p):return (p[0],-p[2],p[1])
COL=None
def adopt(o,name,mat):
 o.name=name
 for c in list(o.users_collection):c.objects.unlink(o)
 COL.objects.link(o)
 if mat:o.data.materials.append(M[mat] if isinstance(mat,str) else mat)
 return o
def cube(name,pos,size,mat,bevel=.02):
 bpy.ops.mesh.primitive_cube_add(size=1,location=v(pos));o=adopt(bpy.context.object,name,mat);o.dimensions=(size[0],size[2],size[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bevel:
  m=o.modifiers.new('Soft manufactured edges','BEVEL');m.width=min(bevel,min(size)*.22);m.segments=2
  bpy.ops.object.modifier_apply(modifier=m.name)
 return o
def cyl(name,pos,radius,depth,mat,axis='Y',vertices=12):
 bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=radius,depth=depth,location=v(pos));o=adopt(bpy.context.object,name,mat)
 if axis=='X':o.rotation_euler[1]=math.pi/2
 if axis=='Z':o.rotation_euler[0]=math.pi/2
 return o
def mesh(name,points,faces,mat):
 m=bpy.data.meshes.new(name);m.from_pydata([v(p) for p in points],[],faces);m.update();o=bpy.data.objects.new(name,m);COL.objects.link(o);m.materials.append(M[mat]);return o
def roof(width,depth,eave,ridge):
 x=width/2;z=depth/2
 for side in [-1,1]:
  top=[(0,ridge,-z),(side*x,eave,-z),(side*x,eave,z),(0,ridge,z)]
  pts=top+[(a,b-.18,c) for a,b,c in top]
  faces=[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]
  mesh('Closed roof slab',pts,faces,'darkwood')
  pts=[(a,b+.10,c) for a,b,c in top]+[(a,b+.015,c) for a,b,c in top]
  mesh('Thick snow on roof',pts,faces,'snow')
 for zz in [-z+.25,z-.25]:
  pts=[(-x+.25,eave-.12,zz),(x-.25,eave-.12,zz),(0,ridge-.18,zz),(-x+.25,eave-.12,zz+.07),(x-.25,eave-.12,zz+.07),(0,ridge-.18,zz+.07)]
  mesh('Solid timber gable',pts,[(0,2,1),(3,4,5),(0,1,4,3),(1,2,5,4),(2,0,3,5)],'wood')
 for zz in [-z,z]:
  for side in [-1,1]:
   a=Vector(v((0,ridge,zz)));b=Vector(v((side*x,eave,zz)));mid=(a+b)*.5
   bpy.ops.mesh.primitive_cube_add(size=1,location=mid);o=adopt(bpy.context.object,'Gable fascia','board');o.dimensions=(.14,.16,(a-b).length);o.rotation_euler=(a-b).to_track_quat('Z','Y').to_euler();bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)

def office():
 cube('Stone foundation',(0,.09,0),(7.15,.22,9.15),'rocklight',.05)
 cube('Main wall',(0,1.8,0),(7,3.45,9),'wood',.03)
 for z in [-4.52,4.52]:
  for i in range(23):cube('Vertical siding',(-3.4+i*.30,1.83,z),(.27,3.4,.08),'board' if i%5==0 else 'wood',.012)
 for x in [-3.52,3.52]:
  for i in range(30):cube('Side siding',(x,1.83,-4.35+i*.30),(.08,3.4,.27),'wood',.01)
 for x in [-3.5,3.5]:
  for z in [-4.5,4.5]:cube('Corner trim',(x,1.85,z),(.16,3.5,.16),'board')
 for x in [-2,2]:
  cube('Window frame',(x,1.95,-4.59),(1.55,1.55,.16),'darkwood')
  cube('Window light',(x,1.95,-4.69),(1.30,1.29,.055),'glass')
  cube('Window muntin',(x,1.95,-4.73),(.07,1.35,.04),'board')
  cube('Window crossbar',(x,1.95,-4.73),(1.35,.07,.04),'board')
  cube('Snow on sill',(x,1.2,-4.71),(1.75,.10,.32),'snow')
 cube('Door recess backing',(3.62,1.22,0),(.14,2.44,1.82),'darkwood')
 cube('Service door',(3.74,1.20,0),(.12,2.25,1.45),'blue')
 for z in [-.78,.78]:cube('Door jamb',(3.79,1.23,z),(.18,2.45,.18),'board')
 cube('Door header',(3.79,2.38,0),(.18,.18,1.74),'board')
 cube('Door handle',(3.84,1.2,-.48),(.1,.25,.06),'iron')
 cube('Threshold',(3.91,.13,0),(.9,.26,1.8),'wood')
 roof(7.8,9.9,3.48,4.65)
 cube('Chimney',(1.7,4.4,2.4),(.6,2.1,.6),'iron');cube('Chimney hood',(1.7,5.52,2.4),(.9,.15,.9),'black')
def store():
 cube('Foundation',(0,.07,0),(4.4,.18,7.2),'rocklight');cube('Store walls',(0,1.45,0),(4.2,2.8,7),'blue')
 for x in [-2.13,2.13]:
  for z in range(14):cube('Corrugated rib',(x,1.48,-3.25+z*.5),(.07,2.8,.05),'iron',.005)
 cube('Loading doors',(-2.18,1.18,0),(.13,2.25,2.5),'wood')
 for z in [-.6,.6]:cube('Door bracing',(-2.26,1.2,z),(.08,2.2,.1),'iron')
 for y in [.32,2.1]:cube('Door strap',(-2.27,y,0),(.08,.12,2.5),'iron')
 roof(4.8,7.7,2.82,3.55)
def pallet():
 for x in [-.61,0,.61]:cube('Pallet bearer',(x,.10,0),(.18,.2,1.45),'darkwood',.008)
 for z in [-.6,-.3,0,.3,.6]:cube('Pallet top plank',(0,.2475,z),(1.55,.075,.245),'board',.009)
def cargo():
 cube('Crate core',(0,0,0),(1.05,.71,.81),'wood')
 for x in [-.5,.5]:cube('Metal edge band',(x,0,0),(.08,.75,.85),'iron',.008)
 for y in [-.32,.32]:cube('Front batten',(0,y,-.415),(1.1,.11,.045),'board',.008)
 for x in [-.38,-.19,0,.19,.38]:cube('Lid plank',(x,.355,0),(.17,.04,.79),'board',.005)
 cube('Rear batten',(0,.32,.415),(1.1,.11,.045),'board',.008)
 cube('Magnetic lifting plate',(0,.403,0),(.28,.055,.26),'iron',.008)
def framed_panel(name, outside, opening, at_face, at_back, mat):
 # Four matching contours make a solid pressed panel with a real window aperture.
 count=len(outside)
 points=[face(u,v) for face in (at_face,at_back) for loop in (outside,opening) for u,v in loop]
 faces=[]
 for i in range(count):
  j=(i+1)%count
  for a,b in [(0,count),(count,count*3),(count*3,count*2),(count*2,0)]:
   faces.append((a+i,a+j,b+j,b+i))
 return mesh(name,points,faces,mat)

def clipped_opening(left,right,bottom,top,corner):
 return [(left+corner,bottom),(right-corner,bottom),(right,bottom+corner),(right,top-corner),
         (right-corner,top),(left+corner,top),(left,top-corner),(left,bottom+corner)]

def cab_pane(name,loop,place):
 obj=mesh('Laminated '+name,[place(x,y) for x,y in loop],[tuple(range(len(loop)))],'black')
 uv=obj.data.uv_layers.new(name='Glazing')
 lo=min(x for x,y in loop);hi=max(x for x,y in loop)
 bottom=min(y for x,y in loop);top=max(y for x,y in loop)
 for i,(x,y) in enumerate(loop):uv.data[i].uv=((x-lo)/(hi-lo),(y-bottom)/(top-bottom))

def strut(name,start,end,width,depth,mat):
 a,b=Vector(v(start)),Vector(v(end))
 c=tuple((a+b)*.5)
 obj=cube(name,(c[0],c[2],-c[1]),(width,(b-a).length,depth),mat,.004)
 obj.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()

def cabin():
 cube('Cabin floor',(0,.32,-.05),(2.3,.28,3.2),'blue',.07)
 cube('Rear bulkhead',(0,1.47,-1.68),(2.30,2.37,.15),'blue',.026)
 cube('Insulated roof',(0,2.65,-.208),(2.36,.18,3.10),'blue',.038)
 def rake(y):return 1.47-.105*(y-.32)
 def front(depth):return lambda x,y:(x,y,rake(y)+depth)
 # Use the raked leading edge also on the lower firewall and the upper windscreen header.
 front_outer=clipped_opening(-1.158,1.158,.345,2.614,.016)
 front_in=clipped_opening(-1.050,1.050,1.195,2.484,.085)
 framed_panel('Windscreen surround and closed firewall',front_outer,front_in,front(.012),front(-.068),'blue')
 framed_panel('Windscreen rubber reveal',clipped_opening(-1.062,1.062,1.183,2.496,.088),
              clipped_opening(-1.037,1.037,1.208,2.471,.083),front(-.072),front(-.044),'black')
 cab_pane('windscreen',front_in,front(-.052))
 def wiper(x,y,d):return front(d)(x,y)
 cyl('Wiper spindle',wiper(.64,1.18,.008),.028,.13,'iron',axis='Z',vertices=28)
 strut('Parked wiper arm',wiper(.64,1.18,.047),wiper(-.11,1.31,.018),.019,.017,'black')
 strut('Parked rubber blade',wiper(-.51,1.335,-.030),wiper(.27,1.284,-.030),.023,.022,'black')
 strut('Blade spring clip',wiper(-.11,1.31,-.033),wiper(-.11,1.31,.022),.031,.020,'iron')
 for side in [-1,1]:
  def side_face(x):return lambda z,y:(x*side,y,z)
  def side_loop(back,margin,bottom,top,c):
   def tip(y):return rake(y)-margin
   return [(back+c,bottom),(tip(bottom)-c,bottom),(tip(bottom+c),bottom+c),(tip(top-c),top-c),
           (tip(top)-c,top),(back+c,top),(back,top-c),(back,bottom+c)]
  outer=side_loop(-1.705,.009,.349,2.602,.012)
  window=side_loop(-1.536,.113,1.262,2.484,.09)
  framed_panel('Pressed side shell and pillars',outer,window,side_face(1.162),side_face(1.082),'blue')
  framed_panel('Side window rubber reveal',side_loop(-1.548,.101,1.250,2.496,.093),
               side_loop(-1.523,.126,1.275,2.471,.086),side_face(1.078),side_face(1.111),'black')
  cab_pane('side',window,side_face(1.10))
  cube('Rolled inner armrest',(side*1.068,1.249,-.105),(.064,.047,2.63),'black',.014)
  cube('Track assembly',(side*1.29,.20,.1),(.4,.49,4.2),'black',.13)
  for z in range(15):cube('Track cleat',(side*1.32,.44,-1.9+z*.28),(.38,.07,.10),'iron',.009)
  cube('Side shelf',(side*.87,.94,.10),(.44,.10,.52),'blue',.025)
  cube('Shelf bracket',(side*1.02,.82,.10),(.12,.23,.30),'iron')
 # A bolted floor pedestal carries the console; no suspended boxes.
 cube('Console pedestal',(0,.59,.61),(.54,.26,.32),'blue',.035)
 cube('Pedestal mounting foot',(0,.48,.61),(.66,.04,.44),'iron',.012)
 cube('Driver floor mat',(0,.475,-.06),(.67,.025,.69),'black',.018)
 for x in [-.28,.28]:
  for z in [.44,.78]:cyl('Floor fixing',(x,.505,z),.016,.012,'iron',vertices=16)
 cube('Console lower housing',(0,.83,.57),(1.12,.22,.39),'blue',.06)
 cube('Recessed instrument panel',(0,1.11,.43),(1.12,.51,.13),'black',.04)
 for x in [-.52,.52]:
  for y in [.90,1.32]:cyl('Panel fixing',(x,y,.35),.013,.012,'iron',axis='Z')
 cube('Instrument hood',(0,1.38,.47),(1.17,.045,.13),'blue',.018)
 cube('Front cowl',(0,.62,1.548),(2.12,.30,.27),'orange',.043)
 cube('Seat base',(0,.70,-.65),(.65,.45,.62),'iron',.04)
 cube('Seat cushion',(0,.91,-.58),(.66,.16,.67),'black',.07)
 cube('Seat back',(0,1.30,-.94),(.65,.73,.17),'black',.07)
 for side in [-1,1]:
  cube('Headlamp housing',(side*.70,.83,1.65),(.32,.22,.18),'black',.04)
  cube('Headlamp lens',(side*.70,.83,1.75),(.25,.15,.03),'glass',.015)
def rock(seed):
 from mathutils import noise
 random.seed(seed);offset=Vector((seed*.37,seed*.13,seed*.71))
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4,radius=1)
 o=adopt(bpy.context.object,'Weathered granite','rock')
 for vert in o.data.vertices:
  d=vert.co.normalized(); q=Vector(d)
  n=noise.noise_vector(d*2.1+offset);fine=noise.noise(d*8+offset)
  q+=n*.21+d*fine*.018
  q.z=min(q.z,.68+.23*q.x-.11*q.y)
  q.x=min(q.x,.88+.12*q.z);q.y=max(q.y,-.88-.1*q.z)
  vert.co=q
 xs=[p.co.x for p in o.data.vertices];ys=[p.co.y for p in o.data.vertices];zs=[p.co.z for p in o.data.vertices]
 for vert in o.data.vertices:
  vert.co.x=(vert.co.x-min(xs))/(max(xs)-min(xs))-.5
  vert.co.y=(vert.co.y-min(ys))/(max(ys)-min(ys))-.5
  vert.co.z=max(0,(vert.co.z-min(zs))/(max(zs)-min(zs))-.08)
 for poly in o.data.polygons:poly.use_smooth=True
 o.data.update()
def spruce():
 cyl('Spruce trunk',(0,3.6,0),.13,7.2,'wood',vertices=9)
 random.seed(54)
 for layer in range(9):
  h=1+layer*.70;r=1.9-layer*.18;points=[]
  for k in range(12):
   a=k*math.tau/12+layer*.42;rr=r*random.uniform(.78,1.14);points.append((math.cos(a)*rr,h+random.uniform(-.18,.18),math.sin(a)*rr))
  points.append((.04,h+1.55,0));faces=[(i,12,(i+1)%12) for i in range(12)]
  o=mesh('Irregular spruce boughs',points,faces,'green');o.data.materials.append(M['greenlight'])
  for poly in o.data.polygons:poly.material_index=random.randrange(2)
  mod=o.modifiers.new('Closed bough underside','SOLIDIFY');mod.thickness=.035;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
  # Snow lies on the upper part of each bough, with an uneven scalloped edge.
  upper=[(x*.76,y+.47,z*.76) for x,y,z in points[:-1]]+[(.04,h+1.60,0)]
  o=mesh('Snow on boughs',upper,faces,'snow');mod=o.modifiers.new('Snow edge','SOLIDIFY');mod.thickness=.025;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
def drum():
 cyl('Fuel drum',(0,.44,0),.29,.88,'blue',vertices=16)
 for y in [.06,.30,.60,.82]:cyl('Rolled steel band',(0,y,0),.305,.035,'iron',vertices=16)
 cyl('Cap',(.12,.90,0),.035,.035,'black')
def snowcap(name,x,y,z,radius,length):
 verts=[];faces=[];steps=7
 for row in range(7):
  zz=z+(row/6-.5)*length
  for j in range(steps):
   ang=(j/(steps-1)-.5)*1.65;rr=radius+.026+.008*math.sin(row*2+j*.8)
   verts.append((x+math.sin(ang)*rr,y+math.cos(ang)*rr,zz))
 for row in range(6):
  for j in range(steps-1):
   k=row*steps+j;faces.append((k,k+1,k+steps+1,k+steps))
 count=len(verts)
 for row in range(7):
  for j in range(steps):
   ang=(j/(steps-1)-.5)*1.65;rr=radius*.94
   verts.append((x+math.sin(ang)*rr,y+math.cos(ang)*rr,z+(row/6-.5)*length))
 faces+=tuple(tuple(v+count for v in reversed(f)) for f in list(faces))
 for row in range(6):
  for j in [0,steps-1]:
   k=row*steps+j;faces.append((k,k+steps,k+steps+count,k+count))
 for row in [0,6]:
  for j in range(steps-1):
   k=row*steps+j;faces.append((k,k+count,k+1+count,k+1))
 mesh(name,verts,faces,'snow')

def timber(name,x,y,z,r=.33,length=2.1,snow=True):
 cyl(name,(x,y,z),r,length,'wood',axis='Z',vertices=12)
 for end in [-1,1]:
  cyl('Cut end',(x,y,z+end*(length*.5+.008)),r*.92,.018,'board',axis='Z',vertices=12)
  cyl('End grain',(x,y,z+end*(length*.5+.019)),r*.45,.008,'wood',axis='Z',vertices=12)
 if snow:snowcap('Uneven snow on timber',x,y,z,r,length*.94)

def logstack():
 r=.33;spacing=.63;rise=math.sqrt((2*r)**2-(spacing/2)**2)*.97
 for layer in range(3):
  count=4-layer
  for i in range(count):timber('Stacked round timber',(i-(count-1)*.5)*spacing,r+layer*rise,0,r,2.1,snow=layer==2)

def loose_log():timber('Fallen round timber',0,.28,0,.28,3.2,True)

def stump():
 cyl('Stump',(0,.31,0),.44,.62,'wood',vertices=11)
 cyl('Saw cut',(0,.63,0),.405,.035,'board',vertices=11)
 for i in range(5):
  a=i*math.tau/5
  points=[]
  for radius,y,half in [(.25,-.02,.18),(.72,-.04,.10),(.25,.34,.12),(.72,.045,.07)]:
   for side in [-1,1]:points.append((math.cos(a)*radius+math.sin(a)*half*side,y,math.sin(a)*radius-math.cos(a)*half*side))
  mesh('Tapered root',points,[(0,1,3,2),(4,6,7,5),(0,2,6,4),(1,5,7,3),(0,4,5,1),(2,3,7,6)],'wood')

def wall_lamp():
 cube('Wall mounting plate',(0,0,-.025),(.18,.30,.06),'iron',.015)
 cube('Lamp arm',(0,.08,-.20),(.07,.07,.38),'iron',.008)
 cube('Lamp canopy',(0,.04,-.36),(.38,.10,.32),'black',.03)
 cube('Lamp diffuser',(0,-.045,-.36),(.26,.11,.23),'glass',.025)
 for x in [-.15,.15]:cube('Lamp protective cage',(x,-.05,-.36),(.025,.16,.27),'iron',.005)

def trailer():
 cube('Trailer frame',(0,.55,0),(3.5,.17,1.8),'iron',.04)
 cube('Trailer bed',(0,.68,0),(3.4,.10,1.7),'wood')
 for x in [-1.7,1.7]:cube('Trailer end',(x,1.03,0),(.12,.63,1.8),'blue')
 for z in [-.85,.85]:cube('Trailer side',(0,1.03,z),(3.5,.63,.12),'blue')
 for x in [-1.1,1.1]:
  for z in [-.98,.98]:
   cyl('Tyre',(x,.38,z),.38,.22,'black',axis='Z',vertices=16)
   cyl('Wheel hub',(x,.38,z*1.12),.18,.02,'iron',axis='Z')
 cube('Drawbar',(2.25,.48,0),(1.2,.1,.15),'iron')
 cyl('Trailer support',(2.6,.24,0),.055,.5,'iron')

def turned(name,profile,mat,segments=64):
 # A lathed, closed surface with smooth side normals and flat end caps.
 points=[]
 for y,r in profile:
  for i in range(segments):
   a=i*math.tau/segments;points.append((r*math.cos(a),y,r*math.sin(a)))
 faces=[]
 for j in range(len(profile)-1):
  for i in range(segments):
   k=j*segments+i;n=j*segments+(i+1)%segments;faces.append((k,n,n+segments,k+segments))
 faces.extend([tuple(range(segments-1,-1,-1)),tuple((len(profile)-1)*segments+i for i in range(segments))])
 o=mesh(name,points,faces,mat)
 for poly in o.data.polygons:poly.use_smooth=len(poly.vertices)==4
 return o

def thermos():
 turned('Smooth enamel vacuum flask',[(.014,.041),(.019,.047),(.027,.049),(.228,.049),(.238,.046),(.245,.037)],'orange')
 turned('Rubber foot',[(0,.043),(.004,.05),(.018,.05),(.023,.046)],'black')
 turned('Steel neck',[(.237,.037),(.263,.037),(.266,.034)],'iron')
 turned('Rounded steel cup lid',[(.264,.048),(.269,.052),(.298,.052),(.304,.049),(.306,.042)],'iron')
 turned('Cup lower rubber ring',[(.251,.049),(.254,.052),(.262,.052),(.265,.049)],'black')
 # Rounded closed carrying loop, joined to the flask at both ends.
 pts=[(.044,.215,0),(.069,.215,0),(.078,.202,0),(.078,.105,0),(.069,.09,0),(.044,.09,0)]
 curve=bpy.data.curves.new('Tubular handle','CURVE');curve.dimensions='3D';curve.resolution_u=12;curve.bevel_depth=.008;curve.bevel_resolution=4;curve.use_fill_caps=True
 spline=curve.splines.new('BEZIER');spline.bezier_points.add(len(pts)-1)
 for bp,pos in zip(spline.bezier_points,pts):bp.co=v(pos);bp.handle_left_type='AUTO';bp.handle_right_type='AUTO'
 obj=bpy.data.objects.new('Carrying loop',curve);COL.objects.link(obj);curve.materials.append(M['black']);bpy.context.view_layer.objects.active=obj;obj.select_set(True);bpy.ops.object.convert(target='MESH')

def lever_pedestal():
 cube('Floor mounting flange',(0,.022,0),(.25,.044,.47),'iron',.012)
 cube('Closed tapered console body',(0,.265,0),(.215,.50,.42),'blue',.035)
 cube('Rubber gaiter',(0,.527,0),(.13,.034,.22),'black',.012)
 cube('Lever slot',(0,.546,0),(.045,.006,.19),'black',.002)
 for x in [-.092,.092]:
  for z in [-.18,.18]:cyl('Base fixing',(x,.049,z),.012,.012,'iron',vertices=16)
 for z in [-.14,-.07,0,.07,.14]:cube('Travel index',(.06,.515,z),(.018,.003,.008),'iron',.001)

def trolley():
 # Origin is the moving hoist axis, .15m beneath the beam centre.
 cube('Hoist motor casing',(0,-.075,0),(.29,.13,.29),'blue',.035)
 for side in [-1,1]:
  cube('Roller cheek',(0,.078,side*.152),(.29,.24,.035),'orange',.012)
  for x in [-.093,.093]:
   cyl('Flanged steel roller',(x,.1325,side*.10),.055,.055,'iron',axis='Z',vertices=32)
   cyl('Roller axle',(x,.1325,side*.145),.014,.075,'iron',axis='Z',vertices=24)
   cyl('Roller axle cap',(x,.1325,side*.177),.021,.014,'black',axis='Z',vertices=24)
 cyl('Cable drum',(0,-.09,0),.06,.20,'black',axis='X',vertices=32)
 cube('Cable guide',(0,-.148,0),(.085,.035,.085),'iron',.01)

def magnet_head():
 turned('Magnet steel contact plate',[(-.06,.12),(-.055,.145),(-.027,.145),(-.02,.135)],'iron')
 turned('Magnet enamel housing',[(-.025,.133),(.025,.133),(.045,.107),(.05,.075)],'orange')
 turned('Cable socket',[(.045,.026),(.08,.026)],'black',32)
 for x in [-.075,.075]:
  for z in [-.075,.075]:cyl('Housing bolt',(x,.039,z),.011,.014,'iron',vertices=12)

def crane():
 for side in [-1,1]:
  cube('Rear telescopic mast',(side*1.15,1.9,3.18),(.15,2.9,.15),'blue')
  cube('Mast lower sleeve',(side*1.15,1.05,3.18),(.20,1.2,.20),'iron')
  cube('Cantilever arm',(side*1.15,3.35,2.74),(.18,.18,1.05),'blue')
  cube('Outrigger beam',(side*1.55,.38,3.18),(1.0,.16,.18),'blue')
  cyl('Outrigger foot',(side*1.95,.10,3.18),.22,.18,'iron')
  cyl('Outrigger jack',(side*1.95,.26,3.18),.055,.28,'iron')
 cube('I-beam web',(0,3.4,2.3),(8.8,.20,.04),'blue',.004)
 cube('I-beam upper flange',(0,3.49,2.3),(8.8,.035,.23),'blue',.005)
 cube('I-beam running flange',(0,3.31,2.3),(8.8,.035,.23),'iron',.005)
 for side in [-1,1]:cube('Beam end cap',(side*4.35,3.4,2.3),(.12,.28,.28),'orange')
 cube('Trolley running rail',(0,3.29,2.3),(8.6,.035,.09),'iron',.005)
assets=[('DepotOffice',office),('Store',store),('Pallet',pallet),('Cargo',cargo),('CabinShell',cabin),('RockA',lambda:rock(31)),('RockB',lambda:rock(61)),('RockC',lambda:rock(91)),('Spruce',spruce),('FuelDrum',drum),('LogStack',logstack),('CraneFrame',crane),('LooseLog',loose_log),('Stump',stump),('WallLamp',wall_lamp),('Trailer',trailer),('Thermos',thermos),('LeverPedestal',lever_pedestal),('CraneTrolley',trolley),('MagnetHead',magnet_head)]
for index,(name,build) in enumerate(assets):
 if '--cabin-only' in sys.argv and name!='CabinShell':continue
 COL=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(COL);build()
 for obj in COL.objects:
  if obj.type=='MESH':
   bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(obj.data);bm.free()
 bpy.ops.object.select_all(action='DESELECT')
 for obj in COL.objects:obj.select_set(True)
 bpy.context.view_layer.objects.active=list(COL.objects)[0]
 bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE')
 if '--cabin-only' in sys.argv:
  print('Exported cabin at vehicle origin');break
 # Lay out editable originals in an inspection gallery after exporting each origin-centred model.
 offset=Vector(((index%4)*13,(index//4)*14,0))
 for obj in COL.objects:obj.location+=offset

if '--cabin-only' in sys.argv:sys.exit(0)
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=20
scene.world.color=(.12,.15,.20)
COL=bpy.data.collections.new('Inspection setup');scene.collection.children.link(COL)
cube('Display ground',(19,-.15,-13),(65,.2,60),'black',0)
def area(name,pos,energy,size,color):
 data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.shape='DISK';data.size=size;data.color=color;o=bpy.data.objects.new(name,data);COL.objects.link(o);o.location=pos;o.rotation_euler=(Vector((18,13,0))-o.location).to_track_quat('-Z','Y').to_euler()
area('Warm key',(-10,-5,30),6500,18,(1,.75,.49));area('Cold fill',(30,20,32),9000,22,(.56,.75,1))
camdata=bpy.data.cameras.new('Inspection camera');cam=bpy.data.objects.new('Inspection camera',camdata);COL.objects.link(cam);cam.location=(48,-35,37);target=Vector((17,11,1));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();camdata.type='ORTHO';camdata.ortho_scale=58;scene.camera=cam
scene.render.resolution_x=1600;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
# Keep a neutral, fully illuminated inspection file, independent of game night lighting.
for screen in bpy.data.screens:
 for area_ui in screen.areas:
  if area_ui.type=='VIEW_3D':
   area_ui.spaces.active.shading.type='MATERIAL';area_ui.spaces.active.region_3d.view_distance=30;area_ui.spaces.active.region_3d.view_location=(9,7,2)
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'Boris_Workshop.blend'))
scene.render.filepath=str(SRC/'model-gallery.png');bpy.ops.render.render(write_still=True)
print('BORIS ASSET EXPORT COMPLETE')
