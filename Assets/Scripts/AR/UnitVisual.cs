using UnityEngine;
using static UnityEngine.Mathf;

public class UnitVisual : MonoBehaviour
{
    public Transform body;
    public int Kind {get; private set;}
    public Vector3 Heading => transform.localRotation * Vector3.back;
    const float Cell=ARBoard.CellSize;
    Transform rig,head,left,right,legL,legR;
    SpellBeat beat;
    Vector3 destination,from;
    Quaternion initial,travel,look;
    float born,moveAt=-10,walkDuration,turnAt=-10,castAt=-10,hurtAt=-10,deathAt=999999,phaseAt=999999;
    bool healed,turning;
    public void Init(UnitData data)
    {
        Kind=data.kind;
        // The source mesh faces -Z. Keep this convention for both walking and combat.
        travel=look=initial=Quaternion.LookRotation(data.enemy?Vector3.forward:Vector3.back);
        transform.localRotation=look;
        destination=from=transform.localPosition;
        rig=BellArt.Make("Mini"+Kind,transform,Cell*(Kind==8?.496f:.425f));
        head=rig.Find("Head");body=rig.Find("Torso");
        left=rig.Find("Arm-1");right=rig.Find("Arm1");
        legL=rig.Find("Leg-1");legR=rig.Find("Leg1");
        born=Time.time;
    }

    public float WalkTo(Vector3 goal)
    {
        float now=Time.time;
        if((destination-goal).sqrMagnitude<.0000001f)
            return Max(0,moveAt+walkDuration-now);
        from=transform.localPosition;
        destination=goal;
        Vector3 delta=goal-from;delta.y=0;
        if(delta.sqrMagnitude<.0000001f)return 0;
        initial=transform.localRotation;
        travel=look=Quaternion.LookRotation(-delta);
        turning=false;
        moveAt=now+.145f;
        walkDuration=.14f+delta.magnitude/Cell*.118f;
        return .145f+walkDuration;
    }

    public void Perform(Vector3 aim,SpellBeat action,float wait)
    {
        beat=action;
        castAt=Time.time+wait;
        turnAt=castAt;
        Vector3 dir=aim-destination;dir.y=0;
        if(dir.sqrMagnitude<.000001f || beat.trap)return;
        if(wait<=0)travel=transform.localRotation;
        look=Quaternion.LookRotation(-dir);
        turning=true;
    }
    public void PhaseTwo(float wait)
    {
        if(phaseAt>999990)phaseAt=Time.time+wait;
    }
    public void Hit(int amount,float wait)
    {
        healed=amount>0;
        hurtAt=Time.time+wait;
    }
    public void Die(float wait)
    {
        deathAt=Time.time+wait;
        Destroy(gameObject,wait+.59f);
    }

    void Update()
    {
        if(!rig)return;
        float now=Time.time;
        float walk=walkDuration>0?Clamp01((now-moveAt)/walkDuration):1;
        float step=Sin(walk*PI*Max(2,Round(walkDuration*7)*2))*Sin(walk*PI);
        transform.localPosition=Vector3.Lerp(from,destination,SmoothStep(0,1,walk));
        transform.localRotation=turning && now>=turnAt
            ? Quaternion.Slerp(travel,look,SmoothStep(0,1,(now-turnAt)/.155f))
            : Quaternion.Slerp(initial,travel,SmoothStep(0,1,1+(now-moveAt)/.145f));

        float t=now-castAt;
        bool playing=t>=0 && t<beat.end && !beat.trap;
        float prepare=0,drive=0,boost=0,shadow=0;
        if(playing){
            prepare=SmoothStep(0,1,t/beat.release)*(1-SmoothStep(0,1,(t-beat.release)/.16f));
            float peak=beat.Ranged?beat.release+.09f:beat.impact;
            drive=SmoothStep(0,1,(t-beat.release+.04f)/(peak-beat.release+.04f))
                 *(1-SmoothStep(0,1,(t-peak)/.34f));
            if(beat.Volley)drive+=.62f*Sin(PI*Clamp01((t-peak-.115f)/.22f));
            boost=beat.skill?Sin(PI*t/beat.end):0;
            if(Kind==2)shadow=boost*drive;
        }
        float recoil=Sin(PI*Clamp01((now-hurtAt)/.38f));
        float fade=SmoothStep(0,1,(now-deathAt)/.56f);
        float breath=Sin(now*2.6f+Kind*1.72f);
        float grow=SmoothStep(0,1,(now-born)/.29f);
        float rage=SmoothStep(0,1,(now-phaseAt)/.49f);
        float size=Cell*(Kind==8?.496f:.425f)*(1+.18f*rage)*grow*(1-fade*fade);
        rig.localScale=Vector3.one*size;
        // Feet remain rooted to the plinth during casting.
        float lift=Abs(step)*.04f+recoil*.051f+boost*(beat.heal?.086f:Kind==1?.047f:0);
        rig.localPosition=Cell*new Vector3(shadow*.22f,lift,beat.Ranged?0:-.19f*drive-.16f*shadow);
        rig.localRotation=Quaternion.Euler(0,0,fade*78);
        float twist=(beat.Ranged?8:28)*prepare-(beat.Ranged?12:34)*drive;
        body.localRotation=Quaternion.Euler(8*prepare-11*drive+(healed?-7:19)*recoil,twist,shadow*15);
        head.localRotation=Quaternion.Euler(3*breath+13*recoil+prepare*9-drive*9,twist*.42f,shadow*8);
        float wind=beat.heal?-12:beat.Ranged?8:67;
        float follow=beat.Ranged?-32:-79;
        left.localRotation=Quaternion.Euler(-21*step+breath*3+wind*prepare+follow*drive,twist*.5f,-17*boost);
        right.localRotation=Quaternion.Euler(21*step+(beat.heal?54:15)*prepare+
            (Kind==4?47:Kind==2?-51:19)*drive,twist*.44f,19*boost);
        legL.localRotation=Quaternion.Euler(step*34,0,0);
        legR.localRotation=Quaternion.Euler(-step*34,0,0);
    }
}
