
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
        public static void ExportTableToPcbLib(DataGridView table, IWin32Window parentWindow)
        {
            if (table.Rows.Count == 0)
            {
                MessageBox.Show(parentWindow, "No rectangles to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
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

                        // Create pad
                        var pad = new PcbPad(PcbPadTemplate.SmtTop)
                        {
                            Designator = name,
                            Shape = PcbPadShape.Rectangular,
                            Location = new CoordPoint(Utils.MMsToCoord(centerX), Utils.MMsToCoord(centerY)),
                            Size = new CoordPoint(Utils.MMsToCoord(width), Utils.MMsToCoord(height)),
                        };
                        pad.HoleSize = 0; // No hole for SMD pads
                        footprint.Add(pad);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(parentWindow, $"Error parsing row: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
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
    }
}
