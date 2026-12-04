// Basit SVG okuyucu: icons\<tür>.svg dosyalarını GDI+ yoluna çevirip tek renkle çizer.
// Desteklenen: <path d>, <circle>, <ellipse>, <rect rx>, <line>, <polyline>, <polygon>;
// fill / stroke / stroke-width / fill-rule / stroke-linecap / stroke-linejoin (öğede, <g>'de ya da <svg>'de).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace PilMonitor
{
    public class SvgIcon
    {
        class Shape { public GraphicsPath Path; public bool Fill, Stroke, Cutout; public float StrokeW; public LineCap Cap; public LineJoin Join; }
        List<Shape> shapes = new List<Shape>();
        RectangleF view;

        static readonly Dictionary<string, SvgIcon> cache = new Dictionary<string, SvgIcon>();
        public static string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons");

        public static SvgIcon Get(string kind)
        {
            SvgIcon ic;
            lock (cache)
            {
                if (cache.TryGetValue(kind, out ic)) return ic;
                ic = null;
                try { var f = Path.Combine(Folder, kind + ".svg"); if (File.Exists(f)) ic = Load(f); } catch { ic = null; }
                cache[kind] = ic;
                return ic;
            }
        }

        static SvgIcon Load(string file)
        {
            var doc = XDocument.Load(file);
            var root = doc.Root;
            var ic = new SvgIcon();
            var vb = (string)root.Attribute("viewBox");
            if (vb != null)
            {
                var n = Nums(vb);
                ic.view = new RectangleF(n[0], n[1], n[2], n[3]);
            }
            else ic.view = new RectangleF(0, 0, F((string)root.Attribute("width"), 24), F((string)root.Attribute("height"), 24));
            var style = new Dictionary<string, string>();
            Walk(root, style, ic, new System.Drawing.Drawing2D.Matrix());
            return ic.shapes.Count > 0 ? ic : null;
        }

        static void Walk(XElement el, Dictionary<string, string> inherited, SvgIcon ic, System.Drawing.Drawing2D.Matrix parentTf)
        {
            var st = new Dictionary<string, string>(inherited);
            foreach (var a in new[] { "fill", "stroke", "stroke-width", "fill-rule", "stroke-linecap", "stroke-linejoin", "opacity" })
            {
                var v = (string)el.Attribute(a);
                if (v != null) st[a] = v.Trim();
            }
            // The glyph is drawn in a single colour, so a light fill on the root (e.g. a white icon exported
            // for dark backgrounds) only means "the glyph colour", not "cut-out".
            if (el.Parent == null && st.ContainsKey("fill") && IsLight(st["fill"])) st["fill"] = "#000";
            // Transforms accumulate down the tree (<g transform> applies to all children).
            var tfm = parentTf.Clone();
            var ownTf = (string)el.Attribute("transform");
            if (ownTf != null) { var om = ParseTransform(ownTf); if (om != null) tfm.Multiply(om, MatrixOrder.Prepend); }
            var css = (string)el.Attribute("style");
            if (css != null)
                foreach (var kv in css.Split(';'))
                {
                    var p = kv.Split(':'); if (p.Length == 2) st[p[0].Trim()] = p[1].Trim();
                }
            string name = el.Name.LocalName;
            if (name == "defs" || name == "title" || name == "desc" || name == "mask" || name == "clipPath") return;

            GraphicsPath gp = null;
            try
            {
                switch (name)
                {
                    case "path": gp = ParsePath((string)el.Attribute("d") ?? ""); break;
                    case "circle":
                        { float cx = A(el, "cx"), cy = A(el, "cy"), r = A(el, "r"); gp = new GraphicsPath(); gp.AddEllipse(cx - r, cy - r, 2 * r, 2 * r); break; }
                    case "ellipse":
                        { float cx = A(el, "cx"), cy = A(el, "cy"), rx = A(el, "rx"), ry = A(el, "ry"); gp = new GraphicsPath(); gp.AddEllipse(cx - rx, cy - ry, 2 * rx, 2 * ry); break; }
                    case "rect":
                        {
                            float x = A(el, "x"), y = A(el, "y"), w = A(el, "width"), h = A(el, "height");
                            float rx = A(el, "rx"), ry = A(el, "ry"); if (rx == 0) rx = ry; if (ry == 0) ry = rx;
                            rx = Math.Min(rx, w / 2); ry = Math.Min(ry, h / 2);
                            gp = new GraphicsPath();
                            if (rx <= 0) gp.AddRectangle(new RectangleF(x, y, w, h));
                            else
                            {
                                gp.AddArc(x, y, 2 * rx, 2 * ry, 180, 90); gp.AddArc(x + w - 2 * rx, y, 2 * rx, 2 * ry, 270, 90);
                                gp.AddArc(x + w - 2 * rx, y + h - 2 * ry, 2 * rx, 2 * ry, 0, 90); gp.AddArc(x, y + h - 2 * ry, 2 * rx, 2 * ry, 90, 90);
                                gp.CloseFigure();
                            }
                            break;
                        }
                    case "line":
                        gp = new GraphicsPath(); gp.AddLine(A(el, "x1"), A(el, "y1"), A(el, "x2"), A(el, "y2")); break;
                    case "polyline":
                    case "polygon":
                        {
                            var n = Nums((string)el.Attribute("points") ?? "");
                            var pts = new List<PointF>(); for (int i = 0; i + 1 < n.Count; i += 2) pts.Add(new PointF(n[i], n[i + 1]));
                            gp = new GraphicsPath(); if (pts.Count > 1) gp.AddLines(pts.ToArray());
                            if (name == "polygon") gp.CloseFigure();
                            break;
                        }
                }
            }
            catch { gp = null; }

            if (gp != null && gp.PointCount > 0)
            {
                string fill = st.ContainsKey("fill") ? st["fill"] : "#000";
                string stroke = st.ContainsKey("stroke") ? st["stroke"] : "none";
                var s = new Shape();
                s.Path = gp;
                s.Fill = fill != "none" && fill != "transparent";
                s.Stroke = stroke != "none" && stroke != "transparent";
                // Beyaz/arka plan rengiyle boyanan parçalar "oyuk" kabul edilir (simge tek renk çizilir).
                s.Cutout = s.Fill && IsLight(fill);
                s.StrokeW = st.ContainsKey("stroke-width") ? F(st["stroke-width"], 1) : 1;
                s.Cap = st.ContainsKey("stroke-linecap") && st["stroke-linecap"] == "round" ? LineCap.Round : st.ContainsKey("stroke-linecap") && st["stroke-linecap"] == "square" ? LineCap.Square : LineCap.Flat;
                s.Join = st.ContainsKey("stroke-linejoin") && st["stroke-linejoin"] == "round" ? LineJoin.Round : st.ContainsKey("stroke-linejoin") && st["stroke-linejoin"] == "bevel" ? LineJoin.Bevel : LineJoin.Miter;
                gp.FillMode = st.ContainsKey("fill-rule") && st["fill-rule"] == "evenodd" ? FillMode.Alternate : FillMode.Winding;
                if (!tfm.IsIdentity) gp.Transform(tfm);
                ic.shapes.Add(s);
            }
            foreach (var c in el.Elements()) Walk(c, st, ic, tfm);
        }

        static bool IsLight(string c)
        {
            c = c.ToLowerInvariant();
            return c == "#fff" || c == "#ffffff" || c == "white";
        }

        static System.Drawing.Drawing2D.Matrix ParseTransform(string t)
        {
            var m = new System.Drawing.Drawing2D.Matrix();
            foreach (System.Text.RegularExpressions.Match mm in System.Text.RegularExpressions.Regex.Matches(t, @"(\w+)\s*\(([^)]*)\)"))
            {
                var n = Nums(mm.Groups[2].Value);
                switch (mm.Groups[1].Value)
                {
                    case "translate": m.Translate(n[0], n.Count > 1 ? n[1] : 0); break;
                    case "scale": m.Scale(n[0], n.Count > 1 ? n[1] : n[0]); break;
                    case "rotate": if (n.Count >= 3) m.RotateAt(n[0], new PointF(n[1], n[2])); else m.Rotate(n[0]); break;
                    case "matrix": if (n.Count == 6) m.Multiply(new System.Drawing.Drawing2D.Matrix(n[0], n[1], n[2], n[3], n[4], n[5])); break;
                }
            }
            return m;
        }

        public void Draw(Graphics g, RectangleF r, Color fg, Color bg)
        {
            float s = Math.Min(r.Width / view.Width, r.Height / view.Height);
            float ox = r.X + (r.Width - view.Width * s) / 2 - view.X * s, oy = r.Y + (r.Height - view.Height * s) / 2 - view.Y * s;
            var st = g.Save();
            g.TranslateTransform(ox, oy); g.ScaleTransform(s, s);
            foreach (var sh in shapes)
            {
                if (sh.Fill) using (var b = new SolidBrush(sh.Cutout ? bg : fg)) g.FillPath(b, sh.Path);
                if (sh.Stroke)
                    using (var p = new Pen(fg, sh.StrokeW) { StartCap = sh.Cap, EndCap = sh.Cap, LineJoin = sh.Join })
                        g.DrawPath(p, sh.Path);
            }
            g.Restore(st);
        }

        // ---------------- yardımcılar
        static float A(XElement el, string n) { return F((string)el.Attribute(n), 0); }
        static float F(string s, float def)
        {
            if (string.IsNullOrEmpty(s)) return def;
            s = s.Replace("px", "").Trim();
            float v; return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        static List<float> Nums(string s)
        {
            var list = new List<float>();
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(s, @"[-+]?(?:\d*\.\d+|\d+\.?)(?:[eE][-+]?\d+)?"))
                list.Add(float.Parse(m.Value, CultureInfo.InvariantCulture));
            return list;
        }

        // SVG yol verisi -> GraphicsPath (M L H V C S Q T A Z, büyük/küçük harf)
        static GraphicsPath ParsePath(string d)
        {
            var gp = new GraphicsPath();
            var toks = System.Text.RegularExpressions.Regex.Matches(d, @"[MmLlHhVvCcSsQqTtAaZz]|[-+]?(?:\d*\.\d+|\d+\.?)(?:[eE][-+]?\d+)?");
            int i = 0; char cmd = 'M';
            PointF cur = PointF.Empty, start = PointF.Empty, lastCtrl = PointF.Empty; char lastCmd = ' ';
            Func<bool> isNum = () => i < toks.Count && !char.IsLetter(toks[i].Value[0]);
            Func<float> num = () => float.Parse(toks[i++].Value, CultureInfo.InvariantCulture);
            bool figureOpen = false;
            while (i < toks.Count)
            {
                if (char.IsLetter(toks[i].Value[0])) cmd = toks[i++].Value[0];
                bool rel = char.IsLower(cmd); char C = char.ToUpperInvariant(cmd);
                switch (C)
                {
                    case 'M':
                        {
                            float x = num(), y = num(); if (rel) { x += cur.X; y += cur.Y; }
                            if (figureOpen) gp.StartFigure();
                            cur = start = new PointF(x, y); figureOpen = true;
                            cmd = rel ? 'l' : 'L'; // sonraki sayılar çizgi
                            lastCmd = 'M'; continue;
                        }
                    case 'L': { float x = num(), y = num(); if (rel) { x += cur.X; y += cur.Y; } var p = new PointF(x, y); gp.AddLine(cur, p); cur = p; break; }
                    case 'H': { float x = num(); if (rel) x += cur.X; var p = new PointF(x, cur.Y); gp.AddLine(cur, p); cur = p; break; }
                    case 'V': { float y = num(); if (rel) y += cur.Y; var p = new PointF(cur.X, y); gp.AddLine(cur, p); cur = p; break; }
                    case 'C':
                        {
                            var c1 = Pt(num(), num(), rel, cur); var c2 = Pt(num(), num(), rel, cur); var p = Pt(num(), num(), rel, cur);
                            gp.AddBezier(cur, c1, c2, p); lastCtrl = c2; cur = p; lastCmd = 'C'; continue;
                        }
                    case 'S':
                        {
                            var c1 = (lastCmd == 'C' || lastCmd == 'S') ? new PointF(2 * cur.X - lastCtrl.X, 2 * cur.Y - lastCtrl.Y) : cur;
                            var c2 = Pt(num(), num(), rel, cur); var p = Pt(num(), num(), rel, cur);
                            gp.AddBezier(cur, c1, c2, p); lastCtrl = c2; cur = p; lastCmd = 'S'; continue;
                        }
                    case 'Q':
                        {
                            var q = Pt(num(), num(), rel, cur); var p = Pt(num(), num(), rel, cur);
                            AddQuad(gp, cur, q, p); lastCtrl = q; cur = p; lastCmd = 'Q'; continue;
                        }
                    case 'T':
                        {
                            var q = (lastCmd == 'Q' || lastCmd == 'T') ? new PointF(2 * cur.X - lastCtrl.X, 2 * cur.Y - lastCtrl.Y) : cur;
                            var p = Pt(num(), num(), rel, cur);
                            AddQuad(gp, cur, q, p); lastCtrl = q; cur = p; lastCmd = 'T'; continue;
                        }
                    case 'A':
                        {
                            float rx = num(), ry = num(), rot = num(), large = num(), sweep = num();
                            var p = Pt(num(), num(), rel, cur);
                            AddArc(gp, cur, p, rx, ry, rot, large != 0, sweep != 0); cur = p; break;
                        }
                    case 'Z':
                        gp.CloseFigure(); cur = start; figureOpen = false; lastCmd = 'Z';
                        while (isNum()) i++; // Z'den sonra hatalı sayı varsa atla (sonsuz döngü olmasın)
                        continue;
                    default: i++; break;
                }
                lastCmd = C;
            }
            return gp;
        }

        static PointF Pt(float x, float y, bool rel, PointF cur) { return rel ? new PointF(cur.X + x, cur.Y + y) : new PointF(x, y); }

        static void AddQuad(GraphicsPath gp, PointF p0, PointF q, PointF p)
        {
            var c1 = new PointF(p0.X + 2f / 3 * (q.X - p0.X), p0.Y + 2f / 3 * (q.Y - p0.Y));
            var c2 = new PointF(p.X + 2f / 3 * (q.X - p.X), p.Y + 2f / 3 * (q.Y - p.Y));
            gp.AddBezier(p0, c1, c2, p);
        }

        // SVG eliptik yay -> Bezier parçaları (W3C uygulama notu F.6)
        static void AddArc(GraphicsPath gp, PointF p0, PointF p1, float rx, float ry, float angleDeg, bool large, bool sweep)
        {
            if (rx == 0 || ry == 0 || (p0.X == p1.X && p0.Y == p1.Y)) { gp.AddLine(p0, p1); return; }
            double phi = angleDeg * Math.PI / 180, cos = Math.Cos(phi), sin = Math.Sin(phi);
            double dx = (p0.X - p1.X) / 2.0, dy = (p0.Y - p1.Y) / 2.0;
            double x1 = cos * dx + sin * dy, y1 = -sin * dx + cos * dy;
            double Rx = Math.Abs(rx), Ry = Math.Abs(ry);
            double lam = x1 * x1 / (Rx * Rx) + y1 * y1 / (Ry * Ry);
            if (lam > 1) { Rx *= Math.Sqrt(lam); Ry *= Math.Sqrt(lam); }
            double num = Rx * Rx * Ry * Ry - Rx * Rx * y1 * y1 - Ry * Ry * x1 * x1, den = Rx * Rx * y1 * y1 + Ry * Ry * x1 * x1;
            double co = Math.Sqrt(Math.Max(0, num / den)) * (large == sweep ? -1 : 1);
            double cxp = co * Rx * y1 / Ry, cyp = -co * Ry * x1 / Rx;
            double cx = cos * cxp - sin * cyp + (p0.X + p1.X) / 2.0, cy = sin * cxp + cos * cyp + (p0.Y + p1.Y) / 2.0;
            Func<double, double, double, double, double> ang = (ux, uy, vx, vy) =>
            {
                double a = Math.Atan2(ux * vy - uy * vx, ux * vx + uy * vy); return a;
            };
            double t1 = ang(1, 0, (x1 - cxp) / Rx, (y1 - cyp) / Ry);
            double dt = ang((x1 - cxp) / Rx, (y1 - cyp) / Ry, (-x1 - cxp) / Rx, (-y1 - cyp) / Ry);
            if (!sweep && dt > 0) dt -= 2 * Math.PI; else if (sweep && dt < 0) dt += 2 * Math.PI;
            int segs = (int)Math.Ceiling(Math.Abs(dt) / (Math.PI / 2));
            double step = dt / segs, k = 4.0 / 3 * Math.Tan(step / 4);
            PointF prev = p0;
            for (int s = 0; s < segs; s++)
            {
                double a1 = t1 + s * step, a2 = a1 + step;
                double c1x = Math.Cos(a1) - k * Math.Sin(a1), c1y = Math.Sin(a1) + k * Math.Cos(a1);
                double c2x = Math.Cos(a2) + k * Math.Sin(a2), c2y = Math.Sin(a2) - k * Math.Cos(a2);
                Func<double, double, PointF> map = (ux, uy) => new PointF((float)(cx + cos * Rx * ux - sin * Ry * uy), (float)(cy + sin * Rx * ux + cos * Ry * uy));
                var e = (s == segs - 1) ? p1 : map(Math.Cos(a2), Math.Sin(a2));
                gp.AddBezier(prev, map(c1x, c1y), map(c2x, c2y), e);
                prev = e;
            }
        }
    }
}
