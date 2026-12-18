using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace SharedDice;

public static class DiceEffectDrawing
{
    private static uint Color(Vector3 rgb,float alpha) =>
        ImGui.ColorConvertFloat4ToU32(new Vector4(rgb,Math.Clamp(alpha,0,1)));

    public static void DecoratePips(ImDrawListPtr draw,ReadOnlySpan<Vector2> positions,
        Vector2 center,Vector2 right,Vector2 down,PipEffect effect,double settledMs)
    {
        float fade=DiceFaceEffects.Envelope(settledMs);
        if(fade<=0)return;
        if(effect==PipEffect.Constellation)
        {
            var color=Color(new(.65f,.87f,1),fade*.85f);
            for(int i=1;i<positions.Length;i++)
                draw.AddLine(Project(positions[i-1]),Project(positions[i]),color,Math.Max(1,right.Length()*.045f));
        }
        if(effect==PipEffect.Constellation||effect==PipEffect.Fireflies)
        {
            float size=Math.Min(right.Length(),down.Length());
            for(int i=0;i<positions.Length;i++)
            {
                float glow=fade*(.65f+.35f*MathF.Sin((float)settledMs*.006f+i*1.7f));
                var color=effect==PipEffect.Fireflies?new Vector3(.91f,1,.35f):new Vector3(.43f,.81f,1);
                draw.AddCircleFilled(Project(positions[i]),size*.25f,Color(color,glow*.20f),16);
                draw.AddCircleFilled(Project(positions[i]),size*.20f,Color(color,glow*.40f),16);
            }
        }
        Vector2 Project(Vector2 p)=>center+right*p.X+down*p.Y;
    }

    public static void Elemental(ImDrawListPtr draw,ReadOnlySpan<Vector2> polygon,double seconds,uint seed)
    {
        var center=Vector2.Zero;
        foreach(var corner in polygon)center+=corner;
        center/=polygon.Length;
        uint element=seed%4;
        var color=element switch
        {
            0=>new Vector3(1,.32f,.09f),
            1=>new Vector3(.40f,.85f,1),
            2=>new Vector3(.90f,.76f,.25f),
            _=>new Vector3(.66f,.31f,1)
        };
        float time=(float)(seconds%1000);
        for(int i=0;i<polygon.Length;i++)
        {
            var a=polygon[i];var b=polygon[(i+1)%polygon.Length];
            float wave=.5f+.5f*MathF.Sin(time*3+i*1.4f);
            draw.AddTriangleFilled(center,a,b,Color(color,.09f+.18f*wave));
            for(int j=0;j<2;j++)
            {
                float drift=.20f+.65f*((time*.38f+j*.47f+i*.17f)%1);
                var edge=Vector2.Lerp(a,b,.27f+j*.46f);
                var point=Vector2.Lerp(center,edge,drift);
                float radius=Math.Max(1,Vector2.Distance(center,edge)*.045f);
                uint ink=Color(color,.40f+.40f*wave);
                var radial=Vector2.Normalize(edge-center);
                var tangent=new Vector2(-radial.Y,radial.X);
                switch(element)
                {
                    case 0: // Embers leave a warm, tapered trail.
                        draw.AddLine(point-radial*radius*3,point,Color(color,.35f),radius);
                        draw.AddCircleFilled(point,radius,ink,8);
                        break;
                    case 1: // Frost crystals have six short arms.
                        for(int arm=0;arm<6;arm++)
                        {
                            float theta=arm*MathF.Tau/6;
                            draw.AddLine(point,point+new Vector2(MathF.Cos(theta),MathF.Sin(theta))*radius*1.8f,ink,1);
                        }
                        break;
                    case 2: // Lightning traces a three-segment bolt.
                        var start=point-radial*radius*2;
                        var bend=point+tangent*radius;
                        draw.AddLine(start,bend,ink,1.5f);
                        draw.AddLine(bend,point-tangent*radius,ink,1.5f);
                        draw.AddLine(point-tangent*radius,point+radial*radius*2,ink,1.5f);
                        break;
                    default: // Aether motes orbit as a pair.
                        var orbit=new Vector2(MathF.Cos(time*3+i),MathF.Sin(time*3+i))*radius*1.6f;
                        draw.AddCircleFilled(point+orbit,radius,ink,8);
                        draw.AddCircleFilled(point-orbit,radius*.65f,Color(color,.48f),8);
                        break;
                }
            }
        }
    }

    public static void Celebration(ImDrawListPtr draw,Vector2 center,float radius,double settledMs,uint seed)
    {
        float fade=DiceFaceEffects.Envelope(settledMs);
        if(fade<=0)return;
        float time=(float)((settledMs-350)/1000);
        for(int burst=0;burst<3;burst++)
        {
            float phase=time-burst*.30f;
            if(phase<0||phase>1.4f)continue;
            var angle=burst*MathF.Tau/3+seed%7*.1f;
            var origin=center+new Vector2(MathF.Cos(angle),MathF.Sin(angle))*radius*.85f;
            float strength=fade*Math.Clamp(1-phase/1.4f,0,1);
            var color=burst switch {0=>new Vector3(1,.78f,.25f),1=>new Vector3(.40f,.95f,1),_=>new Vector3(1,.53f,.85f)};
            for(int i=0;i<9;i++)
            {
                float theta=i*MathF.Tau/9+angle;
                var direction=new Vector2(MathF.Cos(theta),MathF.Sin(theta));
                var head=origin+direction*radius*(.12f+phase*.64f);
                var tail=head-direction*radius*.12f;
                draw.AddLine(tail,head,Color(color,strength),Math.Max(1,radius*.025f));
                draw.AddCircleFilled(head,Math.Max(1,radius*.035f),Color(color,strength),8);
            }
        }
    }
}