// Uso: dotnet run > ids.txt; python ../arena.py ids.txt
using System; using System.Linq; using System.Collections.Generic; using Deadlock.Core;
var l = Levels.Get(0);
Console.WriteLine($"level {l.Id} solids {l.Solids.Count} props {l.Props.Count} lights {l.Lights.Count} bounds {l.BoundsMin.X},{l.BoundsMin.Z} {l.BoundsMax.X},{l.BoundsMax.Z}");
Console.WriteLine("PROPS " + string.Join(" ", l.Props.GroupBy(p=>p.Id).OrderBy(g=>g.Key).Select(g=>$"{g.Key}:{g.Count()}:{g.Min(p=>p.Scale)}-{g.Max(p=>p.Scale)}")));
Console.WriteLine("MATS " + string.Join(" ", l.Solids.Where(s=>s.Visible).GroupBy(s=>s.Mat).OrderBy(g=>g.Key).Select(g=>$"{g.Key}:{g.Count()}")));
Console.WriteLine("DOORS " + string.Join(" ", l.Fixtures.Doors.Select(d=>$"{d.Kind}/{d.Style}:{d.W}x{d.H}").Distinct()));
Console.WriteLine($"panes {l.Fixtures.Panes.Count} vehicles {l.Fixtures.Vehicles.Count} belts {l.Fixtures.Belts.Count} pickups " + string.Join(" ", l.Pickups.Select(p=>p.Kind).Distinct()));
foreach (var v in l.Fixtures.Vehicles) Console.WriteLine("veh " + l.Props[v.Prop].Id);
