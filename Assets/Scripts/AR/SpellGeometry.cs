using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Geometry is built in board cells. One dynamic mesh, one transparent pass per action.
public sealed class SpellGeometry
{
    public readonly List<Vector3> vertices=new List<Vector3>(12288);
    public readonly List<Vector3> uv=new List<Vector3>(12288);
    public readonly List<Color> colors=new List<Color>(12288);
    public readonly List<int> triangles=new List<int>(18432);
    readonly Vector3[] extra=new Vector3[8];
    readonly bool[] restored=new bool[8];
    int count;

    static readonly Vector3 Y=Vector3.up;
    static readonly Color White=new Color(1,.96f,.79f), Azure=new Color(.07f,.55f,1),
        Teal=new Color(.018f,1,.48f), Mint=new Color(.43f,1,.68f),
        Flame=new Color(1,.12f,.005f), Sun=new Color(1,.62f,.11f),
        Amethyst=new Color(.55f,.09f,1), Rose=new Color(1,.09f,.47f),
        Blood=new Color(.95f,.032f,.024f);
    const float Tau=2*PI;
    Vector3 origin,target,forward,side,camRight,camUp,view;
    SpellBeat beat;
    float now,after;
    static float Noise(int i)
    {
        uint h=unchecked((uint)(i+157)*2654435761u);
        h=unchecked((h^(h>>15))*2246822519u);
        return (h&65535)/65535f;
    }
    static Vector3 Rad(float a)=>new Vector3(Cos(a),0,Sin(a));
    static float Ramp(float t,float start,float length)=>Clamp01((t-start)/length);
    static float Out(float t)=>1-(1-Clamp01(t))*(1-Clamp01(t));
    static float Fade(float t,float len)=>t<0?0:1-Clamp01(t/len);
    static float Bell(float t)=>Sin(PI*Clamp01(t));
    public void StartCast(SpellBeat spec,Vector3 from,Vector3 to,Vector3 direction)
    {
        beat=spec;origin=from;target=to;count=0;
        forward=(target-origin).normalized;
        if(forward.sqrMagnitude<.1f)forward=direction;
        side=Vector3.Cross(Y,forward).normalized;
    }
    public void Secondary(Vector3 point,bool positive)
    {
        if(count==extra.Length)return;
        extra[count]=point;restored[count++]=positive;
    }
    void V(Vector3 p,float x,float y,float kind,Color col,float alpha)
    {
        vertices.Add(p);
        uv.Add(new Vector3(x,y,kind));
        col.a=alpha;
        colors.Add(col);
    }
    void Quad()
    {
        int i=vertices.Count-4;
        triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
        triangles.Add(i+2);triangles.Add(i+3);triangles.Add(i);
    }
    void Glow(Vector3 p,float r,Color col,float strength,float aspect=1)
    {
        if(strength<.002f||r<.001f)return;
        var u=camRight*r;var v=camUp*r*aspect;
        V(p-u-v,-1,-1,0,col,strength);V(p+u-v,1,-1,0,col,strength);
        V(p+u+v,1,1,0,col,strength);V(p-u+v,-1,1,0,col,strength);
        Quad();
    }
    void Line(Vector3 a,Vector3 b,float w,Color col,float glow,float tip=1)
    {
        if(w<=0||glow<.002f)return;
        var n=Vector3.Cross(b-a,view);
        float len=n.magnitude;
        if(len<.00001f)return;
        n*=w/len;
        V(a-n,-1,0,1,col,glow);V(a+n,1,0,1,col,glow);
        V(b+n*tip,1,1,1,col,glow);V(b-n*tip,-1,1,1,col,glow);
        Quad();
    }
    void Beam(Vector3 a,Vector3 b,float w,Color c,float fade)
    {
        Line(a,b,w*3.4f,c,fade*.33f);
        Line(a,b,w,c,fade*1.24f);
        Line(a,b,w*.36f,White,fade*.95f);
    }
    void Ring(Vector3 center,float radius,float w,Color color,float alpha,
              int n=48,float start=0,float arc=Tau)
    {
        if(alpha<.005f||radius<.001f)return;
        Vector3 prev=center+Rad(start)*radius;
        for(int i=1;i<=n;i++){
            Vector3 next=center+Rad(start+arc*i/n)*radius;
            Line(prev,next,w,color,alpha);
            prev=next;
        }
    }
    void Flash(Vector3 p,Color c,float r,float a)
    {
        Glow(p,r,c,.77f*a);
        Glow(p,r*.35f,White,a);
        Glow(p,r*1.55f,c,.62f*a,.055f);
        Glow(p,r*.061f,White,.58f*a,13);
    }
    void Sparks(Vector3 center,Color c,int total,float spread,float age,float life,bool lift=false)
    {
        if(age<0||age>life)return;
        for(int i=0;i<total;i++){
            float seed=Noise(i),h=Noise(i+91);
            float p=(age/life-seed*.18f)/(.51f+.31f*h);
            if(p<=0||p>=1)continue;
            var d=Rad(i*2.399963f)*spread*(.43f+seed*.57f);
            float rise=lift?1.66f*p:3.75f*p*(1-p);
            Vector3 tip=center+d*(lift?.53f:Out(p))+Y*(rise*spread*(.26f+.88f*h));
            Vector3 velocity=lift?Y:(d*(1-p)*2+Y*spread*(1-2*p)*2).normalized;
            float a=1-p*p;
            Line(tip-velocity*(.075f+.175f*h),tip,.008f+seed*.025f,c,a,1.22f);
            Glow(tip,.029f+seed*.048f,i%4==0?White:c,a);
        }
    }
    void Seal(Vector3 p,float radius,float a,Color c,float spin)
    {
        if(a<.003f)return;
        p+=Y*.058f;
        Ring(p,radius,.105f,c,.29f*a);
        Ring(p,radius,.028f,c,1.5f*a);
        Ring(p,radius*.79f,.016f,White,.95f*a);
        Ring(p,radius*.53f,.026f,c,1.08f*a,32);
        for(int k=0;k<2;k++)
            Ring(p,radius*.78f,.024f,c,a*1.32f,3,spin+k*PI);
        for(int i=0;i<24;i++){
            float angle=Tau*i/24-spin*.66f;
            Vector3 u=Rad(angle)*radius,v=Rad(angle+PI/2)*radius;
            Vector3 q=p+u*.892f;
            if(i%3==0){
                Line(q-u*.072f,q+v*.071f,.024f,White,a);
                Line(q+v*.071f,q+u*.072f,.024f,c,a*1.7f);
                Line(q+u*.072f,q-v*.071f,.024f,White,a);
                Line(q-v*.071f,q-u*.072f,.024f,c,a*1.7f);
                Glow(q,.123f,c,.63f*a);
            }else{
                Line(q-u*.057f,q+u*.053f,.021f,c,1.3f*a);
                Line(q+u*.014f,q+v*.043f-u*.03f,.017f,White,a);
            }
        }
    }
    void Cross(Vector3 center,float r,float a)
    {
        if(a<=.01f)return;
        var u=camRight*r;var v=camUp*r;
        var joint=center+v*.20f;
        Glow(joint,r*1.75f,Teal,a*.24f);
        Beam(center-v,center+v,r*.192f,Mint,a);
        Beam(joint-u*.65f,joint+u*.65f,r*.192f,Mint,a);
        Line(center-v-u*.125f,center-v+u*.125f,r*.061f,Mint,a);
        Line(center+v-u*.125f,center+v+u*.125f,r*.061f,Mint,a);
        Glow(joint,r*.47f,White,a);
        Glow(center+v,r*.24f,White,a);
        Glow(center-v,r*.24f,White,a);
    }
    void Blessing()
    {
        float open=Out(now/.46f);
        float a=open*(1-Ramp(after,0,.62f));
        Seal(origin,.89f*open,a,Teal,now*.88f);
        if(now>.14f){
            float appear=Out((now-.14f)/.35f);
            Cross(origin+Y*(1.28f+.47f*appear+.064f*Sin(now*6)),.34f*appear,a);
        }
        for(int i=0;i<19;i++){
            float p=Repeat(now*.73f+Noise(i),1);
            var q=origin+Rad(i*2.4f+now+p)*(.67f-.18f*p)+Y*(.08f+p*1.33f);
            Glow(q,.064f,Teal,Bell(p)*a*1.4f,1.7f);
        }
        var from=origin+Y*1.83f;
        float fly=Ramp(now,beat.release,beat.impact-beat.release);
        if(fly>0 && after<.24f){
            for(int j=0;j<3;j++){
                var prev=from;
                for(int i=0;i<=24;i++){
                    float p=fly*i/24;
                    float angle=p*Tau*1.34f+j*Tau/3;
                    var q=Vector3.Lerp(from,target+Y*.64f,p)+
                        (side*Cos(angle)*.21f+Y*(.32f+.23f*Sin(angle)))*Bell(p);
                    Line(prev,q,.043f,j==0?White:Teal,(1-Ramp(after,0,.24f))*(.36f+p));
                    prev=q;
                }
                Glow(prev,.167f,Mint,1-Ramp(after,0,.15f));
            }
        }
        if(after<0)return;
        float energy=Fade(after,.73f);
        if((origin-target).sqrMagnitude>.01f){
            Seal(target,.64f*Out(after/.16f),energy,Teal,-now);
            Cross(target+Y*(1.19f+after*.75f),.244f,energy);
        }
        Glow(target+Y*.7f,.63f,Mint,.5f*energy,1.62f);
        Sparks(target+Y*.11f,Teal,38,.96f,after,.74f,true);
    }
    void Tongue(Vector3 foot,Vector3 across,Vector3 lean,float height,float width,float phase,float a)
    {
        if(a<=.001f)return;
        Vector3 prev=foot;
        Vector3 normal=across*width;
        const int steps=6;
        for(int i=1;i<=steps;i++){
            float p=i/(float)steps;
            float sway=Sin(p*6.8f-now*12+phase)*p*.17f;
            Vector3 center=foot+Y*(height*p)+lean*(p*p)+across*(sway*height);
            Vector3 next=across*(width*(1-p)*(.95f+.22f*Sin(now*17+phase+p*8)));
            float low=(i-1)/(float)steps;
            V(prev-normal,-1,low,2,Flame,a);V(prev+normal,1,low,2,Flame,a);
            V(center+next,1,p,2,Flame,a);V(center-next,-1,p,2,Flame,a);
            Quad();prev=center;normal=next;
        }
    }
    void Inferno()
    {
        float u=Ramp(now,beat.release,beat.impact-beat.release);
        float opening=Out(now/beat.release);
        Vector3 flint=origin+forward*.42f+Y*.91f;
        Flash(flint,Flame,.53f*opening,opening*(1-u));
        Ring(origin+Y*.08f,.54f*opening,.056f,Flame,(1-u)*opening);
        if(now<beat.release)return;
        float fade=1-Ramp(after,0,.24f);
        if(fade>0){
            float width=.23f+.82f*Out(u);
            var mid=Vector3.Lerp(origin+forward*.38f,target,u);
            // Stagger the burning wake behind the front, including when seen edge-on.
            for(int j=0;j<27;j++){
                float life=Repeat(Noise(j+24)+now*1.42f,1);
                float k=(Noise(j+141)*2-1);
                float trail=Min(u*.86f,life*.55f);
                var p=Vector3.Lerp(origin+forward*.38f,target,u-trail)+side*(k*width*(1-life*.78f));
                p+=Y*(.12f+.17f*life+.12f*Sin(now*10+k*15));
                var lean=-forward*(.20f+.27f*life)+side*(.21f*k);
                Tongue(p,camRight,lean,(.54f+Noise(j)*.81f)*(1-life),.225f*(1-life*.67f),j,fade*(1-life)*.76f);
                Glow(p+Y*.11f,.43f,Flame,.145f*fade*(1-life));
            }
            for(int j=-1;j<=1;j++){
                var prev=origin+forward*.31f+Y*.62f;
                for(int i=1;i<=19;i++){
                    float k=i/19f;
                    var q=Vector3.Lerp(origin+forward*.31f,mid,k)+side*(j*k*width*.85f+.11f*Sin(11*k+now*9)*k)
                        +Y*(.58f+.16f*Sin(k*Tau+now*5+j*3)-k*.29f);
                    Line(prev,q,.043f,Flame,fade*k,1.1f);
                    prev=q;
                }
            }
            for(int j=0;j<3;j++){
                for(int i=-7;i<=7;i++){
                    float k=i/7f;
                    float phase=2.37f*i+4.3f*j;
                    float h=(.82f+.32f*Sin(phase+now*11)+.31f*Noise(i+j*15))*(1-.46f*Abs(k))*(.62f+.76f*u);
                    float depth=.48f*k*k+.28f*j+.09f*Cos(phase+now*8);
                    Vector3 foot=mid+side*(k*width)-forward*(depth*u)+Y*(.085f+.54f*(1-u)*(1-u)+.043f*j);
                    Tongue(foot,j==0?side:camRight,-forward*(h*.49f)+side*k*.21f,h,
                        (.145f+.145f*u)*(1-.13f*j),phase,fade*(.9f-.15f*j));
                    if(j==0 && i%2==0)Glow(foot+Y*.22f,.48f,Flame,.37f*fade);
                }
            }
            for(int i=0;i<35;i++){
                float p=Repeat(Noise(i)+now*(.89f+Noise(i+45)),1);
                Vector3 q=mid+side*((Noise(i+77)*2-1)*width)-forward*(p*.97f*u)+Y*(.14f+p*(.3f+Noise(i+9)));
                Line(q,q+Y*.115f-forward*.06f,.022f,Sun,Bell(p)*fade,.17f);
            }
        }
        if(after<0)return;
        float shock=Out(after/.61f);
        Ring(target+Y*.062f,.22f+shock*2.1f,.12f,Flame,(1-shock)*1.32f);
        for(int i=0;i<22;i++){
            var d=Rad(Tau*i/22);
            float p=Ramp(after,.055f*Noise(i),.674f);
            float a=Bell(p);
            var q=target+d*(.18f+Out(p)*1.46f)+Y*.065f;
            Tongue(q,camRight,d*(.25f*p),(.51f+Noise(i))*(1-p),.23f,i,a);
        }
        Sparks(target+Y*.16f,Sun,52,1.57f,after,.74f);
    }
    void Crescent(Vector3 center,Vector3 u,Vector3 v,float p,Color c,float radius)
    {
        if(p<=0||p>=1)return;
        Vector3 prev=default;
        for(int i=0;i<=30;i++){
            float k=i/30f;
            float angle=(Max(0,Out(p)-(1-k)*.68f)-.5f)*3.81f;
            Vector3 q=center+(u*Sin(angle)+v*Cos(angle))*radius;
            if(i>0){
                float a=Bell(p)*(.15f+k);
                Line(prev,q,.22f*k,c,.69f*a);
                Line(prev,q,.073f*k,c,a*1.6f);
                Line(prev,q,.022f*k,White,a);
            }
            prev=q;
        }
        Flash(prev,c,.24f,Bell(p));
    }
    void Sword(Color c)
    {
        float t=Ramp(after,-.165f,.51f);
        var mid=origin+Y*.58f+forward*.12f;
        Crescent(mid,(side-Y*.39f).normalized,forward,t,c,(target-origin).magnitude-.06f);
        if(beat.skill && beat.kind==0){
            var p=target+Y*.061f;
            Crescent(origin+Y*.45f,Y,forward,t,Azure,1.05f);
            float radius=Out(after/.5f);
            float a=Fade(after,.64f);
            Ring(p,radius*1.59f,.085f,Azure,a);
            for(int j=0;j<9;j++){
                var d=Rad(j*Tau/9);
                var b=p;
                for(int i=1;i<=5;i++){
                    var q=p+d*radius*(.21f*i+Noise(j)*.53f)+Rad(j+i*2.7f)*.109f;
                    Line(b,q,.056f,Azure,a*1.34f,.71f);
                    b=q;
                }
                Line(b,b+Y*Bell(radius)*(.36f+Noise(j)),.115f,Azure,a,.01f);
            }
        }
        if(beat.skill && beat.kind==2){
            for(int i=0;i<2;i++){
                var v=(camRight+(i==0?camUp:-camUp)).normalized;
                var center=target+Y*.63f;
                float age=after+.16f-i*.154f;
                float r=Ramp(age,0,.19f);
                var b=center+v*Lerp(-1.07f,1.07f,Out(r));
                Beam(center-v*1.07f,b,.066f,i==0?Amethyst:Rose,Fade(age,.55f));
                Flash(b,Amethyst,.31f,Bell(r));
            }
            Sparks(origin+Y*.14f,Amethyst,19,.68f,now-.20f,.57f,true);
        }
        if(beat.skill && beat.kind==5){
            var q=target+Y*.09f;
            float a=Ramp(now,.19f,.42f)*(1-Ramp(after,0,.56f));
            Seal(q,.724f,a,Sun,-now);
            float v=Out(Ramp(after,-.23f,.23f));
            var top=q+Y*3.1f;
            Beam(top,Vector3.Lerp(top,q,v),.178f,Sun,a);
            for(int j=0;j<8;j++){
                var off=Rad(Tau*j/8+now)*.36f;
                Line(top+off,Vector3.Lerp(top,q,v)+off,.037f,Sun,a);
            }
            if(after>=0)Ring(origin+Y*.064f,.52f,.034f,Mint,Fade(after,.64f));
        }
    }
    void Bolt(int index,Color c)
    {
        bool arrow=beat.kind==4;
        float t=now-beat.release-index*.20f;
        float len=beat.impact-beat.release;
        bool miss=(beat.hits&(1<<index))==0;
        var a=origin+Y*(arrow?.59f:.94f)+forward*.27f;
        var b=target+Y*.64f+(miss?side*.63f:Vector3.zero);
        if(t<0){
            Flash(a,c,.32f,Ramp(t,-.28f,.28f));return;
        }
        if(t>len+.23f)return;
        var prev=a;
        for(int i=0;i<=19;i++){
            float h=i/19f;
            float u=Clamp01((t-(1-h)*.23f)/len);
            var q=Vector3.Lerp(a,b,u)+Bell(u)*(Y*(arrow?.39f:.28f)+side*(beat.Volley?(index==0?-.44f:.44f):.07f));
            if(i!=0){
                float alpha=(1-Ramp(t,len,.21f))*h;
                Line(prev,q,arrow?.08f:.162f,c,alpha);
                Line(prev,q,.033f,White,alpha);
            }
            prev=q;
        }
        if(t<len){
            if(arrow){
                Line(prev-forward*.46f,prev,.026f,White,1);
                Line(prev-forward*.145f,prev,.084f,Teal,1,.04f);
            }else{
                Glow(prev,.34f,c,.76f);Glow(prev,.11f,White,1.3f);
                for(int j=0;j<4;j++)Glow(prev+Rad(j*PI*.5f+now*15)*.126f,.084f,c,.87f);
            }
        }
    }
    void Toll()
    {
        float r=Out(Ramp(now,beat.release,1.07f));
        Seal(origin,1.18f,Out(now/.47f)*(1-Ramp(after,0,.67f)),Rose,now);
        if(now<beat.release)return;
        for(int i=0;i<3;i++){
            float radius=r*6.2f-i*.32f;
            Ring(origin+Y*(.13f+i*.12f),radius,.136f,i==1?Rose:Amethyst,1-r,80);
        }
    }
    void Impact(Vector3 p,Color c,float t,bool positive)
    {
        if(t<0||t>.71f)return;
        var center=p+Y*.58f;
        Flash(center,c,.69f,Fade(t,.35f));
        Sparks(center-Y*.14f,c,positive?19:25,.74f,t,.61f,positive);
        Ring(p+Y*.066f,.17f+Out(t/.48f)*.69f,.051f,c,Fade(t,.43f));
    }
    public void Frame(float seconds,Vector3 right,Vector3 up)
    {
        vertices.Clear();triangles.Clear();uv.Clear();colors.Clear();
        if(seconds<0||seconds>beat.end)return;
        camRight=right;camUp=up;view=Vector3.Cross(right,up);
        now=seconds;after=seconds-beat.impact;
        Color c=beat.kind switch {
            0=>Azure,1=>Flame,2=>Amethyst,3=>Teal,4=>Teal,5=>Sun,6=>Blood,7=>Amethyst,_=>Rose
        };
        if(beat.trap){
            Ring(origin+Y*.064f,.52f,.078f,Blood,1-Ramp(after,0,.44f));
            c=Blood;
        }else if(beat.bell)Toll();
        else if(beat.Wave)Inferno();
        else if(beat.heal)Blessing();
        else if(beat.Ranged){
            Bolt(0,c);
            if(beat.Volley)Bolt(1,c);
        }else Sword(c);
        if((beat.hits&1)!=0)Impact(target,c,after,beat.heal);
        if(beat.Volley&&(beat.hits&2)!=0)Impact(target,c,after-.20f,false);
        for(int j=0;j<count;j++)
            Impact(extra[j],restored[j]?Mint:c,after,restored[j]);
    }
}
