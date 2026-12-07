# -*- coding: utf-8 -*-
"""Lists placed rooms that have no tag in the active view, and selects them.
Unplaced and unenclosed rooms are reported separately, never silently dropped."""
from pyrevit import revit, DB, forms, script

doc, view = revit.doc, revit.active_view
out = script.get_output()

rooms = DB.FilteredElementCollector(doc, view.Id).OfCategory(DB.BuiltInCategory.OST_Rooms).ToElements()
tagged = set(t.Room.Id for t in DB.FilteredElementCollector(doc, view.Id)
             .OfCategory(DB.BuiltInCategory.OST_RoomTags).ToElements() if t.Room)

untagged, odd = [], []
for r in rooms:
    if r.Area <= 0:
        odd.append(r)            # not placed or not enclosed
    elif r.Id not in tagged:
        untagged.append(r)

out.print_md("## Rooms without a tag in *{}*".format(view.Name))
for r in untagged:
    out.print_md("- {} {} {}".format(out.linkify(r.Id), r.Number, r.get_Parameter(DB.BuiltInParameter.ROOM_NAME).AsString()))
if odd:
    out.print_md("**{} room(s) not placed or not enclosed** (no area, cannot be tagged):".format(len(odd)))
    for r in odd:
        out.print_md("- {} {}".format(out.linkify(r.Id), r.Number))

if untagged:
    revit.get_selection().set_to([r.Id for r in untagged])
else:
    forms.alert("Every placed room in this view is tagged.")
