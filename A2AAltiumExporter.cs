
using OriginalCircuit.AltiumSharp;
using OriginalCircuit.AltiumSharp.BasicTypes;
using OriginalCircuit.AltiumSharp.Records;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Versioning;
using System.Windows.Forms;

namespace Autocad2Altium
{

    public static class A2AAltiumExporter
    {
        [SupportedOSPlatform("windows")]
        public static void ExportTableToPcbLib(DataGridView padTable, DataGridView mountingHoleTable, DataGridView edgeCutsTable, IWin32Window parentWindow)
        {
            if (padTable.Rows.Count == 0 && mountingHoleTable.Rows.Count == 0 && edgeCutsTable.Rows.Count == 0)
            {
                MessageBox.Show(parentWindow, "No data to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Altium PCB Library (*.PcbLib)|*.PcbLib";
                sfd.Title = "Export as Altium PCB Library";
                sfd.DefaultExt = "PcbLib";
                if (sfd.ShowDialog(parentWindow) != DialogResult.OK)
                    return;

                string outFile = sfd.FileName;
                string footprintName = Path.GetFileNameWithoutExtension(outFile);

                var pcbLib = new PcbLib();
                var footprint = new PcbComponent { Pattern = footprintName };

                // Add pads from pad table
                if (padTable.Rows.Count > 0)
                {
                    AddPads(padTable, footprint, parentWindow);
                }

                // Add mounting holes from mounting hole table
                if (mountingHoleTable.Rows.Count > 0)
                {
                    AddMountingHoles(mountingHoleTable, footprint, parentWindow);
                }

                // Add edge cuts from edge cuts table
                if (edgeCutsTable.Rows.Count > 0)
                {
                    AddEdgeCuts(edgeCutsTable, footprint, parentWindow);
                }

                pcbLib.Add(footprint);

                try
                {
                    using (var writer = new PcbLibWriter())
                    {
                        writer.Write(pcbLib, outFile);
                    }
                    MessageBox.Show(parentWindow, $"Library exported to: {outFile}", "Export Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(parentWindow, $"Failed to export: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        [SupportedOSPlatform("windows")]
        private static void AddPads(DataGridView table, PcbComponent footprint, IWin32Window parentWindow)
        {
            foreach (DataGridViewRow row in table.Rows)
            {
                if (row.IsNewRow) continue;
                try
                {
                    string name = row.Cells[0].Value?.ToString() ?? "";
                    string centerStr = row.Cells[1].Value?.ToString() ?? "";
                    string widthStr = row.Cells[2].Value?.ToString() ?? "";
                    string heightStr = row.Cells[3].Value?.ToString() ?? "";

                    // Parse center (X, Y)
                    var centerParts = centerStr.Trim('(', ')').Split(',');
                    double centerX = double.Parse(centerParts[0], CultureInfo.InvariantCulture);
                    double centerY = double.Parse(centerParts[1], CultureInfo.InvariantCulture);
                    double width = double.Parse(widthStr, CultureInfo.InvariantCulture);
                    double height = double.Parse(heightStr, CultureInfo.InvariantCulture);

                    // Get pad template from row data
                    PcbPadTemplate padTemplate = PcbPadTemplate.SmtTop; // Default
                    if (row.Tag is A2ATableManager.PadData padData)
                    {
                        padTemplate = padData.PadTemplate;
                    }

                    // Create pad with correct template
                    var pad = new PcbPad(padTemplate)
                    {
                        Designator = name,
                        Shape = PcbPadShape.Rectangular,
                        Location = new CoordPoint(Coord.FromMMs(centerX), Coord.FromMMs(centerY)),
                        Size = new CoordPoint(Coord.FromMMs(width), Coord.FromMMs(height)),
                    };
                    
                    // Set hole size based on template
                    if (padTemplate == PcbPadTemplate.Tht)
                    {
                        // For through-hole pads, set hole size to minimum of width/height
                        pad.HoleSize = Coord.FromMMs(Math.Min(width, height));
                    }
                    else
                    {
                        // For SMD pads, no hole
                        pad.HoleSize = 0;
                    }
                    
                    footprint.Add(pad);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(parentWindow, $"Error parsing pad row: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
        }

        [SupportedOSPlatform("windows")]
        private static void AddMountingHoles(DataGridView table, PcbComponent footprint, IWin32Window parentWindow)
        {
            foreach (DataGridViewRow row in table.Rows)
            {
                if (row.IsNewRow) continue;
                try
                {
                    string name = row.Cells[0].Value?.ToString() ?? "";
                    string centerStr = row.Cells[1].Value?.ToString() ?? "";
                    string diameterStr = row.Cells[2].Value?.ToString() ?? "";

                    // Parse center (X, Y)
                    var centerParts = centerStr.Trim('(', ')').Split(',');
                    double centerX = double.Parse(centerParts[0], CultureInfo.InvariantCulture);
                    double centerY = double.Parse(centerParts[1], CultureInfo.InvariantCulture);
                    double diameter = double.Parse(diameterStr, CultureInfo.InvariantCulture);

                    // Create mounting hole pad
                    var pad = new PcbPad(PcbPadTemplate.Tht)
                    {
                        Designator = name,
                        Shape = PcbPadShape.Round,
                        Location = new CoordPoint(Coord.FromMMs(centerX), Coord.FromMMs(centerY)),
                        Size = new CoordPoint(Coord.FromMMs(diameter), Coord.FromMMs(diameter)),
                        HoleSize = Coord.FromMMs(diameter), // Hole size equals pad size for mounting holes
                    };
                    footprint.Add(pad);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(parentWindow, $"Error parsing mounting hole row: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
        }

        [SupportedOSPlatform("windows")]
        private static void AddEdgeCuts(DataGridView table, PcbComponent footprint, IWin32Window parentWindow)
        {
            foreach (DataGridViewRow row in table.Rows)
            {
                if (row.IsNewRow) continue;
                try
                {
                    string name = row.Cells[0].Value?.ToString() ?? "";
                    string type = row.Cells[1].Value?.ToString() ?? "";
                    string point1Str = row.Cells[2].Value?.ToString() ?? "";
                    string point2Str = row.Cells[3].Value?.ToString() ?? "";
                    string centerStr = row.Cells[4].Value?.ToString() ?? "";

                    if (type == "Line")
                    {
                        // Parse line coordinates
                        var point1Parts = point1Str.Trim('(', ')').Split(',');
                        var point2Parts = point2Str.Trim('(', ')').Split(',');
                        double startX = double.Parse(point1Parts[0], CultureInfo.InvariantCulture);
                        double startY = double.Parse(point1Parts[1], CultureInfo.InvariantCulture);
                        double endX = double.Parse(point2Parts[0], CultureInfo.InvariantCulture);
                        double endY = double.Parse(point2Parts[1], CultureInfo.InvariantCulture);

                        // Create PCB track
                        var track = new PcbTrack
                        {
                            Start = new CoordPoint(Coord.FromMMs(startX), Coord.FromMMs(startY)),
                            End = new CoordPoint(Coord.FromMMs(endX), Coord.FromMMs(endY)),
                            Width = Coord.FromMMs(0.1), // Default width for edge cuts
                            Layer = Layer.Mechanical1
                        };
                        footprint.Add(track);
                    }
                    else if (type == "Arc")
                    {
                        // Parse arc center coordinates
                        var centerParts = centerStr.Trim('(', ')').Split(',');
                        double centerX = double.Parse(centerParts[0], CultureInfo.InvariantCulture);
                        double centerY = double.Parse(centerParts[1], CultureInfo.InvariantCulture);

                        // Get arc data from the row's Tag
                        if (row.Tag is A2ATableManager.ArcData arcData)
                        {
                            // Create PCB arc
                            var arc = new PcbArc
                            {
                                Location = new CoordPoint(Coord.FromMMs(centerX), Coord.FromMMs(centerY)),
                                Radius = Coord.FromMMs(arcData.Radius),
                                StartAngle = arcData.StartAngle,
                                EndAngle = arcData.EndAngle,
                                Width = Coord.FromMMs(0.1), // Default width for edge cuts
                                Layer = Layer.Mechanical1
                            };
                            footprint.Add(arc);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(parentWindow, $"Error parsing edge cut row: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
        }
    }
}
