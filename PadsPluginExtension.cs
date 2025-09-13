using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ExamplePlugin
{
    public class PadsPluginExtension : IExtensionApplication
    {
        public void Initialize()
        {
            PadsTableManager.EnsurePaletteVisible();
        }

        public void Terminate()
        {
        }
    }
}
