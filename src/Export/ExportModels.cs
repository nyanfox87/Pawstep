using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Web.Script.Serialization;

namespace Pawstep {
// glTF 2.0 binary with part-local origins. It uses the live character's
// actual surfaces. One model unit is a centimetre. Positive Z is the front.
internal class ExportModels {
    readonly List<object> views=new List<object>(),accessors=new List<object>(),nodes=new List<object>(),
        meshes=new List<object>(),materials=new List<object>(),samplers=new List<object>(),channels=new List<object>();
    readonly Dictionary<int,int> palette=new Dictionary<int,int>();
    readonly Dictionary<string,Dictionary<int,List<V>>> groups=new Dictionary<string,Dictionary<int,List<V>>>();
    readonly MemoryStream bin=new MemoryStream();
    readonly BinaryWriter writer;
    ExportModels(){writer=new BinaryWriter(bin);}
    static float[] Cm(V v){return new float[]{(float)(v.x*.01),(float)(v.y*.01),(float)(v.z*.01)};}
    static float Linear(int value) {
        double x=(value&255)/255.0;
        return (float)(x<=.04045?x/12.92:Math.Pow((x+.055)/1.055,2.4));
    }
    void Add(string part,int rgb,V a,V b,V c) {
        if(!groups.ContainsKey(part))groups.Add(part,new Dictionary<int,List<V>>());
        var pieces=groups[part];
        if(!pieces.ContainsKey(rgb))pieces.Add(rgb,new List<V>());
        var data=pieces[rgb];
        data.Add(a);data.Add(b);data.Add(c);
    }
    int Material(int rgb) {
        if(palette.ContainsKey(rgb))return palette[rgb];
        int id=materials.Count;
        materials.Add(new { name=modelKey+" "+rgb.ToString("X6"),pbrMetallicRoughness=new {
            baseColorFactor=new float[]{Linear(rgb>>16),Linear(rgb>>8),Linear(rgb),1},
            metallicFactor=0,roughnessFactor=.91}});
        palette[rgb]=id;return id;
    }
    int Data(List<float> xyz,string type,int dim,bool bounds,bool vertex) {
        int start=(int)bin.Position;
        float[] min=new float[dim],max=new float[dim];
        for(int i=0;i<xyz.Count;i++){
            float v=xyz[i];int axis=i%dim;
            if(i<dim||min[axis]>v)min[axis]=v;
            if(i<dim||max[axis]<v)max[axis]=v;
            writer.Write(v);
        }
        if(vertex)views.Add(new{buffer=0,byteOffset=start,byteLength=xyz.Count*4,target=34962});
        else views.Add(new{buffer=0,byteOffset=start,byteLength=xyz.Count*4});
        if(bounds)accessors.Add(new{bufferView=views.Count-1,componentType=5126,count=xyz.Count/dim,type=type,min=min,max=max});
        else accessors.Add(new{bufferView=views.Count-1,componentType=5126,count=xyz.Count/dim,type=type});
        return accessors.Count-1;
    }
    object Primitive(int color,List<V> points,V origin) {
        var vertices=new List<float>();var normals=new List<float>();
        for(int i=0;i<points.Count;i+=3){
            V u=points[i+1]-points[i],v=points[i+2]-points[i];
            V w=new V(u.y*v.z-u.z*v.y,u.z*v.x-u.x*v.z,u.x*v.y-u.y*v.x);
            if(w.Dot(w)<1e-14)continue;
            w=w*(1/Math.Sqrt(w.Dot(w)));
            for(int k=0;k<3;k++) {
                vertices.AddRange(Cm(points[i+k]-origin));
                normals.Add((float)w.x);normals.Add((float)w.y);normals.Add((float)w.z);
            }
        }
        return new{attributes=new{POSITION=Data(vertices,"VEC3",3,true,true),NORMAL=Data(normals,"VEC3",3,false,true)},material=Material(color)};
    }
    int timeline;
    void Sway(int node,V axis,double angle,int cycles,double phase) {
        var keys=new List<float>();
        for(int i=0;i<=72;i++){
            double u=2*Math.PI*i/72;
            double half=angle*.5*(Math.Sin(u*cycles+phase)-Math.Sin(phase));
            V xyz=axis.Unit()*Math.Sin(half);
            keys.Add((float)xyz.x);keys.Add((float)xyz.y);keys.Add((float)xyz.z);keys.Add((float)Math.Cos(half));
        }
        samplers.Add(new{input=timeline,output=Data(keys,"VEC4",4,false,false),interpolation="LINEAR"});
        channels.Add(new{sampler=samplers.Count-1,target=new{node=node,path="rotation"}});
    }
    string modelKey;
    void Write(int index, string path) {
        var model=Catalog.All[index];
        modelKey=model.Key;
        new Sculpt().ExportModel(index, Add);
        var time=new List<float>();
        for(int i=0;i<=72;i++)time.Add(i/24f);
        timeline=Data(time,"SCALAR",1,true,false);
        var roots=new List<int>();var head=new List<int>();
        V neck=model.Biped?new V(0,41.7,0):new V(0,34,12);
        nodes.Add(null);roots.Add(0);Sway(0,new V(0,0,1),.035,1,0);
        foreach(var entry in groups){
            string name=entry.Key;
            int id=nodes.Count;
            bool skull=name.StartsWith("Hair")||name.StartsWith("Ear")||name=="Face";
            int side=name.EndsWith(" L")?-1:1;
            V pivot=skull?neck:new V(0,18,0);
            if(name=="Tail"){pivot=model.Biped?new V(0,19.7,-8):new V(0,24,-23); Sway(id,new V(0,1,.59),.19,1,0);}
            if(name.StartsWith("Ear")){
                pivot=model.Biped?new V(side*16.87,79.3,-1.95):new V(side*15,63,15);
                Sway(id,new V(0,0,1),side*.045,2,side*.2);
            }
            if(name.StartsWith("Sleeve")){
                pivot=new V(side*10.85,37.7,0);
                Sway(id,new V(1,0,0),.054*side,1,0);
            }
            if(name.StartsWith("Leg"))pivot=new V(side*5.5,17.6,0);
            var primitives=new List<object>();
            foreach(var item in entry.Value)primitives.Add(Primitive(item.Key,item.Value,pivot));
            meshes.Add(new{name=name,primitives=primitives});
            nodes.Add(new{name=name,mesh=meshes.Count-1,translation=Cm(skull?pivot-neck:pivot)});
            if(skull)head.Add(id);else roots.Add(id);
        }
        nodes[0]=new{name="Head",translation=Cm(neck),children=head};
        var doc=new {
            asset=new {version="2.0",generator="Pawstep 1.0.0"},
            scenes=new[]{new{name=modelKey,nodes=roots}},scene=0,
            nodes=nodes,meshes=meshes,materials=materials,buffers=new[]{new{byteLength=bin.Length}},
            bufferViews=views,accessors=accessors,
            animations=new[]{new{name="Idle",samplers=samplers,channels=channels}}
        };
        byte[] json=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(doc));
        int words=(json.Length+3)&~3;
        using(var output=new BinaryWriter(File.Create(path))) {
            output.Write(0x46546c67);output.Write(2);output.Write(28+words+(int)bin.Length);
            output.Write(words);output.Write(0x4e4f534a);output.Write(json);
            for(int i=json.Length;i<words;i++)output.Write((byte)32);
            output.Write((int)bin.Length);output.Write(0x004e4942);output.Write(bin.ToArray());
        }
        Console.WriteLine(modelKey+".glb: "+meshes.Count+" meshes, "+materials.Count+" colors and "+channels.Count+" animation channels.");
    }
    public static void Main() {
        Directory.CreateDirectory("Models");
        for(int i=0;i<Catalog.All.Length;i++) {
            new ExportModels().Write(i,Path.Combine("Models",Catalog.All[i].Key+".glb"));
        }
    }
}
}
