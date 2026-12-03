using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

record Vec(double X, double Y, double Z)
{
    public static Vec operator +(Vec a, Vec b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vec operator -(Vec a, Vec b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vec operator *(Vec a, double s) => new(a.X * s, a.Y * s, a.Z * s);
    public override string ToString() => string.Format(CultureInfo.InvariantCulture, "({0:F2},{1:F2},{2:F2})", X, Y, Z);
}

record Quat(double X, double Y, double Z, double W)
{
    public static Quat Identity => new(0, 0, 0, 1);
    public static Quat operator *(Quat a, Quat b) => new(
        a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
        a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
        a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W,
        a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);
}

struct Mat
{
    public double M00, M01, M02, M03;
    public double M10, M11, M12, M13;
    public double M20, M21, M22, M23;
    public double M30, M31, M32, M33;

    public static Mat Identity => new() { M00 = 1, M11 = 1, M22 = 1, M33 = 1 };

    public static Mat operator *(Mat a, Mat b) => new()
    {
        M00 = a.M00 * b.M00 + a.M01 * b.M10 + a.M02 * b.M20 + a.M03 * b.M30,
        M01 = a.M00 * b.M01 + a.M01 * b.M11 + a.M02 * b.M21 + a.M03 * b.M31,
        M02 = a.M00 * b.M02 + a.M01 * b.M12 + a.M02 * b.M22 + a.M03 * b.M32,
        M03 = a.M00 * b.M03 + a.M01 * b.M13 + a.M02 * b.M23 + a.M03 * b.M33,
        M10 = a.M10 * b.M00 + a.M11 * b.M10 + a.M12 * b.M20 + a.M13 * b.M30,
        M11 = a.M10 * b.M01 + a.M11 * b.M11 + a.M12 * b.M21 + a.M13 * b.M31,
        M12 = a.M10 * b.M02 + a.M11 * b.M12 + a.M12 * b.M22 + a.M13 * b.M32,
        M13 = a.M10 * b.M03 + a.M11 * b.M13 + a.M12 * b.M23 + a.M13 * b.M33,
        M20 = a.M20 * b.M00 + a.M21 * b.M10 + a.M22 * b.M20 + a.M23 * b.M30,
        M21 = a.M20 * b.M01 + a.M21 * b.M11 + a.M22 * b.M21 + a.M23 * b.M31,
        M22 = a.M20 * b.M02 + a.M21 * b.M12 + a.M22 * b.M22 + a.M23 * b.M32,
        M23 = a.M20 * b.M03 + a.M21 * b.M13 + a.M22 * b.M23 + a.M23 * b.M33,
        M30 = a.M30 * b.M00 + a.M31 * b.M10 + a.M32 * b.M20 + a.M33 * b.M30,
        M31 = a.M30 * b.M01 + a.M31 * b.M11 + a.M32 * b.M21 + a.M33 * b.M31,
        M32 = a.M30 * b.M02 + a.M31 * b.M12 + a.M32 * b.M22 + a.M33 * b.M32,
        M33 = a.M30 * b.M03 + a.M31 * b.M13 + a.M32 * b.M23 + a.M33 * b.M33,
    };

    public Vec TransformPoint(Vec v) => new(
        M00 * v.X + M01 * v.Y + M02 * v.Z + M03,
        M10 * v.X + M11 * v.Y + M12 * v.Z + M13,
        M20 * v.X + M21 * v.Y + M22 * v.Z + M23);

    public Vec Translation => new(M03, M13, M23);

    public Vec LossyScale => new(
        Math.Sqrt(M00 * M00 + M10 * M10 + M20 * M20),
        Math.Sqrt(M01 * M01 + M11 * M11 + M21 * M21),
        Math.Sqrt(M02 * M02 + M12 * M12 + M22 * M22));

    public static Mat Trs(Vec p, Quat q, Vec s)
    {
        double x = q.X, y = q.Y, z = q.Z, w = q.W;
        double xx = x * x, yy = y * y, zz = z * z;
        double xy = x * y, xz = x * z, yz = y * z;
        double wx = w * x, wy = w * y, wz = w * z;
        return new Mat
        {
            M00 = (1 - 2 * (yy + zz)) * s.X,
            M01 = (2 * (xy - wz)) * s.Y,
            M02 = (2 * (xz + wy)) * s.Z,
            M03 = p.X,
            M10 = (2 * (xy + wz)) * s.X,
            M11 = (1 - 2 * (xx + zz)) * s.Y,
            M12 = (2 * (yz - wx)) * s.Z,
            M13 = p.Y,
            M20 = (2 * (xz - wy)) * s.X,
            M21 = (2 * (yz + wx)) * s.Y,
            M22 = (1 - 2 * (xx + yy)) * s.Z,
            M23 = p.Z,
            M33 = 1,
        };
    }
}

class Tr
{
    public string Go = "0";
    public string Father = "0";
    public List<string> Children = new();
    public Vec Pos = new(0, 0, 0);
    public Quat Rot = Quat.Identity;
    public Vec Scale = new(1, 1, 1);
    public Mat World;
    public int Depth;
    public string Path;
}

class BoxCol
{
    public string Go = "0";
    public Vec Center = new(0, 0, 0);
    public Vec Size = new(1, 1, 1);
    public bool Enabled = true;
}

class Program
{
    static Dictionary<string, string> gameObjects = new();
    static Dictionary<string, string> goTags = new();
    static Dictionary<string, Tr> transforms = new();
    static Dictionary<string, BoxCol> boxColliders = new();
    static Dictionary<string, string> goToTr = new();

    static void Main(string[] args)
    {
        string scene = args.Length > 0 ? args[0] : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "Scene", "map_indor.unity"));
        string outDir = Path.GetDirectoryName(Path.GetFullPath(scene))!;
        string outFile = args.Length > 1 && !string.IsNullOrWhiteSpace(args[1])
            ? Path.GetFullPath(args[1])
            : Path.Combine(outDir, "..", "..", "PrisonHierarchy.txt");
        string csvFile = Path.Combine(Path.GetDirectoryName(outFile)!, "PrisonObjects.csv");
        var lines = File.ReadAllLines(scene);
        Parse(lines);

        foreach (var kv in transforms)
            goToTr[kv.Value.Go] = kv.Key;

        var roots = transforms.Where(kv => kv.Value.Father == "0").Select(kv => kv.Key).ToList();
        foreach (var r in roots)
            Walk(r, 0, Mat.Identity, "");

        var sb = new StringBuilder();
        sb.AppendLine("SCENE " + scene);
        foreach (var r in roots)
            DumpTree(r, sb);

        File.WriteAllText(outFile, sb.ToString());

        var csv = new StringBuilder();
        csv.AppendLine("name;path;x;y;z;sx;sy;sz;minx;miny;minz;maxx;maxy;maxz;collider");
        foreach (var kv in transforms.OrderBy(k => k.Value.Path))
        {
            var tr = kv.Value;
            string name = gameObjects.TryGetValue(tr.Go, out var n) ? n : "?";
            var p = tr.World.Translation;
            var s = tr.World.LossyScale;
            bool has = false;
            Vec mn = default, mx = default;
            if (boxColliders.TryGetValue(tr.Go, out var bc) && bc.Enabled)
            {
                has = true;
                var c = bc.Center; var half = bc.Size * 0.5;
                var corners = new[]
                {
                    new Vec(c.X-half.X, c.Y-half.Y, c.Z-half.Z),
                    new Vec(c.X+half.X, c.Y-half.Y, c.Z-half.Z),
                    new Vec(c.X-half.X, c.Y+half.Y, c.Z-half.Z),
                    new Vec(c.X+half.X, c.Y+half.Y, c.Z-half.Z),
                    new Vec(c.X-half.X, c.Y-half.Y, c.Z+half.Z),
                    new Vec(c.X+half.X, c.Y-half.Y, c.Z+half.Z),
                    new Vec(c.X-half.X, c.Y+half.Y, c.Z+half.Z),
                    new Vec(c.X+half.X, c.Y+half.Y, c.Z+half.Z),
                };
                Vec w0 = tr.World.TransformPoint(corners[0]);
                mn = w0; mx = w0;
                foreach (var corner in corners)
                {
                    var w = tr.World.TransformPoint(corner);
                    mn = new Vec(Math.Min(mn.X, w.X), Math.Min(mn.Y, w.Y), Math.Min(mn.Z, w.Z));
                    mx = new Vec(Math.Max(mx.X, w.X), Math.Max(mx.Y, w.Y), Math.Max(mx.Z, w.Z));
                }
            }
            csv.Append(Escape(name)).Append(';').Append(Escape(tr.Path)).Append(';')
               .Append(F(p.X)).Append(';').Append(F(p.Y)).Append(';').Append(F(p.Z)).Append(';')
               .Append(F(s.X)).Append(';').Append(F(s.Y)).Append(';').Append(F(s.Z)).Append(';')
               .Append(has ? F(mn.X) : "").Append(';').Append(has ? F(mn.Y) : "").Append(';').Append(has ? F(mn.Z) : "").Append(';')
               .Append(has ? F(mx.X) : "").Append(';').Append(has ? F(mx.Y) : "").Append(';').Append(has ? F(mx.Z) : "").Append(';')
               .Append(has ? "box" : "").AppendLine();
        }
        File.WriteAllText(csvFile, csv.ToString());
        Console.WriteLine($"Done transforms={transforms.Count} gos={gameObjects.Count} boxes={boxColliders.Count} roots={roots.Count}");
    }

    static string F(double v) => v.ToString("F3", CultureInfo.InvariantCulture);
    static string Escape(string s) => s.Replace(";", ",").Replace("\n", " ");

    static void Walk(string trId, int depth, Mat parent, string parentPath)
    {
        if (!transforms.TryGetValue(trId, out var tr)) return;
        string name = gameObjects.TryGetValue(tr.Go, out var n) ? n : "?";
        if (string.IsNullOrEmpty(name)) name = "(empty)";
        tr.Depth = depth;
        tr.Path = string.IsNullOrEmpty(parentPath) ? name : parentPath + "/" + name;
        tr.World = parent * Mat.Trs(tr.Pos, tr.Rot, tr.Scale);
        foreach (var c in tr.Children)
            Walk(c, depth + 1, tr.World, tr.Path);
    }

    static void DumpTree(string trId, StringBuilder sb)
    {
        if (!transforms.TryGetValue(trId, out var tr)) return;
        string name = gameObjects.TryGetValue(tr.Go, out var n) ? n : "?";
        if (string.IsNullOrEmpty(name)) name = "(empty)";
        var p = tr.World.Translation;
        var s = tr.World.LossyScale;
        sb.Append(' ', tr.Depth * 2).Append(name)
          .Append("  world=").Append(p)
          .Append(" scale=").Append(s);
        if (boxColliders.TryGetValue(tr.Go, out var bc) && bc.Enabled)
            sb.Append(" box=").Append(bc.Size).Append(" c=").Append(bc.Center);
        sb.AppendLine();
        foreach (var c in tr.Children)
            DumpTree(c, sb);
    }

    static void Parse(string[] lines)
    {
        var docs = new List<(int cls, string id, List<string> body)>();
        int cls = 0; string id = null; List<string> body = null;
        foreach (var line in lines)
        {
            var m = Regex.Match(line, @"^--- !u!(\d+) &(\d+)");
            if (m.Success)
            {
                if (body != null) docs.Add((cls, id, body));
                cls = int.Parse(m.Groups[1].Value);
                id = m.Groups[2].Value;
                body = new List<string>();
            }
            else body?.Add(line);
        }
        if (body != null) docs.Add((cls, id, body));

        foreach (var (c, docId, b) in docs)
        {
            if (c == 1)
            {
                gameObjects[docId] = GetVal(b, "m_Name") ?? "";
                goTags[docId] = GetVal(b, "m_TagString") ?? "";
            }
            else if (c == 4)
            {
                var t = new Tr();
                t.Go = RefId(GetVal(b, "m_GameObject"));
                t.Father = RefId(GetVal(b, "m_Father"));
                t.Pos = ParseVec(GetVal(b, "m_LocalPosition"));
                t.Rot = ParseQuat(GetVal(b, "m_LocalRotation"));
                t.Scale = ParseVec(GetVal(b, "m_LocalScale"));
                bool inChild = false;
                foreach (var l in b)
                {
                    if (l.StartsWith("  m_Children:")) { inChild = true; continue; }
                    if (inChild)
                    {
                        if (Regex.IsMatch(l, @"^  [a-zA-Z]")) { inChild = false; continue; }
                        var mm = Regex.Match(l, @"\{fileID: (\d+)\}");
                        if (mm.Success) t.Children.Add(mm.Groups[1].Value);
                    }
                }
                transforms[docId] = t;
            }
            else if (c == 65)
            {
                var bc = new BoxCol
                {
                    Go = RefId(GetVal(b, "m_GameObject")),
                    Center = ParseVec(GetVal(b, "m_Center")),
                    Size = ParseVec(GetVal(b, "m_Size")),
                    Enabled = (GetVal(b, "m_Enabled") ?? "1") != "0",
                };
                boxColliders[bc.Go] = bc;
            }
        }
    }

    static string RefId(string s)
    {
        if (s == null) return "0";
        var m = Regex.Match(s, @"(\d+)");
        return m.Success ? m.Groups[1].Value : "0";
    }

    static string GetVal(List<string> b, string key)
    {
        var re = new Regex(@"^\s*" + Regex.Escape(key) + @":\s*(.*)$");
        foreach (var l in b)
        {
            var m = re.Match(l);
            if (m.Success) return m.Groups[1].Value;
        }
        return null;
    }

    static Vec ParseVec(string s)
    {
        if (s == null) return new Vec(0, 0, 0);
        var m = Regex.Match(s, @"x:\s*([-\d\.eE]+),\s*y:\s*([-\d\.eE]+),\s*z:\s*([-\d\.eE]+)");
        if (!m.Success) return new Vec(0, 0, 0);
        return new Vec(D(m.Groups[1].Value), D(m.Groups[2].Value), D(m.Groups[3].Value));
    }

    static Quat ParseQuat(string s)
    {
        if (s == null) return Quat.Identity;
        var m = Regex.Match(s, @"x:\s*([-\d\.eE]+),\s*y:\s*([-\d\.eE]+),\s*z:\s*([-\d\.eE]+),\s*w:\s*([-\d\.eE]+)");
        if (!m.Success) return Quat.Identity;
        return new Quat(D(m.Groups[1].Value), D(m.Groups[2].Value), D(m.Groups[3].Value), D(m.Groups[4].Value));
    }

    static double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
}
