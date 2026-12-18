using System.Numerics;
using System.Collections.Concurrent;

namespace SharedDice;

public enum PipEffect { Static, Bounce, Chase, HappySix, Random, Constellation, Magnetic, Fireflies, Domino }
public enum TextureEffect { Static, Shimmer, Pulse, Random, Elemental, Critical }

public static class DiceFaceEffects
{
    public const int PipDurationMs=2650;
    private static readonly Vector2[][] Standard=
    [
        [],[new(0,0)],[new(-.48f,-.48f),new(.48f,.48f)],
        [new(-.48f,-.48f),new(0,0),new(.48f,.48f)],
        [new(-.48f,-.48f),new(.48f,-.48f),new(-.48f,.48f),new(.48f,.48f)],
        [new(-.48f,-.48f),new(.48f,-.48f),new(0,0),new(-.48f,.48f),new(.48f,.48f)],
        [new(-.48f,-.48f),new(.48f,-.48f),new(-.48f,0),new(.48f,0),new(-.48f,.48f),new(.48f,.48f)]
    ];
    private static readonly Vector2[] Smile=[new(-.36f,-.43f),new(.36f,-.43f),new(-.60f,.08f),new(.60f,.08f),new(-.21f,.49f),new(.21f,.49f)];
    private static readonly ConcurrentDictionary<(int Face,uint Variant),Vector2[][]> BouncePaths=new();
    private const int Steps=100;
    public static string Name(PipEffect effect)=>effect switch {PipEffect.Bounce=>"Playful Bounce",PipEffect.Chase=>"Chasing Pips",PipEffect.HappySix=>"Happy Six",PipEffect.Random=>"Random per die",PipEffect.Constellation=>"Constellation",PipEffect.Magnetic=>"Magnetic Pips",PipEffect.Fireflies=>"Fireflies",PipEffect.Domino=>"Domino Wave",_=>"Static pips"};
    public static string Name(TextureEffect effect)=>effect switch {TextureEffect.Shimmer=>"Arcane Shimmer",TextureEffect.Pulse=>"Aether Pulse",TextureEffect.Random=>"Random per die",TextureEffect.Elemental=>"Elemental Magic",TextureEffect.Critical=>"Critical Celebration",_=>"Static finish"};
    public static string Id(PipEffect effect)=>effect switch {PipEffect.Bounce=>"bounce",PipEffect.Chase=>"chase",PipEffect.HappySix=>"happy-six",PipEffect.Random=>"random",PipEffect.Constellation=>"constellation",PipEffect.Magnetic=>"magnetic",PipEffect.Fireflies=>"fireflies",PipEffect.Domino=>"domino",_=>"static"};
    public static string Id(TextureEffect effect)=>effect switch {TextureEffect.Shimmer=>"shimmer",TextureEffect.Pulse=>"pulse",TextureEffect.Random=>"random",TextureEffect.Elemental=>"elemental",TextureEffect.Critical=>"critical",_=>"static"};
    public static PipEffect PipFromId(string? id)=>id switch {"bounce"=>PipEffect.Bounce,"chase"=>PipEffect.Chase,"happy-six"=>PipEffect.HappySix,"random"=>PipEffect.Random,"constellation"=>PipEffect.Constellation,"magnetic"=>PipEffect.Magnetic,"fireflies"=>PipEffect.Fireflies,"domino"=>PipEffect.Domino,_=>PipEffect.Static};
    public static TextureEffect TextureFromId(string? id)=>id switch {"shimmer"=>TextureEffect.Shimmer,"pulse"=>TextureEffect.Pulse,"random"=>TextureEffect.Random,"elemental"=>TextureEffect.Elemental,"critical"=>TextureEffect.Critical,_=>TextureEffect.Static};


    public static PipEffect Resolve(PipEffect effect,int face,uint seed)
    {
        if(effect!=PipEffect.Random)return effect;
        return (Mix(seed ^ 0x85ebca6bu) % (face==6?7u:6u)) switch
        {
            0=>PipEffect.Bounce,
            1=>PipEffect.Chase,
            2=>PipEffect.Constellation,
            3=>PipEffect.Magnetic,
            4=>PipEffect.Fireflies,
            5=>PipEffect.Domino,
            _=>PipEffect.HappySix
        };
    }

    public static TextureEffect Resolve(TextureEffect effect,uint seed,bool maximum=true)
    {
        if(effect!=TextureEffect.Random)return effect;
        return (Mix(seed ^ 0xc2b2ae35u) % (maximum?4u:3u)) switch {0=>TextureEffect.Shimmer,1=>TextureEffect.Pulse,2=>TextureEffect.Elemental,_=>TextureEffect.Critical};
    }

    private static uint Mix(uint value)
    {
        unchecked
        {
            value ^= value >> 16;
            value *= 0x7feb352du;
            value ^= value >> 15;
            value *= 0x846ca68bu;
            return value ^ (value >> 16);
        }
    }
    public static ReadOnlySpan<Vector2> Positions(int face,PipEffect effect,double settledMs,uint seed=0)
    {
        effect=Resolve(effect,face,seed);
        var home=Standard[Math.Clamp(face,0,6)];
        if(face<1||face>6||effect==PipEffect.Static||settledMs<350||settledMs>=PipDurationMs||!double.IsFinite(settledMs)||effect==PipEffect.HappySix&&face!=6)
            return home;
        float time=(float)((settledMs-350)/1000);
        var positions=new Vector2[home.Length];
        if(effect==PipEffect.Bounce)
        {
            var path=BouncePaths.GetOrAdd((face,seed%8),key=>MakeBouncePath(key.Face,key.Variant));
            float sample=Math.Clamp(time/1.65f,0,1)*Steps;
            int first=Math.Min((int)sample,Steps-1);
            float returnAmount=Smooth((time-1.65f)/.65f);
            for(int i=0;i<positions.Length;i++)
                positions[i]=Vector2.Lerp(Vector2.Lerp(path[first][i],path[first+1][i],sample-first),home[i],returnAmount);
        }
        else
        {
            float weight=Math.Min(Smooth(time/.5f),1-Smooth((time-1.75f)/.55f));
            for(int i=0;i<positions.Length;i++)
            {
                float angle=(i/(float)positions.Length+time*1.6f)*MathF.Tau;
                var orbit=new Vector2(MathF.Cos(angle),MathF.Sin(angle));
                float starAngle=i*MathF.Tau/home.Length-MathF.PI/2;
                var target=effect switch
                {
                    PipEffect.HappySix=>Smile[i],
                    PipEffect.Constellation=>new Vector2(MathF.Cos(starAngle),MathF.Sin(starAngle))*(i%2==0?.60f:.38f),
                    PipEffect.Magnetic=>home[i]*(.89f+.25f*MathF.Sin(time*8)),
                    PipEffect.Fireflies=>home[i]*.78f+orbit*.20f,
                    PipEffect.Domino=>home[i],
                    _=>orbit*.60f
                };
                positions[i]=Vector2.Lerp(home[i],target,weight);
            }
        }
        return positions;
    }

    public static float Envelope(double settledMs)
    {
        if(!double.IsFinite(settledMs)||settledMs<350||settledMs>=PipDurationMs)return 0;
        float time=(float)((settledMs-350)/1000);
        return Math.Min(Smooth(time/.35f),1-Smooth((time-1.7f)/.6f));
    }

    public static float PipScale(PipEffect effect,int index,double settledMs)
    {
        if(effect!=PipEffect.Domino)return 1;
        float phase=(float)((settledMs-350)/1000)*2.6f-index*.32f;
        return 1+.38f*MathF.Pow(Math.Max(0,MathF.Sin(phase*MathF.Tau)),4)*Envelope(settledMs);
    }
    private static float Smooth(float t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}
    private static Vector2[][] MakeBouncePath(int face,uint variant)
    {
        var p=Standard[face].ToArray();var v=new Vector2[p.Length];
        for(int i=0;i<v.Length;i++)
        {
            float angle=i*2.19f+.8f+variant*.37f;
            v[i]=new Vector2(MathF.Cos(angle),MathF.Sin(angle))*(1.30f+.14f*i);
        }
        var frames=new Vector2[Steps+1][];frames[0]=p.ToArray();
        const float bound=.74f,distance=.39f,dt=1.65f/Steps;
        for(int frame=1;frame<=Steps;frame++)
        {
            for(int i=0;i<p.Length;i++)
            {
                p[i]+=v[i]*dt;
                if(Math.Abs(p[i].X)>bound){p[i].X=Math.Clamp(p[i].X,-bound,bound);v[i].X=-v[i].X;}
                if(Math.Abs(p[i].Y)>bound){p[i].Y=Math.Clamp(p[i].Y,-bound,bound);v[i].Y=-v[i].Y;}
            }
            for(int i=0;i<p.Length;i++)for(int j=i+1;j<p.Length;j++)
            {
                var delta=p[j]-p[i];float length=delta.Length();
                if(length<=.0001f||length>=distance)continue;
                var normal=delta/length;var correction=normal*(distance-length)*.5f;
                p[i]-=correction;p[j]+=correction;
                float approach=Vector2.Dot(v[i]-v[j],normal);
                if(approach>0){v[i]-=normal*approach;v[j]+=normal*approach;}
            }
            for(int i=0;i<p.Length;i++)p[i]=Vector2.Clamp(p[i],new(-bound),new(bound));
            frames[frame]=p.ToArray();
        }
        return frames;
    }
    public static float Pulse(double seconds)=>.085f+.075f*MathF.Sin((float)(seconds%1000)*3.5f);
    public static float ShimmerPosition(double seconds)=>(float)(seconds*.65%1.6)-.3f;
}

