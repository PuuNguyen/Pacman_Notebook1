using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace PacMan.Core
{
    public enum FogState { Preview, Closing, Playing }

    /// <summary>
    /// Sương mù: xem toàn map -> tối dần từ ngoài vào -> chỉ còn vùng sáng quanh Pacman.
    /// Ăn viên ánh sáng ('L') thì vùng sáng nở ra rồi từ từ co lại.
    /// </summary>
    public class FogOfWar
    {
        // ===== Chỉnh độ khó tại đây =====
        private const float PreviewTime = 4f;     // giây xem toàn map để ghi nhớ
        private const float CloseTime = 5f;       // giây để sương mù thu từ ngoài vào
        private const float SoftEdge = 0.30f;     // độ mờ của viền (0..1)
        private const float MinRadiusTiles = 3f;  // bán kính vùng sáng nhỏ nhất (ô)
        private const float OrbBonusTiles = 4f;   // mỗi viên sáng nở thêm (ô)
        private const float DecayTilesPerSec = 0.8f; // tốc độ co lại sau khi ăn viên (ô/giây)
        private const float GrowTilesPerSec = 12f;   // tốc độ nở khi ăn viên (ô/giây)

        private readonly float minRadius;
        private readonly float orbBonus;
        private readonly float decaySpeed;
        private readonly float growSpeed;

        private float timer;
        private float radius;
        private float maxRadius;
        private float closeSpeed;
        private float pendingLight;

        public FogState State { get; private set; }
        public float PreviewRemaining => Math.Max(0f, PreviewTime - timer);

        public FogOfWar(int tileSize)
        {
            minRadius = tileSize * MinRadiusTiles;
            orbBonus = tileSize * OrbBonusTiles;
            decaySpeed = tileSize * DecayTilesPerSec;
            growSpeed = tileSize * GrowTilesPerSec;
            Reset();
        }

        public void Reset()
        {
            State = FogState.Preview;
            timer = 0f;
            pendingLight = 0f;
            radius = 0f;
        }

        public void CollectLight() => pendingLight += orbBonus;

        /// <param name="center">Tâm Pacman (pixel)</param>
        /// <param name="map">Hình chữ nhật bao toàn bộ map (pixel)</param>
        public void Update(float dt, PointF center, RectangleF map)
        {
            if (State == FogState.Preview)
            {
                timer += dt;
                if (timer < PreviewTime) return;

                // Vòng tròn đủ lớn để phủ hết map (kể cả viền mờ) lúc bắt đầu thu
                float dx = Math.Max(center.X - map.Left, map.Right - center.X);
                float dy = Math.Max(center.Y - map.Top, map.Bottom - center.Y);
                maxRadius = MathF.Sqrt(dx * dx + dy * dy) / (1f - SoftEdge);
                maxRadius = Math.Max(maxRadius, minRadius + 1f);
                radius = maxRadius;
                closeSpeed = (maxRadius - minRadius) / CloseTime;
                State = FogState.Closing;
                return;
            }

            if (pendingLight > 0f)
            {
                float step = Math.Min(pendingLight, growSpeed * dt);
                pendingLight -= step;
                radius = Math.Min(radius + step, maxRadius);
                return;
            }

            float speed = State == FogState.Closing ? closeSpeed : decaySpeed;
            radius = Math.Max(minRadius, radius - speed * dt);
            if (radius <= minRadius) State = FogState.Playing;
        }

        /// <summary>Vẽ sau cùng (sau map, ma, Pacman).</summary>
        public void Draw(Graphics g, PointF center, RectangleF map)
        {
            if (State == FogState.Preview) return;

            GraphicsState saved = g.Save();
            g.SetClip(map);

            var circle = new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);

            // 1. Đen kịt ngoài vòng tròn
            using (var outside = new GraphicsPath(FillMode.Alternate))
            {
                outside.AddRectangle(map);
                outside.AddEllipse(RectangleF.Inflate(circle, -1f, -1f));
                g.FillPath(Brushes.Black, outside);
            }

            // 2. Viền mờ trong vòng tròn (0 = mép ngoài, 1 = tâm)
            using (var inside = new GraphicsPath())
            {
                inside.AddEllipse(circle);
                using var brush = new PathGradientBrush(inside)
                {
                    CenterPoint = center,
                    InterpolationColors = new ColorBlend
                    {
                        Positions = new[] { 0f, SoftEdge, 1f },
                        Colors = new[] { Color.Black, Color.FromArgb(0, 0, 0, 0), Color.FromArgb(0, 0, 0, 0) }
                    }
                };
                g.FillPath(brush, inside);
            }

            g.Restore(saved);
        }

        /// <summary>Chữ đếm ngược trong lúc xem map.</summary>
        public void DrawPreviewHint(Graphics g, RectangleF map)
        {
            if (State != FogState.Preview) return;

            string text = $"GHI NHỚ BẢN ĐỒ!  {Math.Ceiling(PreviewRemaining):0}";
            using var font = new Font("Consolas", 14, FontStyle.Bold);
            using var back = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            SizeF size = g.MeasureString(text, font);
            var box = new RectangleF(map.Left + (map.Width - size.Width) / 2 - 10, map.Top + 6,
                                     size.Width + 20, size.Height + 6);
            g.FillRectangle(back, box);
            g.DrawString(text, font, Brushes.Gold, box.Left + 10, box.Top + 3);
        }
    }
}