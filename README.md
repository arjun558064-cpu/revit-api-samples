# Revit API samples — T.D. Arjun

Short, readable samples of how I write Revit automation: C# Revit API, Dynamo Python and pyRevit.
They are written for this repository to show the approach; my production add-ins (Relievo for Revit, AutoCAD,
Rhino and Tekla) are closed source. Screen recordings of those tools on real projects:
**https://td-arjun.relievo.workers.dev/hjz3k0q2me1ow8**

## What is here

| Sample | Language | What it does |
|---|---|---|
| [SheetsFromViews](src/RevitApiSamples/SheetsFromViews.cs) | C# | One sheet per selected view, numbered in the next free `A-###`, view placed at the sheet centre. Views that cannot be placed are reported. |
| [DimensionGrids](src/RevitApiSamples/DimensionGrids.cs) | C# | One continuous dimension string per set of parallel grids in a plan, built from the grids' own references, then read back and checked. |
| [ParametersFromCsv](src/RevitApiSamples/ParametersFromCsv.cs) | C# | Fills parameters from `Mark,Parameter,Value` rows: read → validate → preview with every refused row and its reason → confirm → write. |
| [RenumberSheetsByOrder](dynamo/RenumberSheetsByOrder.py) | Dynamo Python | Renumbers sheets in a given order in two passes, so no number ever clashes mid-run. |
| [RoomsWithoutTag](pyrevit/RoomsWithoutTag.pushbutton/script.py) | pyRevit | Lists and selects placed rooms with no tag in the active view; unplaced rooms reported apart. |

## How I build these

- **One transaction per command**, so the whole run is one Ctrl+Z.
- **Preview before writing** when a run changes data, and **no silent skip**: every row or element that is not
  done is reported with the reason.
- **Read back what was written** (dimension segments, written values) instead of trusting the call.
- **Index once, look up many** (elements by Mark in a dictionary, not a model search per row).

## Build

```
dotnet build src/RevitApiSamples -c Release -p:RevitDir="C:\Program Files\Autodesk\Revit 2026"
```
Targets .NET 8 (Revit 2025–2027). Copy `RevitApiSamples.dll` and `RevitApiSamples.addin` to
`%APPDATA%\Autodesk\Revit\Addins\2026\`.

## Contact

T.D. Arjun · BIM Automation Specialist · Dubai · [LinkedIn](https://linkedin.com/in/CONTACTARJUNBIMARCHITECT)
