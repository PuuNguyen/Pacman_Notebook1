using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;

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
        private const float CloseTime = 2.5f;        // giây để sương mù thu từ ngoài vào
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

        private const int MaskScale = 3;
        private Bitmap? fogMask;
        private byte[]? maskBytes;
        private int maskWidth;
        private int maskHeight;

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

        private float ComputeInitialMaxRadius(IReadOnlyList<PointF> centers, RectangleF map)
        {
            if (centers.Count == 0 || map.Width <= 0f || map.Height <= 0f)
                return minRadius + 1f;

            const int steps = 24;
            float maxMinDistSq = 0f;
            for (int sy = 0; sy <= steps; sy++)
            {
                float y = map.Top + map.Height * sy / steps;
                for (int sx = 0; sx <= steps; sx++)
                {
                    float x = map.Left + map.Width * sx / steps;
                    float minDistSq = float.MaxValue;
                    for (int k = 0; k < centers.Count; k++)
                    {
                        float dx = x - centers[k].X;
                        float dy = y - centers[k].Y;
                        float distSq = dx * dx + dy * dy;
                        if (distSq < minDistSq)
                            minDistSq = distSq;
                    }

                    if (minDistSq > maxMinDistSq)
                        maxMinDistSq = minDistSq;
                }
            }

            return Math.Max(minRadius + 1f, MathF.Sqrt(maxMinDistSq) / (1f - SoftEdge));
        }

        /// <param name="center">Tâm Pacman (pixel)</param>
        /// <param name="map">Hình chữ nhật bao toàn bộ map (pixel)</param>
        public void Update(float dt, IReadOnlyList<PointF> centers, RectangleF map)
        {
            if (State == FogState.Preview)
            {
                timer += dt;
                if (timer < PreviewTime) return;

                // Vòng tròn vừa đủ để phủ hết map theo tâm sáng GẦN NHẤT
                float maxRadius = ComputeInitialMaxRadius(centers, map);
                radius = maxRadius;
                closeSpeed = (maxRadius - minRadius) / CloseTime;
                State = FogState.Closing;
                return;
            }

            if (boostTimer > 0f) boostTimer = Math.Max(0f, boostTimer - dt);
            bool boosted = boostTimer > 0f;

            if (State == FogState.Closing)
            {
                float stopRadius = boosted ? currentBoostRadius : minRadius;
                radius = Math.Max(stopRadius, radius - closeSpeed * dt);
                if (radius <= stopRadius)
                    State = FogState.Playing;
                return;
            }

            float target = boosted ? currentBoostRadius : minRadius;
            if (radius < target) radius = Math.Min(target, radius + growSpeed * dt);
            else if (radius > target) radius = Math.Max(target, radius - shrinkSpeed * dt);

            if (!boosted && radius <= minRadius)
                currentBoostRadius = boostRadius;
        }

        /// <summary>Vẽ sau cùng (sau map, ma, Pacman).</summary>
        public void Draw(Graphics g, IReadOnlyList<PointF> centers, RectangleF map)
        {
            if (State == FogState.Preview || centers.Count == 0 || map.Width <= 0f || map.Height <= 0f)
                return;

            int targetWidth = Math.Max(1, (int)MathF.Ceiling(map.Width / MaskScale));
            int targetHeight = Math.Max(1, (int)MathF.Ceiling(map.Height / MaskScale));
            if (fogMask == null || maskBytes == null || maskWidth != targetWidth || maskHeight != targetHeight)
            {
                fogMask?.Dispose();
                maskWidth = targetWidth;
                maskHeight = targetHeight;
                fogMask = new Bitmap(maskWidth, maskHeight, PixelFormat.Format32bppArgb);
                maskBytes = new byte[maskWidth * maskHeight * 4];
            }

            float outerRadius = Math.Max(1f, radius);
            float coreRadius = outerRadius * (1f - SoftEdge);
            float coreRadiusSq = coreRadius * coreRadius;
            float outerRadiusSq = outerRadius * outerRadius;
            float invFeather = 255f / Math.Max(1f, outerRadius - coreRadius);
            float stepX = map.Width / maskWidth;
            float stepY = map.Height / maskHeight;

            int rowStride = maskWidth * 4;
            for (int my = 0; my < maskHeight; my++)
            {
                float wy = map.Top + (my + 0.5f) * stepY;
                int rowOffset = my * rowStride;
                for (int mx = 0; mx < maskWidth; mx++)
                {
                    float wx = map.Left + (mx + 0.5f) * stepX;
                    float minDistSq = float.MaxValue;
                    for (int k = 0; k < centers.Count; k++)
                    {
                        float dx = wx - centers[k].X;
                        float dy = wy - centers[k].Y;
                        float distSq = dx * dx + dy * dy;
                        if (distSq < minDistSq)
                            minDistSq = distSq;
                    }

                    byte alpha;
                    if (minDistSq <= coreRadiusSq)
                        alpha = 0;
                    else if (minDistSq >= outerRadiusSq)
                        alpha = 255;
                    else
                        alpha = (byte)Math.Clamp((int)((MathF.Sqrt(minDistSq) - coreRadius) * invFeather), 0, 255);

                    maskBytes[rowOffset + mx * 4 + 3] = alpha;
                }
            }

            BitmapData data = fogMask.LockBits(
                new Rectangle(0, 0, maskWidth, maskHeight),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);
            try
            {
                if (data.Stride == rowStride)
                {
                    Marshal.Copy(maskBytes, 0, data.Scan0, maskBytes.Length);
                }
                else
                {
                    for (int my = 0; my < maskHeight; my++)
                        Marshal.Copy(maskBytes, my * rowStride, data.Scan0 + my * data.Stride, rowStride);
                }
            }
            finally
            {
                fogMask.UnlockBits(data);
            }

            GraphicsState saved = g.Save();
            g.SetClip(map);
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(fogMask, map);
            g.Restore(saved);
        }

        /// <summary>Chữ đếm ngược trong lúc xem map.</summary>
        public void DrawPreviewHint(Graphics g, RectangleF map)
        {
            if (State != FogState.Preview) return;

            string text = $"GHI NHỚ BẢN ĐỒ!  {Math.Ceiling(PreviewRemaining):0}";
            using var back = new SolidBrush(Color.FromArgb(190, 5, 1, 15));
            using var border = new Pen(Color.FromArgb(33, 33, 222), 2f);
            SizeF size = g.MeasureString(text, GameFonts.ResultBody);
            var box = new RectangleF(map.Left + (map.Width - size.Width) / 2 - 12, map.Top + 8,
                                     size.Width + 24, size.Height + 8);
            g.FillRectangle(back, box);
            g.DrawRectangle(border, box.X, box.Y, box.Width, box.Height);
            g.DrawString(text, GameFonts.ResultBody, Brushes.Gold, box.Left + 12, box.Top + 4);
        }
    }
}