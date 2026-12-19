using UnityEngine;
using UnityEngine.UI;

// Угловатые буквы и рамки отрисовываются в Canvas без привязки к шрифтам телефона.
public sealed class GothicSeal : MaskableGraphic
{
    public enum Style { Logo, Panel, Seal, Bar, Button, Icon, Die }
    public Style style;
    public int symbol;
    public Color stone;
    VertexHelper mesh;
    Rect box;
    float width, height;

    static readonly Color32 Light = new Color32(225,238,242,255);
    static readonly Color32 Shade = new Color32(55,67,81,255);
    static readonly Color32 Slate = new Color32(158,181,197,255);
    static readonly Color32 Ink = new Color32(5,8,13,252);

    void V(float x, float y, Color32 c)
    {
        mesh.AddVert(new Vector3(box.xMin+x*box.width/width,box.yMin+y*box.height/height),c,Vector2.zero);
    }
    void Quad(float x1,float y1,float x2,float y2,float x3,float y3,float x4,float y4,Color32 a,Color32 b)
    {
        int i=mesh.currentVertCount;
        V(x1,y1,a);V(x2,y2,b);V(x3,y3,b);V(x4,y4,a);
        mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
    }
    void Jewel(float x,float y,float r,Color32 c)
    {
        Quad(x,y-r,x-r,y,x,y+r,x+r,y,Shade,c);
    }
    void Beam(float x,float y,float end,float top,float r)
    {
        Vector2 v=new Vector2(top-y,x-end).normalized*r;
        Quad(x-v.x,y-v.y,end-v.x,top-v.y,end+v.x,top+v.y,x+v.x,y+v.y,Shade,Light);
        Quad(x-v.x,y-v.y,end-v.x,top-v.y,end,top,x,y,Slate,Light);
    }
    void D(float x)
    {
        Beam(x+21,28,x+40,113,6);
        Beam(x+81,26,x+81,113,9);
        Beam(x+25,112,x+99,112,4);
        Beam(x+6,25,x+106,25,6);
        Quad(x+10,1,x+1,31,x+23,31,x+13,1,Shade,Slate);
        Quad(x+99,1,x+88,31,x+110,31,x+102,1,Shade,Slate);
        Jewel(x+60,112,9,Light);
    }
    void Logo()
    {
        width=360;height=140;
        D(0);D(250);
        foreach(float x in new[]{143f,217f}){
            Beam(x,22,x,120,9);
            Beam(x-17,119,x+17,119,4);
            Beam(x-17,22,x+17,22,4);
            Jewel(x,119,12,Light);
            Jewel(x,22,11,Slate);
        }
        Beam(135,70,226,70,5);
        Jewel(180,70,20,Light);
        Jewel(180,70,14,new Color32(100,195,223,255));
        Jewel(180,70,5,Light);
    }
    static readonly Color32 Ice = new Color32(143,216,237,255);
    void Line(float x,float y,float a,float b,float w,Color32 c)
    {
        var n=new Vector2(b-y,x-a).normalized*(w*.5f);
        Quad(x+n.x,y+n.y,a+n.x,b+n.y,a-n.x,b-n.y,x-n.x,y-n.y,c,c);
    }
    void Ring(float x,float y,float r,int n,float offset,float w,Color32 c)
    {
        for(int i=0;i<n;i++){
            float a=offset+i*2*Mathf.PI/n,b=offset+(i+1)*2*Mathf.PI/n;
            Line(x+r*Mathf.Cos(a),y+r*Mathf.Sin(a),x+r*Mathf.Cos(b),y+r*Mathf.Sin(b),w,c);
        }
    }
    void Fill(float d,Color32 lo,Color32 hi)
    {
        float a=d,b=height-d,w=width-d,r=Mathf.Min(height*.27f,width*.085f),mid=height*.5f;
        Color32 m=Color.Lerp(lo,hi,.5f);
        Quad(a+r,a,a+r,b,w-r,b,w-r,a,lo,hi);
        Quad(a+r,a,a,mid,a+r,b,a+r,a,m,hi);
        Quad(w-r,a,w-r,b,w,mid,w-r,a,lo,m);
    }
    void ButtonPlate()
    {
        Fill(0,Ink,Ink);
        Fill(2,Shade,Light);
        Fill(5,Ink,Ink);
        Fill(9,Shade,Slate);
        Color lo=stone*.74f,hi=stone*1.36f;
        lo.a=hi.a=1f;
        Fill(11,lo,hi);
        float h=height,w=width;
        // Тонкие прожилки скола в сланце.
        for(int i=0;i<14;i++){
            float u=(i*17%19)/19f;
            float y=14+u*(h-28);
            float x=w*(.16f+.53f*((i*13)%17)/17f);
            Line(x,y,x+w*(.06f+u*.08f),y+(i%3-1)*3,1,new Color32(179,212,228,23));
        }
        foreach(float side in new[]{-1f,1f}){
            float x=w*.5f+side*(w*.5f-Mathf.Min(h*.26f,w*.055f));
            float r=Mathf.Min(h*.089f,w*.027f);
            Jewel(x,h*.5f,r,Light);
            Jewel(x,h*.5f,r*.54f,Ink);
        }
    }
    void Frame()
    {
        float w=width,h=height;
        var dark=new Color32(4,6,11,245);
        Quad(0,0,0,h,w,h,w,0,dark,new Color32(19,24,34,252));
        for(int i=0;i<32;i++){
            float x=(.04f+.92f*(i*67%79)/79f)*w;
            float y=(.045f+.91f*(i*97%113)/113f)*h;
            Jewel(x,y,1+i%3,Shade);
        }
        float d=Mathf.Min(w,h)*.022f;
        for(int i=0;i<2;i++){
            float t=d+i*6f;
            var col=i==0?Slate:Shade;
            Line(t,t,w-t,t,2,col);Line(t,h-t,w-t,h-t,2,col);
            Line(t,t,t,h-t,2,col);Line(w-t,t,w-t,h-t,2,col);
        }
        foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1}){
            float x=sx==1?d:w-d,y=sy==1?d:h-d;
            float u=sx*Mathf.Min(28,h*.055f),v=sy*Mathf.Min(28,h*.055f);
            Line(x,y+v*1.7f,x+u*1.7f,y,3,Slate);
            Line(x+u,y,x+u*1.7f,y+v,2,Shade);
            Line(x,y+v,x+u,y+v*1.7f,2,Shade);
            Jewel(x,y,Mathf.Abs(u)*.43f,Light);
            Jewel(x+u*.86f,y+v*.86f,Mathf.Abs(u)*.32f,Ice);
        }
    }
    void Sigil()
    {
        float r=.435f*Mathf.Min(width,height),x=width/2,y=height/2;
        Ring(x,y,r,96,0,2,Slate);
        Ring(x,y,r*.944f,96,0,2,Shade);
        Ring(x,y,r*.76f,8,Mathf.PI/8,2,Slate);
        Ring(x,y,r*.87f,4,0,3,Light);
        Ring(x,y,r*.87f,4,Mathf.PI/4,2,Slate);
        Ring(x,y,r*.52f,64,0,2,Shade);
        Ring(x,y,r*.415f,6,Mathf.PI/2,3,Light);
        Ring(x,y,r*.305f,3,Mathf.PI/2,3,Ice);
        for(int i=0;i<48;i++){
            float a=i*Mathf.PI/24,u=r*Mathf.Cos(a),v=r*Mathf.Sin(a);
            Line(x+.94f*u,y+.94f*v,x+(i%6==0?1.13f:1)*u,y+(i%6==0?1.13f:1)*v,2,Slate);
            if(i%6==0){
                Jewel(x+u,y+v,r*.067f,Light);
                Jewel(x+u,y+v,r*.032f,Ink);
            }
        }
        Jewel(x,y,r*.088f,Ice);
    }
    void Divider()
    {
        float x=width/2,y=height/2;
        foreach(float s in new[]{-1f,1f}){
            Line(x+s*24,y,x+s*(x-13),y,2,Slate);
            Line(x+s*40,y+5,x+s*(x-50),y+5,1.3f,Shade);
            Jewel(x+s*(x-14),y,7,Light);
            Jewel(x+s*35,y,6,Light);
        }
        Jewel(x,y,17,Light);Jewel(x,y,11,Ink);Jewel(x,y,6,Ice);
    }
    void Icon()
    {
        float x=width/2,y=height/2,r=.41f*Mathf.Min(width,height);
        if(symbol==0){
            Line(x-r,y+r*.48f,x-r*.68f,y-r*.49f,4,Light);
            Line(x+r,y+r*.48f,x+r*.68f,y-r*.49f,4,Light);
            Line(x-r,y+r*.48f,x-r*.42f,y,4,Light);
            Line(x+r,y+r*.48f,x+r*.42f,y,4,Light);
            Line(x-r*.42f,y,x,y+r*.78f,4,Light);
            Line(x+r*.42f,y,x,y+r*.78f,4,Light);
            Line(x-r*.72f,y-r*.49f,x+r*.72f,y-r*.49f,4,Light);
            Line(x-r*.64f,y-r*.73f,x+r*.64f,y-r*.73f,3,Slate);
            Jewel(x,y+r*.8f,6,Ice);Jewel(x,y-r*.08f,6,Ice);
        }else{
            for(int j=0;j<3;j++){
                float a=j*2*Mathf.PI/3;
                Ring(x+r*.48f*Mathf.Sin(a),y+r*.48f*Mathf.Cos(a),r*.48f,32,0,3,Light);
            }
            Jewel(x,y,7,Ice);
        }
    }
    void Die()
    {
        float x=width/2,y=height/2,r=.46f*Mathf.Min(width,height);
        for(int i=0;i<6;i++){
            float a=i*Mathf.PI/3, b=(i+1)*Mathf.PI/3;
            Quad(x,y,x+r*Mathf.Sin(a),y+r*Mathf.Cos(a),x+r*Mathf.Sin(b),y+r*Mathf.Cos(b),x,y,
                Ink,i%2==0?Shade:new Color32(26,38,53,255));
        }
        Ring(x,y,r,6,Mathf.PI/2,4,Light);
        Ring(x,y,r*.84f,6,Mathf.PI/2,2,Slate);
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        mesh=vh;mesh.Clear();box=rectTransform.rect;
        width=box.width;height=box.height;
        if(width<=0 || height<=0)return;
        switch(style){
            case Style.Logo:Logo();break;
            case Style.Seal:Sigil();break;
            case Style.Panel:Frame();break;
            case Style.Bar:Divider();break;
            case Style.Button:ButtonPlate();break;
            case Style.Icon:Icon();break;
            case Style.Die:Die();break;
        }
    }
}
