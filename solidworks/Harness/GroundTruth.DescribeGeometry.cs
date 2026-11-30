using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace Forge.SolidWorks
{
    /// <summary>
    /// INDEPENDENT ground truth for describe_geometry (tool 237). Never re-reads live SolidWorks selection — same
    /// non-negotiable as select_face/get_selected_entities (the harness's own ForceRebuild3 between the handler's
    /// run and this measurement drops the live selection). Re-parses the SAME embedded pre-select sub-command
    /// from the intent text and independently re-derives what that criterion SHOULD find:
    ///   - planar criteria (top/bottom/left/right/largest) reuse MeasureSelectFace's linked-list area
    ///     re-derivation (GetFirstFace/GetNextFace, not the handler's GetFaces() array) — already proven
    ///     independent of the handler.
    ///   - "hole"/"bore" walks bodies via the SAME linked-list style (not GetFaces()) with its OWN ray-cast
    ///     containment test and OWN tessellation-point-onto-axis extent projection — a second, independent
    ///     implementation of the same quantities DescribeGeometry.cs reports, sharing no code with it.
    /// </summary>
    public static partial class GroundTruth
    {
        private static string DgParsePreSelectCriterion(string intent)
        {
            string c = (intent ?? "").ToLowerInvariant();
            if (Regex.IsMatch(c, @"\b(hole|bore)\b")) return "hole";
            if (!Regex.IsMatch(c, @"\bface\b")) return null;
            if (Regex.IsMatch(c, @"\b(largest|biggest)\b")) return "largest";
            if (Regex.IsMatch(c, @"\btop\b")) return "top";
            if (Regex.IsMatch(c, @"\bbottom\b")) return "bottom";
            if (Regex.IsMatch(c, @"\bleft\b")) return "left";
            if (Regex.IsMatch(c, @"\bright\b")) return "right";
            return null;
        }

        public static JObject MeasureDescribeGeometry(IModelDoc2 model, string intent)
        {
            var mo = new JObject();
            string crit = DgParsePreSelectCriterion(intent);
            mo["preSelectCriterion"] = crit;
            if (crit == null) return mo;

            if (crit == "hole")
            {
                var part = model as PartDoc;
                if (part == null) { mo["error"] = "not a part"; return mo; }
                object[] bodies = null; try { bodies = part.GetBodies2((int)swBodyType_e.swSolidBody, false) as object[]; } catch { }

                double[] unionBox = null;
                foreach (var bo in bodies ?? new object[0])
                {
                    var body = bo as Body2; if (body == null) continue;
                    double[] bb = null; try { bb = body.GetBodyBox() as double[]; } catch { }
                    unionBox = DgUnionBox(unionBox, bb);
                }

                double bestR = -1, bestHeightMm = -1; bool found = false;
                foreach (var bo in bodies ?? new object[0])
                {
                    var body = bo as Body2; if (body == null) continue;
                    var tris = DgCollectBodyTriangles(body);
                    Face2 f = null; try { f = body.GetFirstFace() as Face2; } catch { }
                    while (f != null)
                    {
                        Surface surf = null; try { surf = f.GetSurface() as Surface; } catch { }
                        bool isCyl = false; try { isCyl = surf != null && surf.IsCylinder(); } catch { }
                        if (isCyl)
                        {
                            double[] cp = null; try { cp = surf.CylinderParams as double[]; } catch { }
                            if (cp != null && cp.Length >= 7 && DgIsConcave(tris, f, cp))
                            {
                                double diaM = cp[6] * 2.0;
                                bool sizeOk = true;
                                if (unionBox != null && unionBox.Length >= 6)
                                {
                                    double spanX = unionBox[3] - unionBox[0], spanY = unionBox[4] - unionBox[1], spanZ = unionBox[5] - unionBox[2];
                                    double minSpan = Math.Min(spanX, Math.Min(spanY, spanZ));
                                    sizeOk = diaM >= 0.0015 && diaM <= 0.6 * minSpan;
                                }
                                if (sizeOk && cp[6] > bestR)
                                {
                                    bestR = cp[6];
                                    bestHeightMm = DgAxialExtentMm(f, cp);
                                    found = true;
                                }
                            }
                        }
                        Face2 next = null; try { next = f.GetNextFace() as Face2; } catch { }
                        f = next;
                    }
                }
                mo["expectedShapeType"] = found ? "cylindrical" : null;
                mo["expectedDiameterMm"] = found ? (double?)(bestR * 2.0 * 1000.0) : null;
                mo["expectedHeightMm"] = found ? (double?)bestHeightMm : null;
                mo["expectedConcave"] = found ? (bool?)true : null;
                return mo;
            }

            // planar criterion — reuse the SAME independent linked-list area re-derivation select_face's GT proved.
            var sf = MeasureSelectFace(model);
            mo["expectedShapeType"] = "planar";
            string key = "independent" + char.ToUpperInvariant(crit[0]) + crit.Substring(1) + "AreaMm2";
            mo["expectedAreaMm2"] = sf[key];
            return mo;
        }

        private static double[] DgUnionBox(double[] acc, double[] b)
        {
            if (b == null || b.Length < 6) return acc;
            if (acc == null) return new[] { b[0], b[1], b[2], b[3], b[4], b[5] };
            return new[]
            {
                Math.Min(acc[0], b[0]), Math.Min(acc[1], b[1]), Math.Min(acc[2], b[2]),
                Math.Max(acc[3], b[3]), Math.Max(acc[4], b[4]), Math.Max(acc[5], b[5])
            };
        }

        private static double DgAxialExtentMm(Face2 face, double[] cylParams)
        {
            try
            {
                double[] axisO = { cylParams[0], cylParams[1], cylParams[2] };
                double[] axisD = { cylParams[3], cylParams[4], cylParams[5] };
                double dl = Math.Sqrt(axisD[0] * axisD[0] + axisD[1] * axisD[1] + axisD[2] * axisD[2]);
                if (dl < 1e-9) return 0;
                axisD = new[] { axisD[0] / dl, axisD[1] / dl, axisD[2] / dl };
                float[] tris = null; try { tris = face.GetTessTriangles(false) as float[]; } catch { }
                if (tris == null || tris.Length < 3) return 0;
                double minT = double.MaxValue, maxT = double.MinValue;
                int n = 0;
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    double t = (tris[i] - axisO[0]) * axisD[0] + (tris[i + 1] - axisO[1]) * axisD[1] + (tris[i + 2] - axisO[2]) * axisD[2];
                    if (t < minT) minT = t;
                    if (t > maxT) maxT = t;
                    n++;
                }
                if (n == 0) return 0;
                return (maxT - minT) * 1000.0;
            }
            catch { return 0; }
        }

        private static List<double[]> DgCollectBodyTriangles(Body2 body)
        {
            var tris = new List<double[]>();
            try
            {
                if (body == null) return tris;
                Face2 f = null; try { f = body.GetFirstFace() as Face2; } catch { }
                while (f != null)
                {
                    float[] t = null; try { t = f.GetTessTriangles(false) as float[]; } catch { }
                    if (t != null)
                    {
                        for (int i = 0; i + 8 < t.Length; i += 9)
                            tris.Add(new[] { (double)t[i], (double)t[i + 1], (double)t[i + 2], (double)t[i + 3], (double)t[i + 4], (double)t[i + 5], (double)t[i + 6], (double)t[i + 7], (double)t[i + 8] });
                    }
                    Face2 next = null; try { next = f.GetNextFace() as Face2; } catch { }
                    f = next;
                }
            }
            catch { }
            return tris;
        }

        private static bool DgIsConcave(List<double[]> tris, Face2 face, double[] cylParams)
        {
            try
            {
                if (tris == null || tris.Count == 0 || face == null || cylParams == null || cylParams.Length < 7) return false;
                if (!(cylParams[6] > 0)) return false;
                double[] axisO = { cylParams[0], cylParams[1], cylParams[2] };
                double[] axisD = { cylParams[3], cylParams[4], cylParams[5] };
                double dl = Math.Sqrt(axisD[0] * axisD[0] + axisD[1] * axisD[1] + axisD[2] * axisD[2]);
                if (dl < 1e-9) return false;
                axisD = new[] { axisD[0] / dl, axisD[1] / dl, axisD[2] / dl };
                float[] ft = null; try { ft = face.GetTessTriangles(false) as float[]; } catch { }
                if (ft == null || ft.Length < 9) return false;
                double cx = 0, cy = 0, cz = 0;
                int cn = 0;
                for (int i = 0; i + 2 < ft.Length; i += 3) { cx += ft[i]; cy += ft[i + 1]; cz += ft[i + 2]; cn++; }
                if (cn == 0) return false;
                double[] seed = { cx / cn, cy / cn, cz / cn };
                double[] p = null; try { p = face.GetClosestPointOn(seed[0], seed[1], seed[2]) as double[]; } catch { }
                if (p == null || p.Length < 3) return false;
                double along = (p[0] - axisO[0]) * axisD[0] + (p[1] - axisO[1]) * axisD[1] + (p[2] - axisO[2]) * axisD[2];
                double[] q = { axisO[0] + axisD[0] * along, axisO[1] + axisD[1] * along, axisO[2] + axisD[2] * along };
                return !DgRayHitsOdd(tris, q);
            }
            catch { return false; }
        }

        private static bool DgRayHitsOdd(List<double[]> tris, double[] q)
        {
            double dx = 1.0, dy = 0.317, dz = 0.719;
            double il = 1.0 / Math.Sqrt(dx * dx + dy * dy + dz * dz);
            dx *= il; dy *= il; dz *= il;
            int hits = 0;
            foreach (var t in tris)
            {
                double e1x = t[3] - t[0], e1y = t[4] - t[1], e1z = t[5] - t[2];
                double e2x = t[6] - t[0], e2y = t[7] - t[1], e2z = t[8] - t[2];
                double px = dy * e1z - dz * e1y, py = dz * e1x - dx * e1z, pz = dx * e1y - dy * e1x;
                double det = e2x * px + e2y * py + e2z * pz;
                if (det > -1e-12 && det < 1e-12) continue;
                double inv = 1.0 / det;
                double sx = q[0] - t[0], sy = q[1] - t[1], sz = q[2] - t[2];
                double u = (sx * px + sy * py + sz * pz) * inv;
                if (u < 0 || u > 1) continue;
                double qx = sy * e1z - sz * e1y, qy = sz * e1x - sx * e1z, qz = sx * e1y - sy * e1x;
                double v = (dx * qx + dy * qy + dz * qz) * inv;
                if (v < 0 || u + v > 1) continue;
                double tt = (e2x * qx + e2y * qy + e2z * qz) * inv;
                if (tt > 1e-9) hits++;
            }
            return (hits & 1) == 1;
        }
    }
}
