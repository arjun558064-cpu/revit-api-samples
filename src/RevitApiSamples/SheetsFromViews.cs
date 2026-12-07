using System.Collections.Generic;
using System.Linq;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RevitApiSamples;

/// <summary>
/// One sheet per selected view: creates the sheet with the first title block in the project,
/// names it after the view and places the view at the sheet centre. One transaction, so one Ctrl+Z.
/// Views that cannot go on a sheet (already placed, templates, schedules) are reported, never skipped silently.
/// </summary>
[Transaction(TransactionMode.Manual)]
public class SheetsFromViews : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        UIDocument uidoc = data.Application.ActiveUIDocument;
        Document doc = uidoc.Document;

        List<View> views = uidoc.Selection.GetElementIds()
            .Select(doc.GetElement).OfType<View>()
            .Where(v => v is not ViewSheet)
            .ToList();
        if (views.Count == 0)
        {
            message = "Select one or more views in the Project Browser first.";
            return Result.Cancelled;
        }

        ElementId titleBlock = new FilteredElementCollector(doc)
            .OfCategory(BuiltInCategory.OST_TitleBlocks)
            .WhereElementIsElementType()
            .FirstElementId();
        if (titleBlock == ElementId.InvalidElementId)
        {
            message = "The project has no title block family loaded.";
            return Result.Failed;
        }

        var report = new StringBuilder();
        int made = 0;
        int number = NextSheetNumber(doc);

        using var t = new Transaction(doc, "Sheets from views");
        t.Start();
        foreach (View view in views)
        {
            ViewSheet sheet = ViewSheet.Create(doc, titleBlock);
            if (!Viewport.CanAddViewToSheet(doc, sheet.Id, view.Id))
            {
                doc.Delete(sheet.Id); // the sheet this run just made, nothing else
                report.AppendLine($"Skipped '{view.Name}': already on a sheet, or this view type cannot be placed.");
                continue;
            }

            sheet.SheetNumber = $"A-{number++:000}";
            sheet.Name = view.Name;

            BoundingBoxUV outline = sheet.Outline;
            var centre = new XYZ((outline.Min.U + outline.Max.U) / 2, (outline.Min.V + outline.Max.V) / 2, 0);
            Viewport.Create(doc, sheet.Id, view.Id, centre);
            made++;
        }
        t.Commit();

        TaskDialog.Show("Sheets from views", $"{made} of {views.Count} sheets made.\n\n{report}");
        return Result.Succeeded;
    }

    // Next free number in the A-### series, so a second run never collides with the first.
    private static int NextSheetNumber(Document doc)
    {
        var used = new FilteredElementCollector(doc).OfClass(typeof(ViewSheet)).Cast<ViewSheet>()
            .Select(s => s.SheetNumber)
            .Where(n => n.StartsWith("A-") && int.TryParse(n.Substring(2), out _))
            .Select(n => int.Parse(n.Substring(2)));
        return used.DefaultIfEmpty(0).Max() + 1;
    }
}
