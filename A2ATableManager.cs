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

                // Add controls to the UserControl
                Controls.Add(_tabControl);
                Controls.Add(buttonPanel);
            }

            private void ClearAllButton_Click(object? sender, System.EventArgs e)
            {
                // Clear all tables - functionality to be implemented later
                _padsControl.ClearRows();
                _mountingHolesControl.ClearRows();
            }

            private void ExportButton_Click(object? sender, System.EventArgs e)
            {
                // Export from the currently active tab
                if (_tabControl.SelectedTab?.Controls[0] is PadsTableControl padsControl)
                {
                    A2AAltiumExporter.ExportTableToPcbLib(padsControl.GetTable(), this);
                }
                else if (_tabControl.SelectedTab?.Controls[0] is MountingHolesTableControl mountingHolesControl)
                {
                    // Export functionality for mounting holes - to be implemented
                    // A2AAltiumExporter.ExportTableToPcbLib(mountingHolesControl.GetTable(), this);
                }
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
                heightCol.FillWeight = 20; // 20% of available width
                _table.Columns.Add(heightCol);

                // Add controls to the UserControl
                Controls.Add(_table);

                _table.CellClick += _table_CellClick;
            }

            public DataGridView GetTable()
            {
                return _table;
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
                int idx = _table.Rows.Add(_nameCounter.ToString(), $"({centerX:F3}, {centerY:F3})", size.ToString("F3"));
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

        private static MainControl GetUserControl()
        {
            return _userControl;
        }

        [SupportedOSPlatform("windows")]
        public static void AddRectangleToTable(double centerX, double centerY, double width, double height, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
        {
            var ctrl = GetUserControl();
            ctrl?._padsControl.AddRectangleRow(centerX, centerY, width, height, objectId);
        }

        [SupportedOSPlatform("windows")]
        public static void AddMountingHoleToTable(double centerX, double centerY, double size, Autodesk.AutoCAD.DatabaseServices.ObjectId objectId)
        {
            var ctrl = GetUserControl();
            ctrl?._mountingHolesControl.AddMountingHoleRow(centerX, centerY, size, objectId);
        }

        [SupportedOSPlatform("windows")]
        public static void ClearTable()
        {
            var ctrl = GetUserControl();
            ctrl?._padsControl.ClearRows();
            ctrl?._mountingHolesControl.ClearRows();
        }
    }
}