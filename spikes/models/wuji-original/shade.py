import struct
raw=open('tone.bin','rb').read()
def tone(x,z):
 a=abs(x)
 px=round(284-26.6*a-10*g(a,2)*g(z-168,3)+12*g(z-163,1.7))
 py=round(240+(167.64-z)*(25.9 if z<167.64 else 28.6)-2.2*a)
 k=3*(max(0,min(py,559))*480+max(0,min(479,px)))
 return tuple((v/255)**2.2*gain for v,gain in zip(raw[k:k+3],(1.03,.81,.64)))
def texture(m,scale,strength,distance):
 tree=m.node_tree;nodes=tree.nodes
 noise=nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=scale;noise.inputs['Detail'].default_value=3.25;noise.location=(-660,-240)
 bump=nodes.new('ShaderNodeBump');bump.location=(-270,-260);bump.inputs['Strength'].default_value=strength;bump.inputs['Distance'].default_value=distance
 coord=nodes.new('ShaderNodeTexCoord');coord.location=(-900,-220)
 tree.links.new(coord.outputs['Object'],noise.inputs['Vector'])
 tree.links.new(noise.outputs['Fac'],bump.inputs['Height']);tree.links.new(bump.outputs['Normal'],nodes['Principled BSDF'].inputs['Normal'])
texture(mats['Skin'],910,.27,.00046)
texture(mats['Silk'],620,.46,.00093)
texture(mats['Leather'],360,.41,.00082)
