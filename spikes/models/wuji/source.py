import json,struct,glob
b=open(glob.glob('../../../data/raw/models/war3mapImported/hero_minhgiaothanh*.glb')[0],'rb').read()
n=struct.unpack_from('<I',b,12)[0];g=json.loads(b[20:20+n]);blob=bytearray(b[28+n:])
ps=g['meshes'][0]['primitives']
def data(p,key,fmt):
 a=g['accessors'][ps[p]['attributes'][key]];v=g['bufferViews'][a['bufferView']];o=v.get('byteOffset',0)+a.get('byteOffset',0)
 return [struct.unpack_from('<'+fmt,blob,o+j*v.get('byteStride',struct.calcsize('<'+fmt))) for j in range(a['count'])]
