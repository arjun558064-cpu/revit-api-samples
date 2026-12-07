using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RevitApiSamples;

/// <summary>
/// Dimensions every set of parallel straight grids in the active plan view: one continuous dimension
/// string per direction, placed just outside the grids. The dimension is built from the grids' own
/// references, so it stays live when a grid moves. After placing, each string is read back and checked.
/// </summary>
[Transaction(TransactionMode.Manual)]
public class DimensionGrids : IExternalCommand
{
    private const double Offset = 3.0; // feet beyond the last grid end (Revit's internal unit)

    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        Document doc = data.Application.ActiveUIDocument.Document;
        View view = doc.ActiveView;
        if (view.ViewType is not (ViewType.FloorPlan or ViewType.CeilingPlan or ViewType.EngineeringPlan))
        {
            message = "Open a plan view first.";
            return Result.Cancelled;
        }

        List<Grid> grids = new FilteredElementCollector(doc, view.Id).OfClass(typeof(Grid)).Cast<Grid>()
            .Where(g => g.Curve is Line).ToList();

        // group by direction: grids whose lines are parallel belong to one string
        var groups = new List<List<Grid>>();
        foreach (Grid g in grids)
        {
            XYZ d = ((Line)g.Curve).Direction;
            List<Grid>? home = groups.FirstOrDefault(gr => ((Line)gr[0].Curve).Direction.CrossProduct(d).GetLength() < 1e-6);
            if (home is null) groups.Add(new List<Grid> { g }); else home.Add(g);
        }

        int made = 0;
        var notes = new List<string>();
        using var t = new Transaction(doc, "Dimension grids");
        t.Start();
        foreach (List<Grid> set in groups.Where(s => s.Count >= 2))
        {
            Line first = (Line)set[0].Curve;
            XYZ along = first.Direction;
            XYZ across = XYZ.BasisZ.CrossProduct(along).Normalize();

            // order the grids across the string, then run the dimension line past their far ends
            List<Grid> ordered = set.OrderBy(g => ((Line)g.Curve).Origin.DotProduct(across)).ToList();
            double far = set.Max(g => Math.Max(g.Curve.GetEndPoint(0).DotProduct(along), g.Curve.GetEndPoint(1).DotProduct(along))) + Offset;
            XYZ p0 = ((Line)ordered[0].Curve).Origin, p1 = ((Line)ordered[^1].Curve).Origin;
            XYZ a = p0 + along * (far - p0.DotProduct(along));
            XYZ b = p1 + along * (far - p1.DotProduct(along));

            var refs = new ReferenceArray();
            foreach (Grid g in ordered) refs.Append(new Reference(g));

            Dimension dim = doc.Create.NewDimension(view, Line.CreateBound(a, b), refs);

            // read back: a string over N grids must have N-1 segments
            int segments = dim.NumberOfSegments == 0 ? 1 : dim.NumberOfSegments;
            if (segments != ordered.Count - 1)
                notes.Add($"{ordered.Count} grids gave {segments} segments: check for grids at the same position.");
            made++;
        }
        t.Commit();

        TaskDialog.Show("Dimension grids", $"{made} dimension string(s) over {grids.Count} grids." +
            (notes.Count > 0 ? "\n\n" + string.Join("\n", notes) : ""));
        return Result.Succeeded;
    }
}
