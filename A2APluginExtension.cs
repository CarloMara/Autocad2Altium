using Autodesk.AutoCAD.Runtime;
using System;
using System.Runtime.Versioning;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Autocad2Altium
{
    public class A2APluginExtension : IExtensionApplication
    {
        [SupportedOSPlatform("windows")]
        public void Initialize()
        {
            A2ATableManager.EnsurePaletteVisible();
        }

        public void Terminate()
        {
        }
    }
}
