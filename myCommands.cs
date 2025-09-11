using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

using Autodesk.AutoCAD.Windows; // For PaletteSet
using System.Windows.Forms; // For UserControl

[assembly: CommandClass(typeof(ExamplePlugin.MyCommands))]
[assembly: ExtensionApplication(typeof(ExamplePlugin.PluginExtension))]

namespace ExamplePlugin
{


    public class MyCommands
    {

        // Command to select rectangles and list their center and dimensions
        [CommandMethod("MyGroup", "ListRectCenters", "ListRectCentersLocal", CommandFlags.Modal)]
        public void ListRectCenters()
        {
            Document doc = AcadApp.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;
            Database db = doc.Database;
            // Prompt for selection
            PromptSelectionOptions opts = new PromptSelectionOptions();
            opts.MessageForAdding = "Select rectangles (closed polylines with 4 vertices): ";
            PromptSelectionResult res = ed.GetSelection(opts);
            if (res.Status != PromptStatus.OK)
            {
                ed.WriteMessage("\nNo entities selected.");
                return;
            }
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                foreach (SelectedObject selObj in res.Value)
                {
                    if (selObj == null) continue;
                    Entity ent = tr.GetObject(selObj.ObjectId, OpenMode.ForRead) as Entity;
                    if (ent is Polyline pline && pline.Closed && pline.NumberOfVertices == 4)
                    {
                        // Check for rectangle (right angles)
                        bool isRectangle = true;
                        for (int i = 0; i < 4; i++)
                        {
                            var pt1 = pline.GetPoint3dAt(i);
                            var pt2 = pline.GetPoint3dAt((i + 1) % 4);
                            var pt3 = pline.GetPoint3dAt((i + 2) % 4);
                            var v1 = pt2 - pt1;
                            var v2 = pt3 - pt2;
                            if (Math.Abs(v1.DotProduct(v2)) > 1e-6)
                            {
                                isRectangle = false;
                                break;
                            }
                        }
                        if (isRectangle)
                        {
                            // Get bounding box
                            Extents3d ext = pline.GeometricExtents;
                            var min = ext.MinPoint;
                            var max = ext.MaxPoint;
                            var center = new Autodesk.AutoCAD.Geometry.Point3d(
                                (min.X + max.X) / 2,
                                (min.Y + max.Y) / 2,
                                (min.Z + max.Z) / 2);
                            double width = Math.Abs(max.X - min.X);
                            double height = Math.Abs(max.Y - min.Y);
                            ed.WriteMessage($"\nRectangle: Center=({center.X:F3}, {center.Y:F3}), Width={width:F3}, Height={height:F3}");
                            PaletteManager.AddRectangleToTable(center.X, center.Y, width, height, selObj.ObjectId);
                        }
                    }
                }
            }
        }

        // Command to show a dockable pane (palette) on the right
        [CommandMethod("MyGroup", "ShowMyPane", "ShowMyPaneLocal", CommandFlags.Modal)]
        public void ShowMyPane()
        {
            PaletteManager.EnsurePaletteVisible();
        }
    }
}
