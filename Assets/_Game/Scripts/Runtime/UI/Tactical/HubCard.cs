using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI.Tactical
{
    /// Formes de l'accueil : polygones convexes remplis d'un dégradé libre (ou d'une image), halo et liserés.
    public static class HubShapes
    {
        /// Remplit `poly` par petites bandes : la couleur est calculée en chaque point, l'image suit la forme.
        public static void Fill(MeshGenerationContext mgc, Vector2[] poly, Func<Vector2, Color> color, Texture texture = null, Func<Vector2, Vector2> uv = null)
        {
            const int columns = 24, rows = 8;
            float min = float.MaxValue, max = float.MinValue;
            foreach (var p in poly) { min = Mathf.Min(min, p.x); max = Mathf.Max(max, p.x); }
            if (max - min < 1f) return;
            var xs = new List<float>();
            for (int i = 0; i <= columns; i++) xs.Add(Mathf.Lerp(min, max, i / (float)columns));
            foreach (var p in poly) xs.Add(p.x); // les cassures du biseau tombent juste
            xs.Sort();
            for (int i = xs.Count - 1; i > 0; i--) if (xs[i] - xs[i - 1] < 0.05f) xs.RemoveAt(i);

            var mesh = mgc.Allocate(xs.Count * (rows + 1), (xs.Count - 1) * rows * 6, texture);
            Rect region = mesh.uvRegion;
            foreach (float x in xs)
            {
                Span(poly, Mathf.Clamp(x, min + 0.02f, max - 0.02f), out float top, out float bottom);
                for (int r = 0; r <= rows; r++)
                {
                    var p = new Vector2(x, Mathf.Lerp(top, bottom, r / (float)rows));
                    var t = uv != null ? uv(p) : Vector2.zero;
                    mesh.SetNextVertex(new Vertex
                    {
                        position = new Vector3(p.x, p.y, Vertex.nearZ), tint = color(p),
                        uv = new Vector2(region.x + t.x * region.width, region.y + t.y * region.height),
                    });
                }
            }
            for (int c = 0; c < xs.Count - 1; c++)
                for (int r = 0; r < rows; r++)
                {
                    int a = c * (rows + 1) + r, b = a + rows + 1;
                    mesh.SetNextIndex((ushort)a); mesh.SetNextIndex((ushort)b); mesh.SetNextIndex((ushort)(b + 1));
                    mesh.SetNextIndex((ushort)a); mesh.SetNextIndex((ushort)(b + 1)); mesh.SetNextIndex((ushort)(a + 1));
                }
        }

        static void Span(Vector2[] poly, float x, out float top, out float bottom)
        {
            top = float.MaxValue; bottom = float.MinValue;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                if (Mathf.Abs(a.x - b.x) < 1e-4f || x < Mathf.Min(a.x, b.x) || x > Mathf.Max(a.x, b.x)) continue;
                float y = Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x));
                top = Mathf.Min(top, y); bottom = Mathf.Max(bottom, y);
            }
            if (top > bottom) top = bottom = 0f;
        }

        public static void Stroke(Painter2D painter, Vector2[] poly, Color color, float width)
        {
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            painter.MoveTo(poly[0]);
            for (int i = 1; i < poly.Length; i++) painter.LineTo(poly[i]);
            painter.ClosePath();
            painter.Stroke();
        }

        /// Halo : traits de plus en plus larges et transparents, à dessiner avant le remplissage.
        public static void Glow(Painter2D painter, Vector2[] poly, Color color, float reach)
        {
            for (int i = 6; i >= 1; i--) Stroke(painter, poly, new Color(color.r, color.g, color.b, color.a * 0.16f), reach * i / 3f);
        }

        public static void Line(Painter2D painter, Vector2 a, Vector2 b, Color color, float width)
        {
            painter.strokeColor = color; painter.lineWidth = width; painter.lineCap = LineCap.Round;
            painter.BeginPath(); painter.MoveTo(a); painter.LineTo(b); painter.Stroke();
        }

        /// Quadrilatère aux coins coupés. `inset` : décalage vers l'intérieur des coins haut-gauche, haut-droit, bas-droit, bas-gauche.
        public static Vector2[] Bevel(float w, float h, float cut, Vector2[] inset, float shrink = 0f)
        {
            var c = new[]
            {
                new Vector2(inset[0].x + shrink, inset[0].y + shrink), new Vector2(w - inset[1].x - shrink, inset[1].y + shrink),
                new Vector2(w - inset[2].x - shrink, h - inset[2].y - shrink), new Vector2(inset[3].x + shrink, h - inset[3].y - shrink),
            };
            var points = new Vector2[8];
            for (int i = 0; i < 4; i++)
            {
                Vector2 before = c[(i + 3) % 4], after = c[(i + 1) % 4];
                points[i * 2] = c[i] + (before - c[i]).normalized * cut;
                points[i * 2 + 1] = c[i] + (after - c[i]).normalized * cut;
            }
            return points;
        }
    }

    /// Bouton de l'accueil dont le fond est entièrement dessiné : le thème par défaut n'ajoute rien.
    public abstract class HubButton : Button
    {
        protected HubButton()
        {
            generateVisualContent += OnDraw;
            style.backgroundColor = Color.clear;
            style.borderTopWidth = style.borderBottomWidth = style.borderLeftWidth = style.borderRightWidth = 0f;
        }

        void OnDraw(MeshGenerationContext mgc)
        {
            if (layout.width >= 1f && layout.height >= 1f) Draw(mgc, layout.width, layout.height);
        }

        protected abstract void Draw(MeshGenerationContext mgc, float w, float h);

        /// Prend la place d'un bouton du UXML : même nom, mêmes classes, mêmes enfants (voir TacticalUiKit).
        public T Replace<T>(VisualElement root, string placeholder) where T : HubButton
        {
            var old = root.Q<Button>(placeholder);
            if (old == null || old.parent == null) return null;
            name = placeholder;
            foreach (var c in old.GetClasses()) AddToClassList(c);
            foreach (var child in new List<VisualElement>(old.Children())) Add(child);
            old.parent.Insert(old.parent.IndexOf(old), this);
            old.RemoveFromHierarchy();
            return (T)this;
        }
    }

    /// Carte violette biseautée. L'image de droite vient du style (`--hub-picture`) : elle change avec une classe USS.
    public class HubCard : HubButton
    {
        static readonly CustomStyleProperty<Texture2D> PictureProperty = new CustomStyleProperty<Texture2D>("--hub-picture");

        static readonly Color Dark = new Color(0.075f, 0.067f, 0.15f, 0.97f), Violet = new Color(0.40f, 0.16f, 0.74f, 0.97f);
        static readonly Color Edge = new Color(0.84f, 0.76f, 1f), Halo = new Color(0.55f, 0.25f, 1f), Accent = new Color(0.80f, 0.58f, 1f);

        public float Cut = 26f;
        /// Carte discrète (joueur) : ni halo, ni barre lumineuse.
        public bool Quiet;
        /// Ligne de séparation au-dessus du titre (Boutique), en part de la hauteur ; 0 = aucune.
        public float Shelf;
        public Vector2[] Inset = new Vector2[4];

        public Texture2D Picture { get; private set; }

        public HubCard() => RegisterCallback<CustomStyleResolvedEvent>(e =>
        {
            Picture = e.customStyle.TryGetValue(PictureProperty, out var picture) ? picture : null;
            MarkDirtyRepaint();
        });

        protected override void Draw(MeshGenerationContext mgc, float w, float h)
        {
            var poly = HubShapes.Bevel(w, h, Cut, Inset);
            var painter = mgc.painter2D;
            if (Quiet)
            {
                HubShapes.Fill(mgc, poly, p => Color.Lerp(new Color(0.16f, 0.15f, 0.25f, 0.95f), new Color(0.10f, 0.09f, 0.17f, 0.95f), p.y / h));
                HubShapes.Stroke(painter, poly, new Color(0.72f, 0.66f, 0.9f, 0.9f), 2.5f);
                return;
            }

            HubShapes.Glow(painter, poly, Halo, 9f);
            HubShapes.Fill(mgc, poly, p =>
            {
                float left = Mathf.Pow(1f - Mathf.Clamp01(p.x / (w * 0.42f)), 1.6f) * 0.75f;
                float foot = Mathf.Pow(Mathf.Clamp01(p.y / h), 5f) * 0.55f;
                return Color.Lerp(Dark, Violet, Mathf.Max(left, foot));
            });
            if (Picture != null)
            {
                // L'image couvre la moitié droite et se fond vers le titre.
                float from = w * 0.30f, width = w - from, aspect = Picture.width / (float)Picture.height, box = width / h;
                Vector2 scale = aspect > box ? new Vector2(box / aspect, 1f) : new Vector2(1f, aspect / box);
                HubShapes.Fill(mgc, poly,
                    p => new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, w * 0.62f, p.x))), Picture,
                    p => new Vector2(0.5f + ((p.x - from) / width - 0.5f) * scale.x, 0.5f - (p.y / h - 0.5f) * scale.y));
            }
            HubShapes.Stroke(painter, HubShapes.Bevel(w, h, Cut * 0.86f, Inset, 11f), new Color(0.62f, 0.36f, 1f, 0.42f), 2f);
            HubShapes.Stroke(painter, poly, Edge, 4f);
            if (Shelf > 0f)
            {
                float y = h * Shelf;
                var line = new Color(0.62f, 0.36f, 1f, 0.75f);
                HubShapes.Line(painter, new Vector2(w * 0.13f, y), new Vector2(w * 0.955f, y), line, 2f);
                HubShapes.Line(painter, new Vector2(w * 0.13f, y), new Vector2(w * 0.055f, y + h * 0.14f), line, 2f);
            }
            float x = Mathf.Lerp(Inset[0].x, Inset[3].x, 0.62f) + 14f;
            HubShapes.Line(painter, new Vector2(x, h * 0.50f), new Vector2(x, h * 0.76f), new Color(Halo.r, Halo.g, Halo.b, 0.55f), 11f);
            HubShapes.Line(painter, new Vector2(x, h * 0.50f), new Vector2(x, h * 0.76f), Color.Lerp(Accent, Color.white, 0.45f), 4.5f);
        }
    }

    /// Gros bouton doré « JOUER » : hexagone allongé, monture de bronze et liseré lumineux.
    public class HubPlayButton : HubButton
    {
        static Vector2[] Hexagon(float w, float h, float shrink)
        {
            float point = h * 0.42f, s = shrink;
            return new[]
            {
                new Vector2(s * 1.5f, h * 0.5f), new Vector2(point + s * 0.6f, s), new Vector2(w - point - s * 0.6f, s),
                new Vector2(w - s * 1.5f, h * 0.5f), new Vector2(w - point - s * 0.6f, h - s), new Vector2(point + s * 0.6f, h - s),
            };
        }

        protected override void Draw(MeshGenerationContext mgc, float w, float h)
        {
            var painter = mgc.painter2D;
            var outer = Hexagon(w, h, 0f);
            HubShapes.Glow(painter, outer, new Color(1f, 0.72f, 0.12f), 13f);
            HubShapes.Fill(mgc, outer, p => Color.Lerp(new Color(0.62f, 0.38f, 0.10f), new Color(0.30f, 0.17f, 0.05f), p.y / h));
            HubShapes.Stroke(painter, outer, new Color(1f, 0.80f, 0.30f, 0.9f), 2.5f);
            var inner = Hexagon(w, h, 13f);
            HubShapes.Fill(mgc, inner, p =>
            {
                float y = p.y / h, x = Mathf.Abs(p.x / w - 0.5f) * 2f;
                var c = Color.Lerp(new Color(1f, 0.80f, 0.13f), new Color(0.93f, 0.55f, 0.02f), Mathf.SmoothStep(0f, 1f, y));
                return Color.Lerp(c, new Color(1f, 0.90f, 0.42f), Mathf.Clamp01(x - 0.55f) * 0.9f);
            });
            HubShapes.Stroke(painter, inner, new Color(1f, 0.93f, 0.40f, 0.45f), 9f);
            HubShapes.Stroke(painter, inner, new Color(1f, 0.97f, 0.72f), 3.5f);
            // Éclats au milieu des bords haut et bas.
            HubShapes.Line(painter, new Vector2(w * 0.16f, 13f), new Vector2(w * 0.34f, 13f), Color.white, 4f);
            HubShapes.Line(painter, new Vector2(w * 0.60f, 13f), new Vector2(w * 0.78f, 13f), Color.white, 4f);
            HubShapes.Line(painter, new Vector2(w * 0.40f, h - 13f), new Vector2(w * 0.60f, h - 13f), Color.white, 4f);
        }
    }

    /// Cibles de tir de la carte Entraînement.
    public class HubTargets : VisualElement
    {
        public HubTargets()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += mgc =>
            {
                float w = layout.width, h = layout.height;
                if (w < 1f || h < 1f) return;
                Target(mgc.painter2D, new Vector2(w * 0.17f, h * 0.66f), h * 0.60f, 0.45f);
                Target(mgc.painter2D, new Vector2(w * 0.82f, h * 0.84f), h * 0.74f, 0.8f);
                Target(mgc.painter2D, new Vector2(w * 0.50f, h * 0.97f), h * 0.94f, 1f);
            };
        }

        /// `foot` : milieu du pied ; `light` : les plus lointaines sont plus sombres.
        static void Target(Painter2D p, Vector2 foot, float size, float light)
        {
            Color Shade(float r, float g, float b) => new Color(r * light, g * light, b * light);
            Vector2 At(float x, float y) => foot + new Vector2(x, -y) * size;
            void Shape(Color color, params Vector2[] points)
            {
                p.fillColor = color; p.BeginPath(); p.MoveTo(points[0]);
                for (int i = 1; i < points.Length; i++) p.LineTo(points[i]);
                p.ClosePath(); p.Fill();
            }
            void Disc(Color color, float y, float radius) { p.fillColor = color; p.BeginPath(); p.Arc(At(0f, y), radius * size, 0f, 360f); p.Fill(); }

            var wood = Shade(0.86f, 0.70f, 0.47f);
            var board = Shade(0.13f, 0.12f, 0.17f);
            Shape(wood, At(-0.30f, 0f), At(0.30f, 0f), At(0.30f, 0.05f), At(-0.30f, 0.05f));
            Shape(wood, At(-0.24f, 0.05f), At(0.24f, 0.05f), At(0.24f, 0.66f), At(0.12f, 0.74f), At(-0.12f, 0.74f), At(-0.24f, 0.66f));
            Shape(wood, At(-0.05f, 0.70f), At(0.05f, 0.70f), At(0.05f, 0.80f), At(-0.05f, 0.80f));
            Disc(wood, 0.87f, 0.115f);
            Disc(board, 0.87f, 0.07f);
            Shape(board, At(-0.19f, 0.12f), At(0.19f, 0.12f), At(0.19f, 0.63f), At(0.10f, 0.69f), At(-0.10f, 0.69f), At(-0.19f, 0.63f));
            p.strokeColor = wood; p.lineWidth = Mathf.Max(1f, size * 0.012f);
            foreach (float r in new[] { 0.16f, 0.11f }) { p.BeginPath(); p.Arc(At(0f, 0.38f), r * size, 0f, 360f); p.Stroke(); }
            Disc(Shade(0.93f, 0.25f, 0.18f), 0.38f, 0.055f);
            Disc(wood, 0.38f, 0.02f);
        }
    }
}
