using Autodesk.AutoCAD.DatabaseServices;
using AutodeskAutoCADApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace Autocad2Altium
{
    public static class A2AHighlighter
    {
        // Highlights an entity by ObjectId, returns the original color index if successful
        public static short? Highlight(ObjectId objectId, short highlightColorIndex = 2)
        {
            var doc = AutodeskAutoCADApp.DocumentManager.MdiActiveDocument;
            var db = doc?.Database;
            var ed = doc?.Editor;
            if (db == null || ed == null)
            {
                ed?.WriteMessage("\n[HighlightRectangle] Database or Editor is null.");
                return null;
            }
            ed.WriteMessage($"\n[HighlightRectangle] Attempting to highlight ObjectId: {objectId}");
            short? originalColor = null;
            using (doc.LockDocument())
            {
                using (var tr = db.TransactionManager.StartTransaction())
                {
                    var ent = tr.GetObject(objectId, OpenMode.ForWrite) as Entity;
                    if (ent != null)
                    {
                        ed.WriteMessage($"\n[HighlightRectangle] Found entity. Current ColorIndex: {ent.ColorIndex}");
                        originalColor = (short?)ent.ColorIndex;
                        ent.ColorIndex = highlightColorIndex; // Highlight color
                        ed.WriteMessage($"\n[HighlightRectangle] Color set to {highlightColorIndex}.");
                    }
                    else
                    {
                        ed.WriteMessage("\n[HighlightRectangle] Entity not found for ObjectId.");
                    }
                    tr.Commit();
                }
            }
            AutodeskAutoCADApp.UpdateScreen();
            return originalColor;
        }

        // Restores the color of a previously highlighted entity
        public static void RemoveHighlight(ObjectId? objectId, short? originalColor)
        {
            if (!objectId.HasValue || !originalColor.HasValue) return;
            var doc = AutodeskAutoCADApp.DocumentManager.MdiActiveDocument;
            var ed = doc?.Editor;
            var db = doc?.Database;
            if (db == null)
            {
                ed?.WriteMessage("\n[RemoveHighlight] Database is null.");
                return;
            }
            using (doc.LockDocument())
            {
                using (var tr = db.TransactionManager.StartTransaction())
                {
                    var ent = tr.GetObject(objectId.Value, OpenMode.ForWrite) as Entity;
                    if (ent != null)
                    {
                        ed?.WriteMessage($"\n[RemoveHighlight] Restoring ColorIndex to {originalColor.Value} for ObjectId: {objectId.Value}");
                        ent.ColorIndex = originalColor.Value;
                    }
                    else
                    {
                        ed?.WriteMessage("\n[RemoveHighlight] Entity not found for ObjectId.");
                    }
                    tr.Commit();
                }
            }
            AutodeskAutoCADApp.UpdateScreen();
        }
    }
}