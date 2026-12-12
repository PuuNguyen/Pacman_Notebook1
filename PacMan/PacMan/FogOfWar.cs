using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace PacMan.Core
{
    public enum FogState { Preview, Closing, Playing }

    /// <summary>
    /// Sương mù: xem toàn map -> tối dần từ ngoài vào -> chỉ còn vùng sáng quanh Pacman.
    /// Ăn viên S thì vùng sáng được mở rộng trong BoostDuration giây.
    /// </summary>
    public class FogOfWar
    {
        // ===== Chỉnh độ khó tại đây =====
        private const float PreviewTime = 4f;        // giây xem toàn map để ghi nhớ
        private const float CloseTime = 5f;          // giây để sương mù thu từ ngoài vào
        private const float SoftEdge = 0.30f;        // độ mờ của viền (0..1)
        private const float MinRadiusTiles = 4f;     // bán kính vùng sáng bình thường (ô)
        private const float BoostRadiusTiles = 9f;   // bán kính khi đang mở rộng (ô)
        private const float BoostDuration = 3f;      // thời gian mở rộng (giây)
        private const float GrowTilesPerSec = 12f;   // tốc độ nở ra (ô/giây)
        private const float ShrinkTilesPerSec = 6f;  // tốc độ co lại (ô/giây)

        private readonly float minRadius;
        private readonly float boostRadius;
        private readonly float growSpeed;
        private readonly float shrinkSpeed;

        private float timer;
        private float radius;
        private float closeSpeed;
        private float boostTimer;

        public FogState State { get; private set; }
        public float PreviewRemaining => Math.Max(0f, PreviewTime - timer);

        public FogOfWar(int tileSize)
        {
            minRadius = tileSize * MinRadiusTiles;
            boostRadius = tileSize * BoostRadiusTiles;
            growSpeed = tileSize * GrowTilesPerSec;
            shrinkSpeed = tileSize * ShrinkTilesPerSec;
            Reset();
        }

        public void Reset()
        {
            State = FogState.Preview;
            timer = 0f;
            boostTimer = 0f;
            radius = 0f;
        }

        /// <summary>Gọi khi Pacman ăn viên S: mở rộng vùng sáng BoostDuration giây.</summary>
        public void CollectLight() => boostTimer = BoostDuration;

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
                float maxRadius = MathF.Sqrt(dx * dx + dy * dy) / (1f - SoftEdge);
                maxRadius = Math.Max(maxRadius, boostRadius + 1f);
                radius = maxRadius;
                closeSpeed = (maxRadius - minRadius) / CloseTime;
                State = FogState.Closing;
                return;
            }

            if (boostTimer > 0f) boostTimer = Math.Max(0f, boostTimer - dt);
            bool boosted = boostTimer > 0f;

            if (State == FogState.Closing)
            {
                // Đang ăn S thì sương mù tạm dừng thu
                if (!boosted)
                    radius = Math.Max(minRadius, radius - closeSpeed * dt);
                if (radius <= minRadius) State = FogState.Playing;
                return;
            }

            // Playing: nở/co về bán kính mục tiêu
            float target = boosted ? boostRadius : minRadius;
            if (radius < target) radius = Math.Min(target, radius + growSpeed * dt);
            else if (radius > target) radius = Math.Max(target, radius - shrinkSpeed * dt);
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