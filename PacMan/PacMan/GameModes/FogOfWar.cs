using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

namespace PacMan.GameModes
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
        private const float SoftEdge = 0.30f;        // độ mờ của viền
        private const float MinRadiusTiles = 4f;     // bán kính vùng sáng bình thường
        private const float BoostRadiusTiles = 9f;   // bán kính khi ăn viên đầu
        private const float ExtraBoostRadiusTiles = 2f; // cộng thêm mỗi viên nối tiếp
        private const float MaxBoostRadiusTiles = 13f;  // trần bán kính tối đa
        private const float BoostDuration = 3f;      // thời gian mở rộng ban đầu
        private const float ExtraBoostDuration = 2f; // cộng thêm thời gian mỗi viên nối tiếp
        private const float MaxBoostDuration = 6f;   // trần thời gian mở rộng tối đa
        private const float GrowTilesPerSec = 12f;   // tốc độ nở ra
        private const float ShrinkTilesPerSec = 6f;  // tốc độ co lại

        private readonly float minRadius;
        private readonly float boostRadius;
        private readonly float extraBoostRadius;
        private readonly float maxBoostRadius;
        private readonly float growSpeed;
        private readonly float shrinkSpeed;

        private float timer;
        private float radius;
        private float closeSpeed;
        private float boostTimer;
        private float currentBoostRadius;

        public FogState State { get; private set; }
        public float PreviewRemaining => Math.Max(0f, PreviewTime - timer);

        public FogOfWar(int tileSize)
        {
            minRadius = tileSize * MinRadiusTiles;
            boostRadius = tileSize * BoostRadiusTiles;
            extraBoostRadius = tileSize * ExtraBoostRadiusTiles;
            maxBoostRadius = tileSize * MaxBoostRadiusTiles;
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
            currentBoostRadius = boostRadius;
        }

        /// <summary>Gọi khi Pacman ăn viên S: mở rộng vùng sáng, ăn nối tiếp sẽ cộng thêm có trần.</summary>
        public void CollectLight()
        {
            bool isCombo = boostTimer > 0f || (State == FogState.Playing && radius > minRadius);
            if (State == FogState.Closing && radius < boostRadius)
                State = FogState.Playing;

            if (isCombo)
            {
                currentBoostRadius = Math.Min(
                    maxBoostRadius,
                    Math.Max(boostRadius, currentBoostRadius) + extraBoostRadius);
                boostTimer = Math.Min(
                    MaxBoostDuration,
                    boostTimer > 0f ? boostTimer + ExtraBoostDuration : BoostDuration);
            }
            else
            {
                currentBoostRadius = boostRadius;
                boostTimer = BoostDuration;
            }
        }

        /// <param name="center">Tâm Pacman (pixel)</param>
        /// <param name="map">Hình chữ nhật bao toàn bộ map (pixel)</param>
        public void Update(float dt, IReadOnlyList<PointF> centers, RectangleF map)
        {
            if (State == FogState.Preview)
            {
                timer += dt;
                if (timer < PreviewTime) return;

                // Vòng tròn đủ lớn để phủ hết map từ MỌI tâm sáng
                float maxRadius = 0f;
                foreach (PointF c in centers)
                {
                    float dx = Math.Max(c.X - map.Left, map.Right - c.X);
                    float dy = Math.Max(c.Y - map.Top, map.Bottom - c.Y);
                    maxRadius = Math.Max(maxRadius, MathF.Sqrt(dx * dx + dy * dy) / (1f - SoftEdge));
                }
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
                if (boosted)
                {
                    if (radius < currentBoostRadius)
                        State = FogState.Playing;
                }
                else
                {
                    radius = Math.Max(minRadius, radius - closeSpeed * dt);
                    if (radius <= minRadius)
                        State = FogState.Playing;
                }
                return;
            }

            float target = boosted ? currentBoostRadius : minRadius;
            if (radius < target) radius = Math.Min(target, radius + growSpeed * dt);
            else if (radius > target) radius = Math.Max(target, radius - shrinkSpeed * dt);

            if (!boosted && radius <= minRadius)
                currentBoostRadius = boostRadius;
        }

        /// <summary>Vẽ sau cùng (sau map, ma, Pacman).</summary>
        private static RectangleF Circle(PointF c, float r) => new(c.X - r, c.Y - r, r * 2, r * 2);
        public void Draw(Graphics g, IReadOnlyList<PointF> centers, RectangleF map)
        {
            if (State == FogState.Preview) return;

            GraphicsState saved = g.Save();
            g.SetClip(map);

            // 1. Đen kịt ngoài hợp của các vòng tròn
            using (var dark = new Region(map))
            {
                foreach (PointF c in centers)
                {
                    using var hole = new GraphicsPath();
                    hole.AddEllipse(Circle(c, radius - 1f));
                    dark.Exclude(hole);
                }
                g.FillRegion(Brushes.Black, dark);
            }

            // 2. Viền mờ của từng vòng (không đè lên lõi sáng của vòng khác)
            float coreRadius = radius * (1f - SoftEdge);
            for (int i = 0; i < centers.Count; i++)
            {
                GraphicsState ringState = g.Save();
                for (int j = 0; j < centers.Count; j++)
                {
                    if (j == i) continue;
                    using var core = new GraphicsPath();
                    core.AddEllipse(Circle(centers[j], coreRadius));
                    using var coreRegion = new Region(core);
                    g.ExcludeClip(coreRegion);
                }

                using var inside = new GraphicsPath();
                inside.AddEllipse(Circle(centers[i], radius));
                using var brush = new PathGradientBrush(inside)
                {
                    CenterPoint = centers[i],
                    InterpolationColors = new ColorBlend
                    {
                        Positions = new[] { 0f, SoftEdge, 1f },
                        Colors = new[] { Color.Black, Color.FromArgb(0, 0, 0, 0), Color.FromArgb(0, 0, 0, 0) }
                    }
                };
                g.FillPath(brush, inside);
                g.Restore(ringState);
            }

            g.Restore(saved);
        }

        /// <summary>Chữ đếm ngược trong lúc xem map.</summary>
        public void DrawPreviewHint(Graphics g, RectangleF map)
        {
            if (State != FogState.Preview) return;

            string text = $"GHI NHỚ BẢN ĐỒ!  {Math.Ceiling(PreviewRemaining):0}";
            //using var font = new Font("Consolas", 14, FontStyle.Bold);
            using var back = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            SizeF size = g.MeasureString(text, GameFonts.Hud);
            var box = new RectangleF(map.Left + (map.Width - size.Width) / 2 - 10, map.Top + 6,
                                     size.Width + 20, size.Height + 6);
            g.FillRectangle(back, box);
            g.DrawString(text, GameFonts.Hud, Brushes.Gold, box.Left + 10, box.Top + 3);
        }
    }
}