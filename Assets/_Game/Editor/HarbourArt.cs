using System.Collections.Generic;
using Taxi;
using UnityEngine;
using UnityEngine.Rendering;

// All coordinates are generated locally. Static geometry shares one vertex-colour material.
internal sealed class HarbourArt
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> indices = new List<int>();
    const int Ink = 0x203547, Cream = 0xffedc9, Gold = 0xffbf16, Coral = 0xf16e57;

    void Box(float x, float y, float z, float w, float h, float depth, int rgb)
    {
        var center = new Vector3(x, y + h * .5f, z);
        var a = Vector3.right * (w * .5f);
        var b = Vector3.up * (h * .5f);
        var c = Vector3.forward * (depth * .5f);
        Color tint = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        Face(center+b, a, -c, tint);
        Face(center-b, a, c, tint*.5f);
        Face(center+a, -c, b, tint*.71f);
        Face(center-a, c, b, tint*.8f);
        Face(center-c, -a, b, tint*.91f);
        Face(center+c, a, b, tint*.63f);
    }

    void Face(Vector3 p, Vector3 u, Vector3 v, Color tint)
    {
        int first = vertices.Count;
        vertices.Add(p-u-v); vertices.Add(p+u-v); vertices.Add(p+u+v); vertices.Add(p-u+v);
        tint.a = 1;
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) tint = tint.linear;
        for (int i = 0; i < 4; i++) colors.Add(tint);
        foreach (int i in new[]{0,1,2,0,2,3}) indices.Add(first+i);
    }

    public void Write(Mesh mesh)
    {
        mesh.Clear();
        mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateBounds();
    }

    public HarbourArt TaxiCar()
    {
        Box(0,.04f,0,2.3f,.04f,3.9f,Ink);
        Box(0,.26f,0,2,.78f,3.65f,Gold);
        Box(0,1,-.22f,1.74f,.66f,2.1f,0x24506a);
        Box(0,1.65f,-.22f,1.86f,.14f,2.24f,Gold);
        Box(0,1.79f,-.22f,.96f,.36f,.42f,Cream);
        for (int i = -1; i <= 1; i++) Box(i*.24f,1.88f,0,.12f,.16f,.04f,Ink);
        foreach (int s in new[]{-1,1})
        {
            Box(.7f*s,.65f,1.83f,.44f,.26f,.08f,Cream);
            Box(.7f*s,.65f,-1.83f,.44f,.26f,.08f,Coral);
            Box(.88f*s,1,-.15f,.09f,.65f,.13f,Gold);
            for (int i=-3; i<=3; i++) Box(s,.72f,i*.35f,.04f,.18f,.18f,Ink);
            foreach (int t in new[]{-1,1})
            {
                Box(s,.1f,t*1.15f,.26f,.58f,.68f,Ink);
                Box(s*1.14f,.24f,t*1.15f,.04f,.28f,.32f,Cream);
            }
        }
        return this;
    }

    public HarbourArt Person()
    {
        Box(0,.05f,0,.6f,.65f,.44f,Ink);
        Box(0,.7f,0,.85f,.9f,.55f,Coral);
        Box(0,1.6f,0,.68f,.63f,.67f,0xffc797);
        Box(0,2.18f,0,.72f,.25f,.72f,Ink);
        Box(.55f,1.3f,0,.26f,.95f,.33f,Coral);
        Box(0,3,0,.88f,.88f,.88f,Gold);
        return this;
    }

    void Tree(float x, float z)
    {
        Box(x,0,z,.32f,1,.32f,0x915b40);
        Box(x,.9f,z,1.55f,1.45f,1.55f,0x228875);
        Box(x,2.3f,z,1.15f,.7f,1.15f,0x71c870);
    }

    void Lot(float x, float z, int index)
    {
        Box(x,-.04f,z,7.4f,.16f,7.4f,0xe2d7b9);
        if (index % 5 == 0)
        {
            Box(x,.12f,z,6.6f,.05f,6.6f,0x83c782);
            Box(x,.17f,z,5,.18f,1.55f,0x6ddbe5);
            for (int i = -2; i <= 2; i += 2) Tree(x+i,z+2);
            Tree(x-2,z-2);
            return;
        }
        int floors = 1 + index * 7 % 3;
        float roof = floors * 1.45f + .22f;
        int paint = new[]{0xffc184,0x82c8d2,0xffedc9,0xf69e88}[index%4];
        Box(x,.12f,z,5.2f,roof-.12f,5.2f,paint);
        Box(x,roof,z,5.5f,.25f,5.5f,Cream);
        Box(x,roof+.25f,z,4.95f,.18f,4.95f,index%2==0 ? Coral : 0x609399);
        Box(x-1,roof+.43f,z+1,1.36f,.55f,1.3f,Cream);
        for (int f=0; f<floors; f++)
        for (int i=-1; i<=1; i++)
        {
            float y = .6f + f * 1.45f;
            Box(x+2.6f,y,z+i*1.55f,.06f,.83f,.92f,0x355774);
            Box(x+i*1.55f,y,z-2.6f,.92f,.83f,.06f,0x456b86);
        }
        Box(x,.15f,z-2.66f,1.1f,1.4f,.15f,Ink);
        Box(x,1.54f,z-2.89f,3,.22f,.86f,index%2==0 ? Gold : Coral);
        Tree(x+2.65f,z+2.65f);
        if (index == 6)
        {
            Box(x,roof+.45f,z,2.4f,.12f,.84f,Coral);
            Box(x,roof+.46f,z,.84f,.12f,2.4f,Coral);
        }
    }

    public HarbourArt City(RoadGraph graph)
    {
        float w = (graph.Width-1)*CityLayout.Spacing, h = (graph.Height-1)*CityLayout.Spacing;
        Box(0,-1.8f,0,w+8,1.7f,h+8,0xd8b58c);
        Box(0,-.1f,0,w+6,.09f,h+6,0x9ab5a0);
        for (int i = 0; i < graph.Count; i++)
        {
            Vector3 p = CityLayout.Position(graph,i);
            Box(p.x,-.01f,p.z,4.6f,.02f,4.6f,0x45556a);
            foreach (int j in graph.Neighbors(i))
            {
                if (i >= j) continue;
                var q = CityLayout.Position(graph,j);
                Vector3 m = (p+q)*.5f, axis = (q-p).normalized;
                Box(m.x,-.01f,m.z,4.6f+axis.x*2.8f,.02f,4.6f+axis.z*2.8f,0x45556a);
                for (int k=-1; k<=1; k++)
                {
                    var mark = m + axis*k*1.8f;
                    Box(mark.x,.01f,mark.z,.12f+axis.x,.02f,.12f+axis.z,Cream);
                }
                for (int k=-2; k<=2; k++)
                {
                    var mark = m - axis*3 + new Vector3(axis.z,0,axis.x)*k*.72f;
                    Box(mark.x,.01f,mark.z,.4f+axis.x*.42f,.02f,.4f+axis.z*.42f,0xc2caba);
                }
            }
            if (graph.X(i)<graph.Width-1 && graph.Z(i)<graph.Height-1)
                Lot(p.x+6,p.z+6,graph.X(i)+graph.Z(i)*(graph.Width-1));
        }
        Box(0,-1.9f,0,240,.2f,240,0x278ea5);
        for (int i=-2; i<=2; i++)
        {
            float x = i*11;
            Box(x,-1.5f,-h/2-6,2,1.3f,5,0xcd9766);
            Box(x+3,-1.7f,-h/2-7,2.5f,.86f,5.8f,Cream);
            Box(x+3,-.84f,-h/2-7,2,.73f,3.1f,0x264866);
            Box(x+3,-.11f,-h/2-7,2.3f,.25f,3.5f,i%2==0 ? Coral : Cream);
            for (int k=0; k<4; k++)
                Box(x+k*2,-1.69f,-h/2-12-(k*7+i*i)%9,1+k,.05f,.22f,0x61c6cc);
        }
        return this;
    }
}
