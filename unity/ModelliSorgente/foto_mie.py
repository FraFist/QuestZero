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
