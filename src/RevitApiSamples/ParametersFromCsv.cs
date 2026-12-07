using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RevitApiSamples;

/// <summary>
/// Fills instance parameters from a CSV file: Mark,Parameter,Value per row.
/// Reads and checks every row first (preview), shows what will change and what is refused with the
/// reason, and only writes after the user confirms. One transaction, so one Ctrl+Z.
/// </summary>
[Transaction(TransactionMode.Manual)]
public class ParametersFromCsv : IExternalCommand
{
    private record Row(int Line, string Mark, string Parameter, string Value);
    private record Planned(Parameter Target, string Value, Row Source);

    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        Document doc = data.Application.ActiveUIDocument.Document;

        var dialog = new FileOpenDialog("CSV files (*.csv)|*.csv");
        if (dialog.Show() != ItemSelectionDialogResult.Confirmed) return Result.Cancelled;
        string path = ModelPathUtils.ConvertModelPathToUserVisiblePath(dialog.GetSelectedModelPath());

        // 1. read
        List<Row> rows = File.ReadAllLines(path).Skip(1) // header
            .Select((text, i) => (text, line: i + 2))
            .Where(x => !string.IsNullOrWhiteSpace(x.text))
            .Select(x => (c: x.text.Split(','), x.line))
            .Select(x => new Row(x.line, Cell(x.c, 0), Cell(x.c, 1), Cell(x.c, 2)))
            .ToList();

        // index elements by Mark once, instead of searching the model per row
        var byMark = new FilteredElementCollector(doc).WhereElementIsNotElementType()
            .Select(e => (e, mark: e.get_Parameter(BuiltInParameter.ALL_MODEL_MARK)?.AsString()))
            .Where(x => !string.IsNullOrEmpty(x.mark))
            .GroupBy(x => x.mark!).ToDictionary(g => g.Key, g => g.Select(x => x.e).ToList());

        // 2. validate: every row ends up planned or refused with a reason
        var planned = new List<Planned>();
        var refused = new List<string>();
        foreach (Row r in rows)
        {
            if (!byMark.TryGetValue(r.Mark, out List<Element>? found)) { refused.Add($"line {r.Line}: no element with Mark '{r.Mark}'"); continue; }
            if (found.Count > 1) { refused.Add($"line {r.Line}: Mark '{r.Mark}' is on {found.Count} elements"); continue; }
            Parameter? p = found[0].LookupParameter(r.Parameter);
            if (p is null) { refused.Add($"line {r.Line}: '{r.Mark}' has no parameter '{r.Parameter}'"); continue; }
            if (p.IsReadOnly) { refused.Add($"line {r.Line}: '{r.Parameter}' is read-only"); continue; }
            if (p.StorageType == StorageType.ElementId) { refused.Add($"line {r.Line}: '{r.Parameter}' holds an element, not a value"); continue; }
            if (p.StorageType == StorageType.Integer && !int.TryParse(r.Value, out _))
            { refused.Add($"line {r.Line}: '{r.Value}' is not a whole number for '{r.Parameter}'"); continue; }
            // Double values may carry units ("1200 mm"); SetValueString checks them at write time.
            planned.Add(new Planned(p, r.Value, r));
        }

        // 3. preview and confirm
        var preview = new StringBuilder($"{planned.Count} value(s) will be written, {refused.Count} refused.\n");
        foreach (string s in refused.Take(15)) preview.AppendLine(s);
        if (refused.Count > 15) preview.AppendLine($"... and {refused.Count - 15} more");
        if (planned.Count == 0) { TaskDialog.Show("Parameters from CSV", preview.ToString()); return Result.Cancelled; }
        if (TaskDialog.Show("Parameters from CSV", preview + "\nWrite now?", TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No) != TaskDialogResult.Yes)
            return Result.Cancelled;

        // 4. write, then report what Revit itself refused
        int written = 0;
        using var t = new Transaction(doc, "Parameters from CSV");
        t.Start();
        foreach (Planned w in planned)
        {
            bool ok = w.Target.StorageType switch
            {
                StorageType.String => w.Target.Set(w.Value),
                StorageType.Integer => w.Target.Set(int.Parse(w.Value)),
                StorageType.Double => w.Target.SetValueString(w.Value), // uses the project's display units
                _ => false,
            };
            if (ok) written++; else refused.Add($"line {w.Source.Line}: Revit refused '{w.Value}' for '{w.Source.Parameter}'");
        }
        t.Commit();

        TaskDialog.Show("Parameters from CSV", $"{written} written, {refused.Count} refused.");
        return Result.Succeeded;
    }

    private static string Cell(string[] cells, int i) => i < cells.Length ? cells[i].Trim() : "";
}
