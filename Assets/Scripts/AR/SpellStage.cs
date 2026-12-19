using UnityEngine;
using UnityEngine.Rendering;

// Each effect lives in local board space. Only billboards depend on the viewer.
public sealed class SpellStage : MonoBehaviour
{
    Mesh mesh;
    MeshRenderer output;
    Material ink;
    Camera viewer;
    AudioSource sound;
    readonly AudioClip[] clips=new AudioClip[6];
    readonly SpellGeometry shapes=new SpellGeometry();
    SpellBeat beat;
    float start;
    bool running,charged,hit,hitAgain;

    public void Init(Camera cameraForAR,AudioSource audioSource)
    {
        transform.localScale=Vector3.one*ARBoard.CellSize;
        viewer=cameraForAR;sound=audioSource;
        mesh=new Mesh{name="Arcana"};
        mesh.MarkDynamic();
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        output=gameObject.AddComponent<MeshRenderer>();
        ink=new Material(Resources.Load<Shader>("Bell/Arcana"));
        output.sharedMaterial=ink;
        output.receiveShadows=false;output.shadowCastingMode=ShadowCastingMode.Off;
        output.enabled=false;
        for(int i=0;i<clips.Length;i++)clips[i]=Resources.Load<AudioClip>("Bell/Spell"+i);
    }
    public void Cast(SpellBeat data,Vector3 from,Vector3 to,Vector3 heading,float delay)
    {
        shapes.StartCast(data,from/ARBoard.CellSize,to/ARBoard.CellSize,heading);
        beat=data;start=Time.time+delay;
        charged=hit=hitAgain=false;
        running=true;
    }
    public void Secondary(Vector3 p,bool heal)=>shapes.Secondary(p/ARBoard.CellSize,heal);
    public void ResetStage()
    {
        running=false;
        if(output)output.enabled=false;
    }
    void Play(int id,float gain)
    {
        if(clips[id])sound.PlayOneShot(clips[id],gain);
    }
    void LateUpdate()
    {
        if(!running)return;
        float age=Time.time-start;
        if(age>beat.end){ResetStage();return;}
        if(age<0){output.enabled=false;return;}
        if(!charged){
            charged=true;
            if(beat.heal)Play(3,.88f);
            else if(beat.bell)Play(5,.92f);
            else if(beat.Ranged && beat.kind!=4)Play(1,.58f);
        }
        if(!hit && age>=beat.release-.065f){
            hit=true;
            if(beat.Wave)Play(2,.91f);
            else if(!beat.heal&&!beat.bell&&!beat.trap)Play(0,.71f);
        }
        if(!hitAgain && age>=beat.Contact){
            hitAgain=true;
            if(beat.heal)Play(3,.35f);
            else if(beat.hits!=0)Play(beat.kind==5 && beat.skill?5:4,.64f);
        }
        shapes.Frame(age,transform.InverseTransformDirection(viewer.transform.right),
                         transform.InverseTransformDirection(viewer.transform.up));
        output.enabled=shapes.vertices.Count>0;
        if(!output.enabled)return;
        mesh.Clear();
        mesh.SetVertices(shapes.vertices);
        mesh.SetUVs(0,shapes.uv);
        mesh.SetColors(shapes.colors);
        mesh.SetTriangles(shapes.triangles,0,false);
        mesh.bounds=new Bounds(Vector3.up,Vector3.one*24);
    }
    void OnDestroy()
    {
        if(ink)Destroy(ink);
        if(mesh)Destroy(mesh);
    }
}
