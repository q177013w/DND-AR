using UnityEngine;

// All machines derive the same timing from the resolved action. No random rolls here.
public struct SpellBeat
{
    public int kind, shots, hits;
    public bool skill, heal, bell, trap;
    public float release, impact, end;
    public bool Wave => skill && kind==1;
    public bool Volley => skill && kind==4 && shots==2;
    public bool Ranged => kind==1 || kind==3 || kind==4 || kind==7 || kind==8;
    public bool SecondOnly => Volley && hits==2;
    public float Contact => impact + (SecondOnly ? .20f : 0f);

    public static SpellBeat Read(MatchState state)
    {
        var a=state.Find(state.fxSource);
        var b=state.Find(state.fxTarget);
        if (a==null || b==null) return default;
        float dx=a.x-b.x, dz=a.y-b.y;
        var beat=new SpellBeat {
            kind=a.kind,skill=state.fxSkill,heal=state.fxType=="heal",
            trap=state.fxType=="trap",bell=state.fxType=="bell",
            shots=state.fxShots,hits=state.fxHits
        };
        float distance=Mathf.Sqrt(dx*dx+dz*dz);
        beat.release=beat.heal?.85f:beat.bell?.57f:beat.skill?.46f:.29f;
        float flight=beat.Wave?.42f+.082f*distance:
            beat.heal?.34f+.055f*distance:beat.bell?.36f:
            beat.Ranged?.20f+.057f*distance:beat.skill?.21f:.13f;
        beat.impact=beat.trap?.19f:beat.release+flight;
        beat.end=beat.impact+(beat.Volley?.78f:beat.skill||beat.bell?.74f:.52f);
        return beat;
    }
}
