using Forge.Cad;

namespace Forge.Cad
{
    /// <summary>
    /// Adapter #2 — Inventor behind the canonical Forge.Cad interface (multicad.md §2).
    /// SCAFFOLD: every op group is Absent until ported against the INSTALLED interop (§6 kb-seed:
    /// units are cm — convert ×10 to canonical mm at this boundary; constraints ≠ SW mates;
    /// parameters are first-class/named — prefer them over sketch-dim spelunking; Vault check before
    /// file ops; transient B-rep for math; never cache raw COM objects across calls).
    ///
    /// Port order (§5 gates): Documents → Geometry (mass props) → Export (STEP) → Sketch → Features
    /// → Assembly → Data → Drawing, one group at a time, gate after each. SolidWorksAdapter is the
    /// reference implementation; its Tier-2 reuse pattern (call the proven tool, don't reimplement)
    /// maps to Inventor's named-parameters strength.
    /// </summary>
    public class InventorAdapter : ICadAdapter
    {
        private readonly global::Inventor.Application _app;

        public InventorAdapter(global::Inventor.Application app) { _app = app; }

        public string HostId => "inventor";

        private const string Pending = "scaffold — port pending against installed Inventor interop";

        private static readonly CadCapabilities Caps = new CadCapabilities
        {
            Documents = CadCapability.AbsentBecause(Pending),
            Sketch = CadCapability.AbsentBecause(Pending),
            Features = CadCapability.AbsentBecause(Pending),
            Geometry = CadCapability.AbsentBecause(Pending),
            Assembly = CadCapability.AbsentBecause(Pending),
            Drawing = CadCapability.AbsentBecause(Pending),
            Data = CadCapability.AbsentBecause(Pending),
            Export = CadCapability.AbsentBecause(Pending),
        };
        public CadCapabilities Capabilities => Caps;

        public IDocumentOps Documents => new PendingDocumentOps();
        public ISketchOps Sketch => new PendingSketchOps();
        public IFeatureOps Features => new PendingFeatureOps();
        public IGeometryOps Geometry => new PendingGeometryOps();
        public IAssemblyOps Assembly => new PendingAssemblyOps();
        public IDrawingOps Drawing => new PendingDrawingOps();
        public IDataOps Data => new PendingDataOps();
        public IExportOps Export => new PendingExportOps();

        private sealed class PendingDocumentOps : IDocumentOps
        {
            public CadDocumentResult ActiveDocument() { return CadResult.Fail<CadDocumentResult>(Pending); }
            public CadDocumentResult Open(string path) { return CadResult.Fail<CadDocumentResult>(Pending); }
            public CadDocumentResult CreatePart() { return CadResult.Fail<CadDocumentResult>(Pending); }
        }

        private sealed class PendingSketchOps : ISketchOps
        {
            public CadResult BeginSketch(CadPlane plane) { return CadResult.Fail<CadResult>(Pending); }
            public CadResult Line(double x1, double y1, double x2, double y2) { return CadResult.Fail<CadResult>(Pending); }
            public CadResult Circle(double cx, double cy, double radiusMm) { return CadResult.Fail<CadResult>(Pending); }
            public CadResult EndSketch() { return CadResult.Fail<CadResult>(Pending); }
        }

        private sealed class PendingFeatureOps : IFeatureOps
        {
            public CadResult ExtrudeBoss(double depthMm) { return CadResult.Fail<CadResult>(Pending); }
            public CadResult ExtrudeCut(double depthMm) { return CadResult.Fail<CadResult>(Pending); }
            public CadResult Fillet(double radiusMm) { return CadResult.Fail<CadResult>(Pending); }
        }

        private sealed class PendingGeometryOps : IGeometryOps
        {
            public CadMassPropsResult MassProperties() { return CadResult.Fail<CadMassPropsResult>(Pending); }
        }

        private sealed class PendingAssemblyOps : IAssemblyOps
        {
            public CadResult Components() { return CadResult.Fail<CadResult>(Pending); }
        }

        private sealed class PendingDrawingOps : IDrawingOps
        {
            public CadResult CreateFromActiveModel() { return CadResult.Fail<CadResult>(Pending); }
        }

        private sealed class PendingDataOps : IDataOps
        {
            public CadResult SetParameter(string name, double valueMm) { return CadResult.Fail<CadResult>(Pending); }
            public CadResult GetParameter(string name) { return CadResult.Fail<CadResult>(Pending); }
        }

        private sealed class PendingExportOps : IExportOps
        {
            public CadExportResult ExportStep(string path) { return CadResult.Fail<CadExportResult>(Pending); }
        }
    }
}
