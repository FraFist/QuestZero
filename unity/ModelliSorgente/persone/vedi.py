"""Anteprime veloci con Cycles."""
import bpy, math, numpy as np
from mathutils import Vector
def nuova():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene; s.render.engine="CYCLES"; s.cycles.device="CPU"; s.cycles.samples=24; s.cycles.use_denoising=True
    s.view_settings.view_transform="AgX"
    w=bpy.data.worlds.new("w"); s.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.75,.8,.9,1); w.node_tree.nodes["Background"].inputs[1].default_value=.7
    for loc,e,sz in (((2.5,-4,4),260,2),((-3.5,-2,2.5),90,2),((1,4,3.5),160,2)):
        l=bpy.data.lights.new("l","AREA"); l.energy=e; l.size=sz; o=bpy.data.objects.new("l",l); bpy.context.collection.objects.link(o); o.location=loc; o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat("-Z","Y").to_euler()
def mesh(nome,pos,facce,uv=None,mat=None,liscio=True):
    me=bpy.data.meshes.new(nome); me.from_pydata([tuple(p) for p in pos],[],facce)
    if uv is not None:
        l=me.uv_layers.new(name="UV"); l.data.foreach_set("uv",np.asarray(uv,"f").ravel())
    for p in me.polygons: p.use_smooth=liscio
    o=bpy.data.objects.new(nome,me); bpy.context.collection.objects.link(o)
    if mat: me.materials.append(mat)
    return o
def materiale(nome,img=None,colore=(.6,.6,.6,1),nor=None,alfa=False,ruv=.7,masch=None,emis=False):
    m=bpy.data.materials.new(nome); m.use_nodes=True; nt=m.node_tree; p=nt.nodes["Principled BSDF"]; p.inputs["Base Color"].default_value=colore; p.inputs["Roughness"].default_value=ruv
    def t(f,cs):
        n=nt.nodes.new("ShaderNodeTexImage"); n.image=bpy.data.images.load(f,check_existing=False); n.image.colorspace_settings.name=cs; n.image.alpha_mode="CHANNEL_PACKED"; return n
    if img:
        n=t(img,"sRGB"); nt.links.new(n.outputs[0],p.inputs["Base Color"])
        if alfa: nt.links.new(n.outputs[1],p.inputs["Alpha"])
    if nor:
        n=t(nor,"Non-Color"); q=nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(n.outputs[0],q.inputs["Color"]); nt.links.new(q.outputs[0],p.inputs["Normal"])
    if masch:
        n=t(masch,"Non-Color"); s=nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(n.outputs[0],s.inputs[0]); nt.links.new(s.outputs[0],p.inputs["Metallic"])
        i=nt.nodes.new("ShaderNodeMath"); i.operation="SUBTRACT"; i.inputs[0].default_value=1; nt.links.new(n.outputs[1],i.inputs[1]); nt.links.new(i.outputs[0],p.inputs["Roughness"])
    return m
def foto(file,da,verso,ang=30,dim=(700,1000),camp=24):
    s=bpy.context.scene; c=bpy.data.cameras.new("c"); c.angle=math.radians(ang); o=bpy.data.objects.new("c",c); bpy.context.collection.objects.link(o)
    o.location=da; o.rotation_euler=(Vector(verso)-Vector(da)).to_track_quat("-Z","Y").to_euler(); s.camera=o
    s.render.resolution_x,s.render.resolution_y=dim; s.cycles.samples=camp; s.render.filepath=file; bpy.ops.render.render(write_still=True)
