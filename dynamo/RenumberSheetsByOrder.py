# Dynamo Python Script node (CPython3, Revit 2023+)
# IN[0] = sheets in the wanted order (e.g. from a sorted Sheet list)
# IN[1] = prefix, e.g. "A-"
# IN[2] = first number, e.g. 101
# Renumbers in two passes so a new number never clashes with one still in use
# (Revit refuses duplicate sheet numbers). OUT = one line per sheet: old -> new.
import clr
clr.AddReference("RevitServices")
from RevitServices.Persistence import DocumentManager
from RevitServices.Transactions import TransactionManager
clr.AddReference("RevitNodes")
import Revit
clr.ImportExtensions(Revit.Elements)

doc = DocumentManager.Instance.CurrentDBDocument
sheets = UnwrapElement(IN[0] if isinstance(IN[0], list) else [IN[0]])
prefix, start = IN[1], int(IN[2])

TransactionManager.Instance.EnsureInTransaction(doc)
old = [s.SheetNumber for s in sheets]
for i, s in enumerate(sheets):          # pass 1: temporary unique numbers
    s.SheetNumber = "~tmp~{}".format(i)
for i, s in enumerate(sheets):          # pass 2: the final numbers
    s.SheetNumber = "{}{:03d}".format(prefix, start + i)
TransactionManager.Instance.TransactionTaskDone()

OUT = ["{} -> {}".format(o, s.SheetNumber) for o, s in zip(old, sheets)]
