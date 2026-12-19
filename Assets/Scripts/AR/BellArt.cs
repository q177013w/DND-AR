using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class BellArt
{
    class Piece
    {
        public string name;
        public Vector3 pivot;
        public Mesh mesh;
    }
    static readonly Dictionary<string,List<Piece>> cache = new();
    static Material paint;
    static Vector3 Point(BinaryReader b) => new Vector3(b.ReadSingle(), b.ReadSingle(), -b.ReadSingle());
    static List<Piece> Read(string key)
    {
        if (cache.TryGetValue(key,out var old) && old[0].mesh) return old;
        var asset=Resources.Load<TextAsset>("Bell/"+key);
        using var b=new BinaryReader(new MemoryStream(asset.bytes));
        var pieces=new List<Piece>();
        int parts=b.ReadInt32();
        for(int p=0;p<parts;p++){
            var item=new Piece{name=b.ReadString(),pivot=Point(b)};
            var verts=new List<Vector3>();
            var indices=new List<int>();
            var colors=new List<Color32>();
            int count=b.ReadInt32();
            for(int j=0;j<count;j++){
                Color c=new Color32(b.ReadByte(),b.ReadByte(),b.ReadByte(),255);
                if(QualitySettings.activeColorSpace==ColorSpace.Linear)c=c.linear;
                c.a=(c.r>.93f && c.g<.17f || c.g>.94f && c.r<.5f) ? .85f : 0f;
                int length=b.ReadByte(),start=verts.Count;
                for(int v=0;v<length;v++){
                    verts.Add(Point(b)-item.pivot);colors.Add(c);
                    if(v<2)continue;
                    indices.Add(start);indices.Add(start+v);indices.Add(start+v-1);
                }
            }
            var m=new Mesh{name=key+" "+item.name};
            if(verts.Count>65534)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts);m.SetColors(colors);m.SetTriangles(indices,0);
            m.RecalculateNormals();m.UploadMeshData(true);
            item.mesh=m;pieces.Add(item);
        }
        cache[key]=pieces;
        return pieces;
    }
    public static Transform Make(string key,Transform parent,float size)
    {
        if(!paint)paint=new Material(Resources.Load<Shader>("Bell/Enamel"));
        var model=new GameObject(key).transform;
        model.SetParent(parent,false);model.localScale=Vector3.one*size;
        foreach(var part in Read(key)){
            var go=new GameObject(part.name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(model,false);go.transform.localPosition=part.pivot;
            go.GetComponent<MeshFilter>().sharedMesh=part.mesh;
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=paint;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
        }
        return model;
    }
}
