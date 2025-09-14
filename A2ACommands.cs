using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

using Autodesk.AutoCAD.Windows;
using System.Runtime.Versioning;
using System.Windows.Forms;
using OriginalCircuit.AltiumSharp.Records;


[assembly: CommandClass(typeof(Autocad2Altium.A2ACommands))]
[assembly: ExtensionApplication(typeof(Autocad2Altium.A2APluginExtension))]

namespace Autocad2Altium
{


    public class A2ACommands
    {
        [CommandMethod("Pads", "AddPads", CommandFlags.Modal)]
        [SupportedOSPlatform("windows")]
        public void AddPads()
        {
            Document doc = AcadApp.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;
            Database db = doc.Database;
            
            // Prompt for layer selection
            PromptStringOptions layerOptions = new PromptStringOptions("\nSelect pad layer [Top/Bottom/Multi] <T>: ");
            layerOptions.AllowSpaces = false;
            layerOptions.DefaultValue = "T";
            PromptResult layerResult = ed.GetString(layerOptions);
            if (layerResult.Status != PromptStatus.OK)
                return;
                
            string layerChoice = layerResult.StringResult.ToUpper();
            PcbPadTemplate padTemplate;
            string layerName;
            
            switch (layerChoice)
            {
                case "T":
                case "TOP":
                    padTemplate = PcbPadTemplate.SmtTop;
                    layerName = "Top";
                    break;
                case "B":
                case "BOTTOM":
                    padTemplate = PcbPadTemplate.SmtBottom;
                    layerName = "Bottom";
                    break;
                case "M":
                case "MULTI":
                case "MULTILAYER":
                    padTemplate = PcbPadTemplate.Tht;
                    layerName = "Multi";
                    break;
                default:
                    ed.WriteMessage("\nInvalid choice. Using Top layer.");
                    padTemplate = PcbPadTemplate.SmtTop;
                    layerName = "Top";
                    break;
            }
            
            PromptSelectionOptions opts = new PromptSelectionOptions();
            opts.MessageForAdding = "Select rectangles (closed polylines with 4 vertices): ";
            PromptSelectionResult res = ed.GetSelection(opts);
            if (res.Status != PromptStatus.OK)
                return;
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                foreach (SelectedObject selObj in res.Value)
                {
                    if (selObj == null) continue;
                    Entity? ent = tr.GetObject(selObj.ObjectId, OpenMode.ForRead) as Entity;
                    if (ent is Polyline pline && pline.Closed && pline.NumberOfVertices == 4)
                    {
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
                            Extents3d ext = pline.GeometricExtents;
                            var min = ext.MinPoint;
                            var max = ext.MaxPoint;
                            var center = new Autodesk.AutoCAD.Geometry.Point3d(
                                (min.X + max.X) / 2,
                                (min.Y + max.Y) / 2,
                                (min.Z + max.Z) / 2);
                            double width = Math.Abs(max.X - min.X);
                            double height = Math.Abs(max.Y - min.Y);
                            A2ATableManager.AddRectangleToTable(center.X, center.Y, width, height, selObj.ObjectId, padTemplate, layerName);
                        }
                    }
                }
            }
        }

        [CommandMethod("MountingHoles", "AddMountingHoles", CommandFlags.Modal)]
        [SupportedOSPlatform("windows")]
        public void AddMountingHoles()
        {
            Document doc = AcadApp.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;
            Database db = doc.Database;
            PromptSelectionOptions opts = new PromptSelectionOptions();
            opts.MessageForAdding = "Select circles: ";
            PromptSelectionResult res = ed.GetSelection(opts);
            if (res.Status != PromptStatus.OK)
                return;
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                foreach (SelectedObject selObj in res.Value)
                {
                    if (selObj == null) continue;
                    Entity? ent = tr.GetObject(selObj.ObjectId, OpenMode.ForRead) as Entity;
                    if (ent is Circle circle)
                    {
                        var center = circle.Center;
                        double radius = circle.Radius;
                        double diameter = radius * 2; // Convert radius to diameter for size
                        A2ATableManager.AddMountingHoleToTable(center.X, center.Y, diameter, selObj.ObjectId);
                    }
                }
            }
        }

        [CommandMethod("EdgeCuts", "AddEdgeCuts", CommandFlags.Modal)]
        [SupportedOSPlatform("windows")]
        public void AddEdgeCuts()
        {
            Document doc = AcadApp.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;
            Database db = doc.Database;
            PromptSelectionOptions opts = new PromptSelectionOptions();
            opts.MessageForAdding = "Select lines and arcs for edge cuts: ";
            PromptSelectionResult res = ed.GetSelection(opts);
            if (res.Status != PromptStatus.OK)
                return;
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                foreach (SelectedObject selObj in res.Value)
                {
                    if (selObj == null) continue;
                    Entity? ent = tr.GetObject(selObj.ObjectId, OpenMode.ForRead) as Entity;
                    if (ent is Line line)
                    {
                        var startPoint = line.StartPoint;
                        var endPoint = line.EndPoint;
                        A2ATableManager.AddLineToTable(startPoint.X, startPoint.Y, endPoint.X, endPoint.Y, selObj.ObjectId);
                    }
                    else if (ent is Arc arc)
                    {
                        var center = arc.Center;
                        // Convert angles from radians to degrees
                        double startAngle = arc.StartAngle * 180.0 / Math.PI;
                        double endAngle = arc.EndAngle * 180.0 / Math.PI;
                        double radius = arc.Radius;
                        A2ATableManager.AddArcToTable(center.X, center.Y, startAngle, endAngle, radius, selObj.ObjectId);
                    }
                }
            }
        }

        [CommandMethod("A2A", "ShowAltiumManager", CommandFlags.Modal)]
        [SupportedOSPlatform("windows")]
        public void ShowA2A()
        {
            A2ATableManager.EnsurePaletteVisible();
        }
    }
}
