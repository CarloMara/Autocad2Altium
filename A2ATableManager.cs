using Autodesk.AutoCAD.Windows;
using System.Runtime.Versioning;
using System.Windows.Forms;

namespace Autocad2Altium
{
    public static class A2ATableManager
    {
        private static PaletteSet _paletteSet;
        private static MainControl _userControl;

        [SupportedOSPlatform("windows")]
        public static void EnsurePaletteVisible()
        {
            if (_paletteSet == null)
            {
                _paletteSet = new PaletteSet("A2A Table Manager");
                _paletteSet.Size = new System.Drawing.Size(350, 600);
                _paletteSet.DockEnabled = Autodesk.AutoCAD.Windows.DockSides.Right;
                _paletteSet.Dock = Autodesk.AutoCAD.Windows.DockSides.Right;
                _userControl = new MainControl();
                _paletteSet.Add("A2A Manager", _userControl);
            }
            _paletteSet.Visible = true;
        }

        [SupportedOSPlatform("windows")]
        private class MainControl : UserControl
        {
            private TabControl _tabControl;
            public PadsTableControl _padsControl;
            public MountingHolesTableControl _mountingHolesControl;
            public EdgeCutsTableControl _edgeCutsControl;

            public MainControl()
            {
                // Create button panel for top buttons
                var buttonPanel = new Panel();
                buttonPanel.Dock = DockStyle.Top;
                buttonPanel.Height = 35;

                // Create Clear All button
                var clearAllButton = new Button();
                clearAllButton.Text = "Clear All";
                clearAllButton.Dock = DockStyle.Left;
                clearAllButton.Width = 80;
                clearAllButton.Height = 30;
                clearAllButton.Click += ClearAllButton_Click;

                // Create Export Selected button
                var exportButton = new Button();
                exportButton.Text = "Export Selected";
                exportButton.Dock = DockStyle.Left;
                exportButton.Width = 120;
                exportButton.Height = 30;
                exportButton.Click += ExportButton_Click;

                // Add buttons to panel (order matters for left alignment)
                buttonPanel.Controls.Add(exportButton);
                buttonPanel.Controls.Add(clearAllButton);

                // Create tab control for subsections
                _tabControl = new TabControl();
                _tabControl.Dock = DockStyle.Fill;

                // Create Pads tab
                _padsControl = new PadsTableControl();
                _padsControl.Dock = DockStyle.Fill;
                var padsTab = new TabPage("Pads");
                padsTab.Controls.Add(_padsControl);
                _tabControl.TabPages.Add(padsTab);

                // Create Mounting Holes tab
                _mountingHolesControl = new MountingHolesTableControl();
                _mountingHolesControl.Dock = DockStyle.Fill;
                var mountingHolesTab = new TabPage("Mounting Holes");
                mountingHolesTab.Controls.Add(_mountingHolesControl);
                _tabControl.TabPages.Add(mountingHolesTab);

                // Create Edge Cuts tab
                _edgeCutsControl = new EdgeCutsTableControl();
                _edgeCutsControl.Dock = DockStyle.Fill;
                var edgeCutsTab = new TabPage("Edge Cuts");
                edgeCutsTab.Controls.Add(_edgeCutsControl);
                _tabControl.TabPages.Add(edgeCutsTab);

                // Add controls to the UserControl
                Controls.Add(_tabControl);
                Controls.Add(buttonPanel);
            }

            private void ClearAllButton_Click(object? sender, System.EventArgs e)
            {
                // Clear all tables - functionality to be implemented later
                _padsControl.ClearRows();
                _mountingHolesControl.ClearRows();
                _edgeCutsControl.ClearRows();
            }

            private void ExportButton_Click(object? sender, System.EventArgs e)
            {

                A2AAltiumExporter.ExportTableToPcbLib(_padsControl.GetTable(), _mountingHolesControl.GetTable(), _edgeCutsControl.GetTable(), this);
            }
        }

        [SupportedOSPlatform("windows")]
        private class PadsTableControl : UserControl
        {
            private DataGridView _table;
            private int _nameCounter = 1;
            private Autodesk.AutoCAD.DatabaseServices.ObjectId? _lastHighlighted = null;
            private short? _lastOriginalColor = null;

            public PadsTableControl()
            {
                // Set the control to fill its parent
                this.Dock = DockStyle.Fill;
                
                // Create table
                _table = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = false, // Allow editing of Name column
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                    RowHeadersVisible = false,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
                };
                var nameCol = new DataGridViewTextBoxColumn();
                nameCol.Name = "Name";
                nameCol.HeaderText = "Name";
                nameCol.ReadOnly = false;
                nameCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                nameCol.FillWeight = 20; // 20% of available width
                _table.Columns.Add(nameCol);
                
                var centerCol = new DataGridViewTextBoxColumn();
                centerCol.Name = "Center";
                centerCol.HeaderText = "Center (X, Y)";
                centerCol.ReadOnly = true;
                centerCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                centerCol.FillWeight = 40; // 40% of available width
                _table.Columns.Add(centerCol);
                
                var widthCol = new DataGridViewTextBoxColumn();
                widthCol.Name = "Width";
                widthCol.HeaderText = "Width";
                widthCol.ReadOnly = true;
                widthCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                widthCol.FillWeight = 20; // 20% of available width
                _table.Columns.Add(widthCol);
                
                var heightCol = new DataGridViewTextBoxColumn();
                heightCol.Name = "Height";
                heightCol.HeaderText = "Height";
                heightCol.ReadOnly = true;
                heightCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                heightCol.FillWeight = 15; // 15% of available width
                _table.Columns.Add(heightCol);
                
                var layerCol = new DataGridViewTextBoxColumn();
                layerCol.Name = "Layer";
                layerCol.HeaderText = "Layer";
                layerCol.ReadOnly = true;
                layerCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                layerCol.FillWeight = 15; // 15% of available width
                _table.Columns.Add(layerCol);

                // Add controls to the UserControl
                Controls.Add(_table);

                _table.CellClick += _table_CellClick;
            }

            public DataGridView GetTable()
            {
                return _table;
            }

            // Add a rectangle row and store ObjectId in the row's Tag
            public void AddRectangleRow(double centerX, double centerY, double width, double height, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId, OriginalCircuit.AltiumSharp.Records.PcbPadTemplate padTemplate, string layerName)
            {
                int idx = _table.Rows.Add(_nameCounter.ToString(), $"({centerX:F3}, {centerY:F3})", width.ToString("F3"), height.ToString("F3"), layerName);
                _table.Rows[idx].Tag = new PadData { ObjectId = objectId, PadTemplate = padTemplate, LayerName = layerName };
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
            private void _table_CellClick(object? sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0) // Exclude header clicks
                {
                    RemoveHighlight();
                    return;
                }

                var row = _table.Rows[e.RowIndex];
                if (row.Tag is PadData padData)
                {
                    HighlightRectangle(padData.ObjectId);
                }
                else if (row.Tag is Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
                {
                    HighlightRectangle(objectId);
                }
            }

            private void HighlightRectangle(Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
            {
                // Remove highlight from previous
                RemoveHighlight();
                // Use PadsHighlighter to highlight and store original color
                _lastOriginalColor = Autocad2Altium.A2AHighlighter.Highlight(objectId);
                _lastHighlighted = objectId;
            }

            private void RemoveHighlight()
            {
                if (_lastHighlighted is null) return;
                Autocad2Altium.A2AHighlighter.RemoveHighlight(_lastHighlighted, _lastOriginalColor);
                _lastHighlighted = null;
                _lastOriginalColor = null;
            }
        }

        [SupportedOSPlatform("windows")]
        private class MountingHolesTableControl : UserControl
        {
            private DataGridView _table;
            private int _nameCounter = 1;
            private Autodesk.AutoCAD.DatabaseServices.ObjectId? _lastHighlighted = null;
            private short? _lastOriginalColor = null;

            public MountingHolesTableControl()
            {
                // Set the control to fill its parent
                this.Dock = DockStyle.Fill;
                
                // Create table
                _table = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = false, // Allow editing of Name column
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                    RowHeadersVisible = false,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
                };
                var nameCol = new DataGridViewTextBoxColumn();
                nameCol.Name = "Name";
                nameCol.HeaderText = "Name";
                nameCol.ReadOnly = false;
                nameCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                nameCol.FillWeight = 25; // 25% of available width
                _table.Columns.Add(nameCol);
                
                var centerCol = new DataGridViewTextBoxColumn();
                centerCol.Name = "Center";
                centerCol.HeaderText = "Center (X, Y)";
                centerCol.ReadOnly = true;
                centerCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                centerCol.FillWeight = 50; // 50% of available width
                _table.Columns.Add(centerCol);
                
                var sizeCol = new DataGridViewTextBoxColumn();
                sizeCol.Name = "Size";
                sizeCol.HeaderText = "Size";
                sizeCol.ReadOnly = true;
                sizeCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                sizeCol.FillWeight = 25; // 25% of available width
                _table.Columns.Add(sizeCol);

                // Add controls to the UserControl
                Controls.Add(_table);

                _table.CellClick += _table_CellClick;
            }

            public DataGridView GetTable()
            {
                return _table;
            }

            // Add a mounting hole row and store ObjectId in the row's Tag
            public void AddMountingHoleRow(double centerX, double centerY, double size, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
            {
                int idx = _table.Rows.Add("MH_" + _nameCounter.ToString(), $"({centerX:F3}, {centerY:F3})", size.ToString("F3"));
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

            // Highlight the mounting hole in AutoCAD when a row is selected
            private void _table_CellClick(object? sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0) // Exclude header clicks
                {
                    RemoveHighlight();
                    return;
                }

                var row = _table.Rows[e.RowIndex];
                if (row.Tag is Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
                {
                    HighlightMountingHole(objectId);
                }
            }

            private void HighlightMountingHole(Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
            {
                // Remove highlight from previous
                RemoveHighlight();
                // Use PadsHighlighter to highlight and store original color
                _lastOriginalColor = Autocad2Altium.A2AHighlighter.Highlight(objectId);
                _lastHighlighted = objectId;
            }

            private void RemoveHighlight()
            {
                if (_lastHighlighted is null) return;
                Autocad2Altium.A2AHighlighter.RemoveHighlight(_lastHighlighted, _lastOriginalColor);
                _lastHighlighted = null;
                _lastOriginalColor = null;
            }
        }

        [SupportedOSPlatform("windows")]
        private class EdgeCutsTableControl : UserControl
        {
            private DataGridView _table;
            private int _nameCounter = 1;
            private Autodesk.AutoCAD.DatabaseServices.ObjectId? _lastHighlighted = null;
            private short? _lastOriginalColor = null;

            public EdgeCutsTableControl()
            {
                // Set the control to fill its parent
                this.Dock = DockStyle.Fill;
                
                // Create table
                _table = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = false, // Allow editing of Name column
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                    RowHeadersVisible = false,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
                };
                
                var nameCol = new DataGridViewTextBoxColumn();
                nameCol.Name = "Name";
                nameCol.HeaderText = "Name";
                nameCol.ReadOnly = false;
                nameCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                nameCol.FillWeight = 15; // 15% of available width
                _table.Columns.Add(nameCol);
                
                var typeCol = new DataGridViewTextBoxColumn();
                typeCol.Name = "Type";
                typeCol.HeaderText = "Type";
                typeCol.ReadOnly = true;
                typeCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                typeCol.FillWeight = 10; // 10% of available width
                _table.Columns.Add(typeCol);
                
                var point1Col = new DataGridViewTextBoxColumn();
                point1Col.Name = "Point1";
                point1Col.HeaderText = "Point 1 (X, Y)";
                point1Col.ReadOnly = true;
                point1Col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                point1Col.FillWeight = 25; // 25% of available width
                _table.Columns.Add(point1Col);
                
                var point2Col = new DataGridViewTextBoxColumn();
                point2Col.Name = "Point2";
                point2Col.HeaderText = "Point 2 (X, Y)";
                point2Col.ReadOnly = true;
                point2Col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                point2Col.FillWeight = 25; // 25% of available width
                _table.Columns.Add(point2Col);
                
                var centerCol = new DataGridViewTextBoxColumn();
                centerCol.Name = "Center";
                centerCol.HeaderText = "Center (X, Y)";
                centerCol.ReadOnly = true;
                centerCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                centerCol.FillWeight = 20; // 20% of available width
                _table.Columns.Add(centerCol);
                
                var startAngleCol = new DataGridViewTextBoxColumn();
                startAngleCol.Name = "StartAngle";
                startAngleCol.HeaderText = "Start Angle";
                startAngleCol.ReadOnly = true;
                startAngleCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                startAngleCol.FillWeight = 15; // 15% of available width
                _table.Columns.Add(startAngleCol);
                
                var endAngleCol = new DataGridViewTextBoxColumn();
                endAngleCol.Name = "EndAngle";
                endAngleCol.HeaderText = "End Angle";
                endAngleCol.ReadOnly = true;
                endAngleCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                endAngleCol.FillWeight = 15; // 15% of available width
                _table.Columns.Add(endAngleCol);

                // Add controls to the UserControl
                Controls.Add(_table);

                _table.CellClick += _table_CellClick;
            }

            public DataGridView GetTable()
            {
                return _table;
            }

            // Add a line row and store ObjectId in the row's Tag
            public void AddLineRow(double startX, double startY, double endX, double endY, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
            {
                int idx = _table.Rows.Add("EC_" + _nameCounter.ToString(), "Line", $"({startX:F3}, {startY:F3})", $"({endX:F3}, {endY:F3})", "", "", "");
                _table.Rows[idx].Tag = objectId;
                _nameCounter++;
            }

            // Add an arc row and store ObjectId in the row's Tag
            public void AddArcRow(double centerX, double centerY, double startAngle, double endAngle, double radius, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
            {
                int idx = _table.Rows.Add("EC_" + _nameCounter.ToString(), "Arc", "", "", $"({centerX:F3}, {centerY:F3})", $"{startAngle:F2}°", $"{endAngle:F2}°");
                _table.Rows[idx].Tag = objectId;
                // Store additional arc data in the row's Tag as a custom object
                _table.Rows[idx].Tag = new ArcData { ObjectId = objectId, StartAngle = startAngle, EndAngle = endAngle, Radius = radius };
                _nameCounter++;
            }

            public void ClearRows()
            {
                _table.Rows.Clear();
                _nameCounter = 1;
                _lastHighlighted = null;
                _lastOriginalColor = null;
            }

            // Highlight the edge cut in AutoCAD when a row is selected
            private void _table_CellClick(object? sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0) // Exclude header clicks
                {
                    RemoveHighlight();
                    return;
                }

                var row = _table.Rows[e.RowIndex];
                if (row.Tag is Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
                {
                    HighlightEdgeCut(objectId);
                }
                else if (row.Tag is ArcData arcData)
                {
                    HighlightEdgeCut(arcData.ObjectId);
                }
            }

            private void HighlightEdgeCut(Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
            {
                // Remove highlight from previous
                RemoveHighlight();
                // Use PadsHighlighter to highlight and store original color
                _lastOriginalColor = Autocad2Altium.A2AHighlighter.Highlight(objectId);
                _lastHighlighted = objectId;
            }

            private void RemoveHighlight()
            {
                if (_lastHighlighted is null) return;
                Autocad2Altium.A2AHighlighter.RemoveHighlight(_lastHighlighted, _lastOriginalColor);
                _lastHighlighted = null;
                _lastOriginalColor = null;
            }

        }

        // Helper class to store arc data
        public class ArcData
        {
            public Autodesk.AutoCAD.DatabaseServices.ObjectId ObjectId { get; set; }
            public double StartAngle { get; set; }
            public double EndAngle { get; set; }
            public double Radius { get; set; }
        }

        // Helper class to store pad data
        public class PadData
        {
            public Autodesk.AutoCAD.DatabaseServices.ObjectId ObjectId { get; set; }
            public OriginalCircuit.AltiumSharp.Records.PcbPadTemplate PadTemplate { get; set; }
            public string LayerName { get; set; }
        }

        private static MainControl GetUserControl()
        {
            return _userControl;
        }

        [SupportedOSPlatform("windows")]
        public static void AddRectangleToTable(double centerX, double centerY, double width, double height, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId, OriginalCircuit.AltiumSharp.Records.PcbPadTemplate padTemplate, string layerName)
        {
            var ctrl = GetUserControl();
            ctrl?._padsControl.AddRectangleRow(centerX, centerY, width, height, objectId, padTemplate, layerName);
        }

        [SupportedOSPlatform("windows")]
        public static void AddMountingHoleToTable(double centerX, double centerY, double size, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
        {
            var ctrl = GetUserControl();
            ctrl?._mountingHolesControl.AddMountingHoleRow(centerX, centerY, size, objectId);
        }

        [SupportedOSPlatform("windows")]
        public static void AddLineToTable(double startX, double startY, double endX, double endY, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
        {
            var ctrl = GetUserControl();
            ctrl?._edgeCutsControl.AddLineRow(startX, startY, endX, endY, objectId);
        }

        [SupportedOSPlatform("windows")]
        public static void AddArcToTable(double centerX, double centerY, double startAngle, double endAngle, double radius, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
        {
            var ctrl = GetUserControl();
            ctrl?._edgeCutsControl.AddArcRow(centerX, centerY, startAngle, endAngle, radius, objectId);
        }

        [SupportedOSPlatform("windows")]
        public static void ClearTable()
        {
            var ctrl = GetUserControl();
            ctrl?._padsControl.ClearRows();
            ctrl?._mountingHolesControl.ClearRows();
            ctrl?._edgeCutsControl.ClearRows();
        }
    }
}