using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class CourtyardLayout
{
    public const string PlanPath="Docs/LevelDesign/CourtyardPlan.json";
    public static DungeonLayout.Plan Read()
    {
        var plan=JsonUtility.FromJson<DungeonLayout.Plan>(File.ReadAllText(PlanPath));
        DungeonLayout.Validate(plan);return plan;
    }
    [MenuItem("Tools/Underdog/Progression/1 - Export Open Map Plan")]
    public static void Export()
    {
        var plan=Read();var cells=DungeonLayout.Cells(plan);
        var catalog=JsonUtility.FromJson<DungeonAssetCatalog.Catalog>(File.ReadAllText("Docs/LevelDesign/KayKitCatalog.json"));
        var names=plan.props.Select(p=>p.model).Concat(new[]{"floor_tile_large","floor_tile_small","floor_tile_small_broken_A","floor_tile_small_broken_B",
            "floor_tile_big_grate","floor_tile_small_decorated","floor_dirt_large","floor_dirt_small_A","floor_wood_large_dark","floor_wood_small_dark",
            "wall","wall_cracked","wall_half","wall_corner_small","wall_doorway_sides","torch_mounted"}).Distinct().ToArray();
        foreach(var name in names)
        {
            var entry=catalog.entries.Single(e=>e.name==name);
            if(AssetDatabase.GUIDToAssetPath(entry.guid)!=entry.path)throw new System.InvalidOperationException("Reexporte catalogo: "+name);
        }
        string N(float v)=>v.ToString("0.##",CultureInfo.InvariantCulture);
        float X(float x)=>70+(x+30)*13;
        float Y(float z)=>90+(26-z)*13;
        var svg=new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='950' height='910' viewBox='0 0 950 910'><rect width='950' height='910' fill='#101621'/><style>text{font-family:Segoe UI,Arial;fill:#e5dac0}</style><text x='45' y='36' font-size='24'>UNDERDOG 3D · PÁTIO DAS RUÍNAS</text><text x='45' y='62' font-size='14'>60 × 52m · centro 32 × 28m · norte ↑ · grade 2m · planta determinística</text>");
        var colors=new[]{"#514f43","#425a60","#5e4a3b","#494367","#454b48","#63563e"};
        for(int i=0;i<plan.rooms.Length;i++)
        {
            var r=plan.rooms[i];svg.Append($"<rect x='{N(X(r.x))}' y='{N(Y(r.z+r.depth))}' width='{r.width*13}' height='{r.depth*13}' fill='{colors[i]}' stroke='#9b875f'/>");
            svg.Append($"<text x='{N(X(r.Center.x))}' y='{N(Y(r.Center.z))}' text-anchor='middle' font-size='13'>{r.id} · {System.Security.SecurityElement.Escape(r.title)}</text><text x='{N(X(r.Center.x))}' y='{N(Y(r.Center.z)+18)}' text-anchor='middle' font-size='12'>{r.width} × {r.depth}m</text>");
        }
        foreach(var p in plan.props)svg.Append($"<circle cx='{N(X(p.x))}' cy='{N(Y(p.z))}' r='6' fill='#cfb474'><title>{p.model}</title></circle>");
        foreach(var p in DungeonLayout.Spawns(plan))svg.Append($"<circle cx='{N(X(p.x))}' cy='{N(Y(p.z))}' r='2' fill='#6bc8c2'/>");
        svg.Append($"<circle cx='{N(X(plan.player.x))}' cy='{N(Y(plan.player.z))}' r='7' fill='#91c77a'/><text x='45' y='825' font-size='15'>Verde: chegada · dourado: arquitetura/props · turquesa: candidatos de spawn</text><text x='45' y='850' font-size='14'>Conexões sem paredes internas: P1↔P2 (20m); P2↔P3/P4 (28m); P2↔P5 (24m).</text><text x='45' y='875' font-size='14'>P6 reconecta P3↔P5 (8m). Sem portas internas, telhados ou corredores estreitos.</text></svg>");
        File.WriteAllText("Docs/LevelDesign/CourtyardPlan.svg",svg.ToString());
        var report=new StringBuilder("# Módulos do Pátio das Ruínas\n\nCatalogados e resolvidos via AssetDatabase antes da geração. Bounds em metros.\n\n| Modelo | Caminho | Dimensões X/Y/Z |\n|---|---|---|\n");
        foreach(var name in names.OrderBy(n=>n)) {var e=catalog.entries.Single(v=>v.name==name);report.AppendLine($"| {name} | {e.path} | {N(e.size.x)} / {N(e.size.y)} / {N(e.size.z)} |");}
        File.WriteAllText("Docs/LevelDesign/CourtyardAssets.md",report.ToString());
        Debug.Log("PASS Courtyard plan: "+cells.Count+" celulas conectadas; "+names.Length+" modelos reais; SVG/catalogo exportados antes da cena.");
    }
}
