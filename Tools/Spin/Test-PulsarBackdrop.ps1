# Compile and exercise the real mesh code with small math/mesh doubles, without Unity.
$ErrorActionPreference = 'Stop'
$spinProject = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinSources = foreach ($spinPath in @('Assets/Scripts/Rendering/Orbit/OrbitMesh.cs', 'Assets/Scripts/Rendering/Backgrounds/PulsarRiftBackdrop.cs')) {
    (Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $spinProject $spinPath)) -replace '(?m)^using [^;]+;\r?\n', ''
}
$spinHarness = @'
using System;
using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;
namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 up => new Vector2(0, 1);
        public Vector2 normalized { get { float length = (float)Math.Sqrt(x*x+y*y); return length > 0 ? this*(1/length) : zero; } }
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x+b.x,a.y+b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x-b.x,a.y-b.y);
        public static Vector2 operator *(Vector2 a, float value) => new Vector2(a.x*value,a.y*value);
    }
    public struct Color
    {
        public float r,g,b,a;
        public Color(float r,float g,float b,float a=1) { this.r=r;this.g=g;this.b=b;this.a=a; }
        public static Color Lerp(Color x,Color y,float t) => new Color(
            Mathf.Lerp(x.r,y.r,t),Mathf.Lerp(x.g,y.g,t),Mathf.Lerp(x.b,y.b,t),Mathf.Lerp(x.a,y.a,t));
    }
    public struct Rect
    {
        public float xMin,yMin,width,height;
        public Rect(float width,float height) { this.width=width;this.height=height;xMin=-width/2;yMin=-height/2; }
    }
    public static class Mathf
    {
        public const float PI=(float)Math.PI,Deg2Rad=PI/180;
        public static float Sin(float x) => (float)Math.Sin(x);
        public static float Cos(float x) => (float)Math.Cos(x);
        public static float Min(float x,float y) => Math.Min(x,y);
        public static float Max(float x,float y) => Math.Max(x,y);
        public static float Clamp01(float x) => Math.Max(0,Math.Min(1,x));
        public static float Lerp(float x,float y,float t) => x+(y-x)*Clamp01(t);
        public static float Repeat(float x,float length) => x-(float)Math.Floor(x/length)*length;
        public static int RoundToInt(float x) => (int)Math.Round(x);
    }
}
namespace UnityEngine.UI
{
    public sealed class VertexHelper
    {
        public int currentVertCount { get; private set; }
        public int Triangles { get; private set; }
        public void AddVert(Vector2 p,Color c,Vector2 uv)
        {
            if(float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.x)||float.IsInfinity(p.y)
                ||float.IsNaN(c.a)||c.a<0||c.a>1) throw new Exception("Non-finite mesh or invalid opacity.");
            currentVertCount++;
        }
        public void AddTriangle(int a,int b,int c)
        {
            if(a<0||b<0||c<0||a>=currentVertCount||b>=currentVertCount||c>=currentVertCount)
                throw new Exception("Triangle references an absent vertex.");
            Triangles++;
        }
    }
}
namespace Spin.Rhythm
{
    public struct ShowFrame { public Color Primary,Secondary; public float Energy,Waves,Rays,Corona; }
    public static class PulsarMeshChecks
    {
        public static string Execute()
        {
            int cases=0;
            foreach(var size in new[]{new Rect(1440,900),new Rect(1920,1080),new Rect(800,1200)})
            foreach(float energy in new[]{0f,.5f,1f})
            foreach(float density in new[]{0f,1f})
            foreach(float clock in new[]{0f,72.5f})
            {
                var mesh=new VertexHelper();
                var show=new ShowFrame { Primary=new Color(.61f,.39f,1f),Secondary=new Color(1f,.38f,.68f),
                    Energy=energy,Waves=.2f+energy*.6f,Rays=energy*.75f,Corona=.14f+energy*.72f };
                PulsarRiftBackdrop.Draw(mesh,size,Vector2.zero,Math.Min(size.width,size.height)*.35f,
                    show,clock,.8f,energy,density);
                if(mesh.Triangles==0||mesh.currentVertCount>=65000) throw new Exception("Missing mesh or exceeded UI vertex budget.");
                cases++;
            }
            foreach(float phase in new[]{0f,.25f,.75f,1f})
            {
                var mesh=new VertexHelper();
                PulsarRiftBackdrop.DrawHit(mesh,Vector2.zero,300,137,phase,new Color(.61f,.39f,1f));
                if(mesh.Triangles==0) throw new Exception("Missing hit feedback mesh.");
                cases++;
            }
            return "PASS: "+cases+" mesh cases across resolutions, cue energies, reduced motion, density and hit lifetimes; valid indices and finite geometry within the UI vertex budget.";
        }
    }
}
'@
Add-Type -TypeDefinition ($spinHarness + "`n" + ($spinSources -join "`n"))
[Spin.Rhythm.PulsarMeshChecks]::Execute()
