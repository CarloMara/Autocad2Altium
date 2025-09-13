using Autodesk.AutoCAD.Windows;
using System.Windows.Forms;

namespace ExamplePlugin
{
    public static class PadsTableManager
    {
        private static PaletteSet _paletteSet;
        private static PadsTableControl _userControl;
        public static void EnsurePaletteVisible()
        {
            if (_paletteSet == null)
            {
                _paletteSet = new PaletteSet("Pads Table");
                _paletteSet.Size = new System.Drawing.Size(300, 400);
                _paletteSet.Dock = DockingStyles.DockRight;
                _userControl = new PadsTableControl();
                _paletteSet.Add("Pads", _userControl);
            }
            _paletteSet.Visible = true;
        }

        private class PadsTableControl : UserControl
        {
            private DataGridView _table;
            private int _nameCounter = 1;
            private Autodesk.AutoCAD.DatabaseServices.ObjectId? _lastHighlighted = null;
            private short? _lastOriginalColor = null;

            public PadsTableControl()
            {
                // Create export button
                var exportButton = new Button();
                exportButton.Text = "Export Selected as PcbLib";
                exportButton.Dock = DockStyle.Top;
                exportButton.Height = 32;
                exportButton.Click += ExportButton_Click;

                // Create table
                _table = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = false, // Allow editing of Name column
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
                };
                var nameCol = new DataGridViewTextBoxColumn();
                nameCol.Name = "Name";
                nameCol.HeaderText = "Name";
                nameCol.ReadOnly = false;
                _table.Columns.Add(nameCol);
                _table.Columns.Add("Center", "Center (X, Y)");
                _table.Columns.Add("Width", "Width");
                _table.Columns.Add("Height", "Height");
                // Make only Name column editable
                _table.Columns[1].ReadOnly = true;
                _table.Columns[2].ReadOnly = true;
                _table.Columns[3].ReadOnly = true;

                // Add controls to the UserControl
                Controls.Add(_table);
                Controls.Add(exportButton);

                _table.SelectionChanged += _table_SelectionChanged;
            }

            private void ExportButton_Click(object sender, System.EventArgs e)
            {
                PadsAltiumExporter.ExportTableToPcbLib(_table, this);
            }

            // Add a rectangle row and store ObjectId in the row's Tag
            public void AddRectangleRow(double centerX, double centerY, double width, double height, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
            {
                int idx = _table.Rows.Add(_nameCounter.ToString(), $"({centerX:F3}, {centerY:F3})", width.ToString("F3"), height.ToString("F3"));
                _table.Rows[idx].Tag = objectId;
                _nameCounter++;
            }

            public void ClearRows()
            {
                _table.Rows.Clear();
                _nameCounter = 1;
                _lastHighlighted = null;
                _lastOriginalColor = null;
            }

            // Highlight the rectangle in AutoCAD when a row is selected
            private void _table_SelectionChanged(object sender, System.EventArgs e)
            {
                if (_table.SelectedRows.Count == 0)
                {
                    RemoveHighlight();
                    return;
                }
                var row = _table.SelectedRows[0];
                if (row.Tag is Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
                {
                    HighlightRectangle(objectId);
                }
            }

            private void HighlightRectangle(Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
            {
                // Remove highlight from previous
                RemoveHighlight();

                var doc = Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
                var db = doc?.Database;
                var ed = doc?.Editor;
                if (db == null || ed == null)
                {
                    ed?.WriteMessage("\n[HighlightRectangle] Database or Editor is null.");
                    return;
                }
                ed.WriteMessage($"\n[HighlightRectangle] Attempting to highlight ObjectId: {objectId}");
                using (doc.LockDocument())
                {
                    using (var tr = db.TransactionManager.StartTransaction())
                    {
                        var ent = tr.GetObject(objectId, Autodesk.AutoCAD.DatabaseServices.OpenMode.ForWrite) as Autodesk.AutoCAD.DatabaseServices.Entity;
                        if (ent != null)
                        {
                            ed.WriteMessage($"\n[HighlightRectangle] Found entity. Current ColorIndex: {ent.ColorIndex}");
                            _lastOriginalColor = (short?)ent.ColorIndex;
                            ent.ColorIndex = 2; // Yellow
                            _lastHighlighted = objectId;
                            ed.WriteMessage("\n[HighlightRectangle] Color set to yellow (2).");
                        }
                        else
                        {
                            ed.WriteMessage("\n[HighlightRectangle] Entity not found for ObjectId.");
                        }
                        tr.Commit();
                    }
                }
                Autodesk.AutoCAD.ApplicationServices.Application.UpdateScreen();
            }

            private void RemoveHighlight()
            {
                var doc = Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
                var ed = doc?.Editor;
                if (_lastHighlighted.HasValue && _lastOriginalColor.HasValue)
                {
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
                            var ent = tr.GetObject(_lastHighlighted.Value, Autodesk.AutoCAD.DatabaseServices.OpenMode.ForWrite) as Autodesk.AutoCAD.DatabaseServices.Entity;
                            if (ent != null)
                            {
                                ed?.WriteMessage($"\n[RemoveHighlight] Restoring ColorIndex to {_lastOriginalColor.Value} for ObjectId: {_lastHighlighted.Value}");
                                ent.ColorIndex = _lastOriginalColor.Value;
                            }
                            else
                            {
                                ed?.WriteMessage("\n[RemoveHighlight] Entity not found for ObjectId.");
                            }
                            tr.Commit();
                        }
                    }
                    Autodesk.AutoCAD.ApplicationServices.Application.UpdateScreen();
                }
                _lastHighlighted = null;
                _lastOriginalColor = null;
            }
        }


        private static PadsTableControl GetUserControl()
        {
            return _userControl;
        }

        public static void AddRectangleToTable(double centerX, double centerY, double width, double height, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
        {
            var ctrl = GetUserControl();
            ctrl?.AddRectangleRow(centerX, centerY, width, height, objectId);
        }

        public static void ClearTable()
        {
            var ctrl = GetUserControl();
            ctrl?.ClearRows();
        }
    }
}
