param([string]$Destination, [string]$Prefix = 'CP50_')
$source = @'
using System;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;

public static class HaloCheckpointPack {
    public static string Save(string destination, string prefix) {
        var app = (SldWorks)Marshal.GetActiveObject("SldWorks.Application");
        var model = (ModelDoc2)app.ActiveDoc;
        if (model == null || model.GetTitle() != "HelioPure_Halo50.SLDASM")
            throw new InvalidOperationException("The saved Halo50 assembly must be the active document.");
        var ext = (ModelDocExtension)model.Extension;
        var pg = (PackAndGo)ext.GetPackAndGo();
        int count = pg.GetDocumentNamesCount();
        pg.IncludeDrawings = false;
        pg.IncludeSimulationResults = false;
        pg.IncludeToolboxComponents = false;
        pg.FlattenToSingleFolder = true;
        pg.AddPrefix = prefix;
        if (!pg.SetSaveToName(true, destination)) throw new InvalidOperationException("Pack destination rejected.");
        var statuses = (int[])ext.SavePackAndGo(pg);
        return "documents=" + count + "; statuses=" + string.Join(",", statuses);
    }
}
'@
$interop = 'C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\SolidWorks.Interop.sldworks.dll'
[System.Reflection.Assembly]::LoadFrom($interop) | Out-Null
Add-Type -TypeDefinition $source -ReferencedAssemblies $interop
[HaloCheckpointPack]::Save($Destination, $Prefix)
