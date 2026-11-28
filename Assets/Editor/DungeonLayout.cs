using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class DungeonLayout
{
    public const string PlanPath = "Docs/LevelDesign/DungeonPlan.json";
    public const int Cell = 2;
    [Serializable] public class Region
    {
        public string id, title, theme;
        public int x, z, width, depth;
        public bool Contains(Vector2Int p) => p.x >= x && p.x < x + width && p.y >= z && p.y < z + depth;
        public Vector3 Center => new Vector3(x + width / 2f, 0, z + depth / 2f);
    }
    [Serializable] public class Placement
    {
        public string region, model, group;
        public float x, y, z, yaw, scale = 1;
    }
    [Serializable] public class Gate { public string id; public float x, z, yaw; public bool terminal; }
    [Serializable] public class Plan
    {
        public int version;
        public Region[] rooms, corridors;
        public Placement[] props;
        public Gate[] gates;
        public Vector3 player;
    }
    public static readonly Vector2Int[] Directions = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
    public static Plan Read()
    {
        var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(PlanPath));
        Validate(plan);
        return plan;
    }
    public static Dictionary<Vector2Int, Region> Cells(Plan plan)
    {
        var result = new Dictionary<Vector2Int, Region>();
        foreach (var r in plan.rooms.Concat(plan.corridors))
            for (int x = r.x; x < r.x + r.width; x += Cell)
                for (int z = r.z; z < r.z + r.depth; z += Cell)
                    if (!result.ContainsKey(new Vector2Int(x,z))) result.Add(new Vector2Int(x,z), r);
        return result;
    }
    public static void Validate(Plan plan)
    {
        if (plan == null || plan.version != 1 || plan.rooms.Length < 6) throw new InvalidOperationException("Planta ausente/invalida.");
        foreach (var r in plan.rooms.Concat(plan.corridors))
            if (r.width <= 0 || r.depth <= 0 || r.x % Cell != 0 || r.z % Cell != 0 || r.width % Cell != 0 || r.depth % Cell != 0)
                throw new InvalidOperationException("Regiao fora da grade KayKit de 2m: " + r.id);
        var cells = Cells(plan);
        var reached = new HashSet<Vector2Int>(); var queue = new Queue<Vector2Int>();
        var start = new Vector2Int(Mathf.FloorToInt(plan.player.x / Cell)*Cell, Mathf.FloorToInt(plan.player.z / Cell)*Cell);
        if (!cells.ContainsKey(start)) throw new InvalidOperationException("Spawn do jogador fora da planta.");
        reached.Add(start); queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var direction in Directions)
            {
                var next = current + direction * Cell;
                if (cells.ContainsKey(next) && reached.Add(next)) queue.Enqueue(next);
            }
        }
        if (reached.Count != cells.Count) throw new InvalidOperationException("Planta tem areas desconectadas.");
        foreach (var p in plan.props)
        {
            var cell = new Vector2Int(Mathf.FloorToInt(p.x/Cell)*Cell, Mathf.FloorToInt(p.z/Cell)*Cell);
            if (!cells.ContainsKey(cell)) throw new InvalidOperationException("Decoracao fora da planta: " + p.model);
        }
    }

    public static Vector3[] Spawns(Plan plan)
    {
        var cells = Cells(plan);
        return cells.Keys.Where(p => (p.x % 4 == 0 && p.y % 4 == 0 || cells[p].theme == "corridor" && (p.x % 4 == 0 || p.y % 4 == 0))
                && Directions.All(d => cells.ContainsKey(p + d * Cell)))
            .OrderBy(p => p.y).ThenBy(p => p.x).Select(p => new Vector3(p.x+1,0.06f,p.y+1)).ToArray();
    }

    [MenuItem("Tools/Underdog/Dungeon/2 - Validate and Export Floor Plan")]
    public static void Export()
    {
        var p = Read(); var cells = Cells(p); var spawns = Spawns(p);
        var b = new StringBuilder();
        b.AppendLine("<svg xmlns='http://www.w3.org/2000/svg' width='1240' height='1100' viewBox='0 0 1240 1100'>");
        b.AppendLine("<rect width='1240' height='1100' fill='#11151f'/><style>text{font-family:Segoe UI,Arial;fill:#e5dac0}.small{font-size:12px}.label{font-size:15px;font-weight:bold}</style>");
        b.AppendLine("<text x='60' y='42' font-size='25'>UNDERDOG 3D · MASMORRA DA GUARNIÇÃO</text><text x='60' y='68' class='small'>Planta v1 · grade 2m · norte ↑ · sete salas · corredores 6m · sem sorteio</text>");
        Func<float,float> X = n => 70+(n+38)*13;
        Func<float,float> Z = n => 100+(40-n)*13;
        foreach (var c in p.corridors) Rect(c,"#343d4b",X,Z,b);
        var colors = new[]{"#54594e","#5b4d40","#485c68","#635841","#4d4169","#414d4b","#635440"};
        for (int i=0;i<p.rooms.Length;i++) Rect(p.rooms[i],colors[i%colors.Length],X,Z,b);
        foreach (var c in cells)
            foreach (var d in Directions)
                if (!cells.ContainsKey(c.Key+d*Cell))
                {
                    float x=c.Key.x, z=c.Key.y;
                    var a=d.x==1?new Vector2(x+2,z):d.x==-1?new Vector2(x,z):d.y==1?new Vector2(x,z+2):new Vector2(x,z);
                    var v=d.x!=0?new Vector2(0,2):new Vector2(2,0);
                    b.AppendLine($"<path d='M{F(X(a.x))},{F(Z(a.y))} L{F(X(a.x+v.x))},{F(Z(a.y+v.y))}' stroke='#a89b7c' stroke-width='3'/>");
                }
        foreach (var item in p.props)
            b.AppendLine($"<circle cx='{F(X(item.x))}' cy='{F(Z(item.z))}' r='{(item.group=="Architecture"?7:4)}' fill='#c0a369'><title>{item.model}</title></circle>");
        foreach (var v in spawns) b.AppendLine($"<circle cx='{F(X(v.x))}' cy='{F(Z(v.z))}' r='2.5' fill='#6bc8c2'/>");
        foreach(var g in p.gates)
            b.AppendLine($"<path d='M{F(X(g.x)-(g.yaw==0?35:0))},{F(Z(g.z)-(g.yaw==0?0:35))} l{(g.yaw==0?70:0)},{(g.yaw==0?0:70)}' stroke='{(g.terminal?"#f2ba58":"#d2bd9b")}' stroke-width='6'><title>{g.id}</title></path>");
        foreach(var r in p.rooms)
        {
            b.AppendLine($"<text x='{F(X(r.Center.x))}' y='{F(Z(r.Center.z)-7)}' text-anchor='middle' class='label'>{r.id} · {r.title}</text>");
            b.AppendLine($"<text x='{F(X(r.Center.x))}' y='{F(Z(r.Center.z)+13)}' text-anchor='middle' class='small'>{r.width} × {r.depth} m</text>");
        }
        b.AppendLine($"<circle cx='{F(X(p.player.x))}' cy='{F(Z(p.player.z))}' r='8' fill='#91d589'/><text x='{F(X(p.player.x)+13)}' y='{F(Z(p.player.z)+5)}' class='small'>JOGADOR</text>");
        b.AppendLine("<text x='60' y='1045' class='small'>Verde: jogador · ciano: candidatos a spawn (filtrados no bake) · ocre: decoração/colunas · dourado: porta final</text><text x='60' y='1070' class='small'>Rotas: Entrada → Guarnição → Salão central → Cripta / Ritual → Salão final. Depósito oferece uma rota alternativa a leste.</text></svg>");
        Directory.CreateDirectory(DungeonAssetCatalog.DirectoryPath);
        File.WriteAllText(DungeonAssetCatalog.DirectoryPath+"/DungeonPlan.svg",b.ToString());
        Debug.Log($"Planta validada: {cells.Count} celulas conectadas; {spawns.Length} candidatos de spawn; SVG exportado antes da construcao.");
    }
    static string F(float n) => n.ToString("0.##",CultureInfo.InvariantCulture);
    static void Rect(Region r,string color,Func<float,float> x,Func<float,float> z,StringBuilder b) =>
        b.AppendLine($"<rect x='{F(x(r.x))}' y='{F(z(r.z+r.depth))}' width='{r.width*13}' height='{r.depth*13}' fill='{color}'/>");
}
