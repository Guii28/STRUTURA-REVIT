namespace StruturaTerreno;

internal static class UrbanGeometry
{
    public const double MetersPerFoot = 0.3048;
    public static double Length(PointDto a, PointDto b) => Math.Sqrt(Math.Pow(b.X-a.X,2)+Math.Pow(b.Y-a.Y,2))*MetersPerFoot;
    public static double Area(IReadOnlyList<PointDto> points)
    {
        if (points.Count < 3 || points.Any(p => !double.IsFinite(p.X) || !double.IsFinite(p.Y))) throw new InvalidOperationException("Contorno do terreno inválido.");
        double ox=points[0].X, oy=points[0].Y, twice=0;
        for (int i=0;i<points.Count;i++)
        {
            var a=points[i]; var b=points[(i+1)%points.Count];
            if (Length(a,b)<1e-6) throw new InvalidOperationException("Contorno contém lado de comprimento nulo.");
            twice+=(a.X-ox)*(b.Y-oy)-(b.X-ox)*(a.Y-oy);
        }
        double area=Math.Abs(twice)*MetersPerFoot*MetersPerFoot/2;
        if (!double.IsFinite(area) || area<1e-6) throw new InvalidOperationException("Área do terreno nula ou inválida.");
        for(int i=0;i<points.Count;i++) for(int j=i+1;j<points.Count;j++)
        {
            if(j==i+1 || (i==0 && j==points.Count-1)) continue;
            if(Intersects(points[i],points[(i+1)%points.Count],points[j],points[(j+1)%points.Count])) throw new InvalidOperationException("O contorno do terreno se cruza ou se sobrepõe.");
        }
        return area;
    }
    private static double Cross(PointDto a,PointDto b,PointDto c)=>(b.X-a.X)*(c.Y-a.Y)-(b.Y-a.Y)*(c.X-a.X);
    private static bool On(PointDto a,PointDto b,PointDto p)=> Math.Abs(Cross(a,b,p))<1e-8 && p.X>=Math.Min(a.X,b.X)-1e-8 && p.X<=Math.Max(a.X,b.X)+1e-8 && p.Y>=Math.Min(a.Y,b.Y)-1e-8 && p.Y<=Math.Max(a.Y,b.Y)+1e-8;
    private static bool Intersects(PointDto a,PointDto b,PointDto c,PointDto d)
    { double ab=Cross(a,b,c), ad=Cross(a,b,d), ca=Cross(c,d,a), cb=Cross(c,d,b); return (ab*ad<0 && ca*cb<0)||On(a,b,c)||On(a,b,d)||On(c,d,a)||On(c,d,b); }
}
