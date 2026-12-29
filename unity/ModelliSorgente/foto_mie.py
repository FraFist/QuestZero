import bpy, math
from mathutils import Vector
def scena(suolo=(.30, .30, .30)):
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.samples = 24; s.cycles.use_denoising = True; s.view_settings.view_transform = "AgX"; w = bpy.data.worlds.new("cielo"); s.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (.62, .74, .92, 1); b.inputs[1].default_value = .9
    l = bpy.data.lights.new("sole", "SUN"); l.energy = 3.2; l.angle = .03; o = bpy.data.objects.new("sole", l); bpy.context.collection.objects.link(o); o.rotation_euler = (math.radians(48), math.radians(12), math.radians(200))
    bpy.ops.mesh.primitive_plane_add(size=200); m = bpy.data.materials.new("suolo"); m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*suolo, 1); m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .9; bpy.context.object.data.materials.append(m)
def foto(f, da, verso, ang, dim, camp=24):
    s = bpy.context.scene; c = bpy.data.cameras.new("c"); c.angle = math.radians(ang); o = bpy.data.objects.new("c", c); bpy.context.collection.objects.link(o); o.location = da; o.rotation_euler = (Vector(verso) - Vector(da)).to_track_quat("-Z", "Y").to_euler(); s.camera = o; s.render.resolution_x, s.render.resolution_y = dim; s.cycles.samples = camp; s.render.filepath = f; bpy.ops.render.render(write_still=True)
def camion(p):
    scena(); foto(p + "_foto1.png", (6.8, 9.6, 2.2), (0, .1, 1.45), 40, (1200, 720)); foto(p + "_foto2.png", (-6.4, -9.8, 3.4), (0, -.1, 1.4), 40, (1200, 720))
def cielo(pan=None):
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.use_denoising = True; s.view_settings.view_transform = "AgX"; w = bpy.data.worlds.new("cielo"); s.world = w; w.use_nodes = True; nt = w.node_tree; b = nt.nodes["Background"]
    if pan: t = nt.nodes.new("ShaderNodeTexEnvironment"); t.image = bpy.data.images.load(pan); nt.links.new(t.outputs[0], b.inputs[0]); b.inputs[1].default_value = 1.0
    else: b.inputs[0].default_value = (.55, .70, .92, 1); b.inputs[1].default_value = .9
    l = bpy.data.lights.new("sole", "SUN"); l.energy = 3.4; l.angle = .02; o = bpy.data.objects.new("sole", l); bpy.context.collection.objects.link(o); o.rotation_euler = (math.radians(46), 0, math.radians(125))
VISTE = dict(raccolta=((-1.5, 1.2, 1.65), (-9.5, 7.6, 1.3), 75), nordest=((41, 9, 1.7), (20, 0, 2.8), 75), sud=((16, -42, 1.7), (27, -34, 2.6), 78), cancello=((30, 7.4, 1.65), (44, 5.5, 1.5), 72), alto=((-24, 30, 26), (15, -14, 0), 52), ovest=((-6, 3, 1.65), (-1, -25, 2.5), 78))
def esterno(p, argv):
    import os
    pan = "/home/user/lav/out/Esterno/Cielo_Panorama.png"; cielo(pan if os.path.exists(pan) else None); v = [x for x in argv if x in VISTE] or list(VISTE)
    for k in v: foto(f"{p}_foto_{k}.png", *VISTE[k], (1100, 660), 14)
