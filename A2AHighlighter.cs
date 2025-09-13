using Autodesk.AutoCAD.DatabaseServices;
using AutodeskAutoCADApp = Autodesk.AutoCAD.ApplicationServices.Application;
using Autodesk.AutoCAD.GraphicsInterface;
using Autodesk.AutoCAD.Geometry;
using System.Runtime.Versioning;

namespace Autocad2Altium
{
    public static class A2AHighlighter
    {
        // Highlights an entity by ObjectId, returns the original color index if successful
        [SupportedOSPlatform("windows")]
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
        [SupportedOSPlatform("windows")]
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

    public static class A2ATextOverlayer
    {
        private static Dictionary<ObjectId, ObjectId> _textEntities = new Dictionary<ObjectId, ObjectId>();
        private static Dictionary<ObjectId, ObjectId> _tempTextEntities = new Dictionary<ObjectId, ObjectId>();

        [SupportedOSPlatform("windows")]
        public static void AddTextToEntity(ObjectId objectId, string text)
        {
            var doc = AutodeskAutoCADApp.DocumentManager.MdiActiveDocument;
            var db = doc?.Database;
            var ed = doc?.Editor;
            if (db == null || ed == null)
            {
                ed?.WriteMessage("\nDatabase or Editor is null.");
                return;
            }

            using (doc.LockDocument())
            {
                using (var tr = db.TransactionManager.StartTransaction())
                {
                    try
                    {
                        var ent = tr.GetObject(objectId, OpenMode.ForRead) as Entity;
                        if (ent != null)
                        {
                            Extents3d ext = ent.GeometricExtents;
                            var location = new Point3d(ext.MaxPoint.X, ext.MaxPoint.Y, ext.MaxPoint.Z);

                            // Remove old overlay if it exists
                            RemoveTextFromEntity(objectId);

                            // Create a DBText entity for the overlay with temporary impression styling
                            var dbText = new DBText();
                            dbText.Position = location;
                            dbText.TextString = text;
                            dbText.Height = 0.8; // Slightly smaller for less intrusive look
                            dbText.ColorIndex = 2; // Yellow color
                            dbText.Transparency = new Autodesk.AutoCAD.Colors.Transparency(128); // Semi-transparent
                            dbText.Linetype = "DASHED"; // Dashed line style for temporary look
                            dbText.LinetypeScale = 0.5; // Smaller dashes
                            dbText.Thickness = 0.1; // Very thin for ghost effect

                            // Add to the current space
                            var bt = tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite) as BlockTableRecord;
                            if (bt != null)
                            {
                                var textId = bt.AppendEntity(dbText);
                                tr.AddNewlyCreatedDBObject(dbText, true);
                                _textEntities[objectId] = textId;
                            }
                            tr.Commit();
                        }
                        else
                        {
                            ed?.WriteMessage("\nEntity not found for ObjectId.");
                        }
                    }
                    catch (Autodesk.AutoCAD.Runtime.Exception ex)
                    {
                        ed?.WriteMessage($"\nError adding text overlay: {ex.Message}");
                        tr.Abort();
                    }
                }
            }
        }

        [SupportedOSPlatform("windows")]
        public static void RemoveTextFromEntity(ObjectId objectId)
        {
            if (_textEntities.TryGetValue(objectId, out ObjectId textId))
            {
                var doc = AutodeskAutoCADApp.DocumentManager.MdiActiveDocument;
                var db = doc?.Database;
                var ed = doc?.Editor;
                if (db != null)
                {
                    using (doc.LockDocument())
                    {
                        using (var tr = db.TransactionManager.StartTransaction())
                        {
                            try
                            {
                                var textEnt = tr.GetObject(textId, OpenMode.ForWrite) as Entity;
                                if (textEnt != null)
                                {
                                    textEnt.Erase();
                                }
                                tr.Commit();
                            }
                            catch (Autodesk.AutoCAD.Runtime.Exception ex)
                            {
                                ed?.WriteMessage($"\nError removing text overlay: {ex.Message}");
                                tr.Abort();
                            }
                        }
                    }
                }
                _textEntities.Remove(objectId);
            }
        }

        // Alternative method for creating a more temporary-looking text impression
        [SupportedOSPlatform("windows")]
        public static void AddTemporaryTextImpression(ObjectId objectId, string text)
        {
            var doc = AutodeskAutoCADApp.DocumentManager.MdiActiveDocument;
            var db = doc?.Database;
            var ed = doc?.Editor;
            if (db == null || ed == null)
            {
                ed?.WriteMessage("\nDatabase or Editor is null.");
                return;
            }

            using (doc.LockDocument())
            {
                using (var tr = db.TransactionManager.StartTransaction())
                {
                    try
                    {
                        var ent = tr.GetObject(objectId, OpenMode.ForRead) as Entity;
                        if (ent != null)
                        {
                            Extents3d ext = ent.GeometricExtents;
                            var location = new Point3d(ext.MaxPoint.X, ext.MaxPoint.Y, ext.MaxPoint.Z);

                            // Remove old temporary text if it exists
                            RemoveTemporaryTextImpression(objectId);

                            // Create a more temporary-looking text using MText with special formatting
                            var mText = new MText();
                            mText.Location = location;
                            mText.Contents = $"\\C2;\\L{text}\\l"; // Yellow color with strikethrough for temporary look
                            mText.TextHeight = 0.6; // Smaller height
                            
                            // Set transparency and line weight for ghost effect
                            mText.Transparency = new Autodesk.AutoCAD.Colors.Transparency(150); // More transparent
                            mText.LineWeight = Autodesk.AutoCAD.DatabaseServices.LineWeight.LineWeight015; // Very thin

                            // Add to the current space
                            var bt = tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite) as BlockTableRecord;
                            if (bt != null)
                            {
                                var textId = bt.AppendEntity(mText);
                                tr.AddNewlyCreatedDBObject(mText, true);
                                _tempTextEntities[objectId] = textId;
                            }
                            tr.Commit();
                        }
                        else
                        {
                            ed?.WriteMessage("\nEntity not found for ObjectId.");
                        }
                    }
                    catch (Autodesk.AutoCAD.Runtime.Exception ex)
                    {
                        ed?.WriteMessage($"\nError adding temporary text impression: {ex.Message}");
                        tr.Abort();
                    }
                }
            }
        }

        [SupportedOSPlatform("windows")]
        public static void RemoveTemporaryTextImpression(ObjectId objectId)
        {
            if (_tempTextEntities.TryGetValue(objectId, out ObjectId textId))
            {
                var doc = AutodeskAutoCADApp.DocumentManager.MdiActiveDocument;
                var db = doc?.Database;
                var ed = doc?.Editor;
                if (db != null)
                {
                    using (doc.LockDocument())
                    {
                        using (var tr = db.TransactionManager.StartTransaction())
                        {
                            try
                            {
                                var textEnt = tr.GetObject(textId, OpenMode.ForWrite) as Entity;
                                if (textEnt != null)
                                {
                                    textEnt.Erase();
                                }
                                tr.Commit();
                            }
                            catch (Autodesk.AutoCAD.Runtime.Exception ex)
                            {
                                ed?.WriteMessage($"\nError removing temporary text impression: {ex.Message}");
                                tr.Abort();
                            }
                        }
                    }
                }
                _tempTextEntities.Remove(objectId);
            }
        }
    }
}