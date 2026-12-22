using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace TrustyBellKoreanPatcher
{
    // 배포 페이지(https://rnrmfdlapdlf.github.io/xbox360-trusty-bell-korean-patcher/)와 같은 느낌의 색과 글꼴.
    // 꽃 핀 풀밭 바탕 + 나무 상단 막대와 건반 띠 + 금테 두른 나무 패널 + 크림색 글씨.
    // 패처에는 게임 데이터를 넣지 않으므로 바탕과 장식은 모두 코드로 그린다.
    internal static class UiTheme
    {
        // 페이지 :root 변수
        public static readonly Color Wood = Color.FromArgb(0x6a, 0x44, 0x22);        // --wood
        public static readonly Color WoodDeep = Color.FromArgb(0x4b, 0x2e, 0x15);    // --wood-2
        public static readonly Color WoodDark = Color.FromArgb(0x2c, 0x19, 0x09);    // --wood-dark
        public static readonly Color Gold = Color.FromArgb(0xd9, 0xb2, 0x5f);        // --gold
        public static readonly Color GoldSoft = Color.FromArgb(0xf2, 0xd7, 0x9a);    // --gold-soft
        public static readonly Color Cream = Color.FromArgb(0xff, 0xf6, 0xe3);       // --cream
        public static readonly Color Paper = Color.FromArgb(0xf7, 0xec, 0xd2);       // --paper
        public static readonly Color Ink = Color.FromArgb(0x2b, 0x1a, 0x0c);         // --ink
        public static readonly Color Flower = Color.FromArgb(0xf7, 0xdc, 0x5a);      // --flower
        public static readonly Color Forest = Color.FromArgb(0x24, 0x58, 0x1e);      // --forest
        public static readonly Color GrassLight = Color.FromArgb(0x96, 0xab, 0x5c);  // --grass-light

        public static readonly Color PageBackground = Color.FromArgb(0x5f, 0x85, 0x30);   // --grass
        public static readonly Color CardBackground = Color.FromArgb(0x56, 0x37, 0x1b);   // 나무 패널 안쪽
        public static readonly Color DropZoneBackground = Color.FromArgb(0x43, 0x29, 0x13);
        public static readonly Color Text = Cream;
        public static readonly Color SubText = Color.FromArgb(0xd8, 0xc3, 0x9c);
        public static readonly Color Heading = GoldSoft;
        public static readonly Color Accent = Color.FromArgb(0xf2, 0xc3, 0x5c);           // --accent
        public static readonly Color Ready = Color.FromArgb(0xb9, 0xe0, 0x6c);
        public static readonly Color Missing = Color.FromArgb(0xff, 0xa8, 0x8c);

        private static PrivateFontCollection titleFonts;

        // 배포 페이지 제목 글꼴(경기천년제목)과 같은 Assets\Fonts\title_Medium.ttf를 쓴다.
        public static void LoadTitleFont(string fontPath)
        {
            if (titleFonts != null || !File.Exists(fontPath))
            {
                return;
            }

            try
            {
                PrivateFontCollection fonts = new PrivateFontCollection();
                fonts.AddFontFile(fontPath);
                if (fonts.Families.Length > 0)
                {
                    titleFonts = fonts;
                }
            }
            catch
            {
                titleFonts = null;
            }
        }

        public static Font TitleFont(float size)
        {
            if (titleFonts != null)
            {
                return new Font(titleFonts.Families[0], size, FontStyle.Regular, GraphicsUnit.Point);
            }

            return new Font("Malgun Gothic", size, FontStyle.Bold, GraphicsUnit.Point);
        }

        public static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
        {
            float diameter = Math.Min(radius * 2F, Math.Min(bounds.Width, bounds.Height));
            GraphicsPath path = new GraphicsPath();
            if (diameter <= 0F)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180F, 90F);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270F, 90F);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0F, 90F);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90F, 90F);
            path.CloseFigure();
            return path;
        }

        // 제목 글꼴은 힌팅을 쓰면 획이 깨져 보여서, 격자 맞춤 없이 부드럽게만 그린다.
        public static void PrepareGraphics(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        public static Color Mix(Color from, Color to, float amount)
        {
            return Color.FromArgb(
                (int)(from.R + (to.R - from.R) * amount),
                (int)(from.G + (to.G - from.G) * amount),
                (int)(from.B + (to.B - from.B) * amount));
        }

        public static Color Gray(Color color)
        {
            int l = (color.R * 30 + color.G * 59 + color.B * 11) / 100;
            return Mix(color, Color.FromArgb(l, l, l), 0.75F);
        }

        // 창 전체를 하나의 풀밭 그림으로 보고, 컨트롤이 놓인 자리의 부분만 그린다.
        // 둥근 카드와 버튼의 모서리 바깥이 바탕과 이어져 보이게 하려는 것이다.
        public static void PaintBackdrop(Graphics g, Control control)
        {
            Form form = control.FindForm();
            if (form == null || form.ClientSize.Width <= 0 || form.ClientSize.Height <= 0)
            {
                g.Clear(PageBackground);
                return;
            }

            Point origin = form.PointToClient(control.PointToScreen(Point.Empty));
            GraphicsState state = g.Save();
            g.TranslateTransform(-origin.X, -origin.Y);
            PaintMeadow(g, form.ClientSize);
            g.Restore(state);
        }

        private static void PaintMeadow(Graphics g, Size size)
        {
            Rectangle all = new Rectangle(0, 0, size.Width, size.Height);
            using (LinearGradientBrush grass = new LinearGradientBrush(all, GrassLight, Forest, LinearGradientMode.Vertical))
            {
                ColorBlend blend = new ColorBlend();
                blend.Colors = new Color[] { GrassLight, PageBackground, Forest };
                blend.Positions = new float[] { 0F, 0.45F, 1F };
                grass.InterpolationColors = blend;
                g.FillRectangle(grass, all);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            Random random = new Random(1849);   // 항상 같은 자리에 피도록 고정
            for (int i = 0; i < 420; i++)
            {
                float x = random.Next(4000) % Math.Max(1, size.Width);
                float y = random.Next(4000) % Math.Max(1, size.Height);
                int kind = random.Next(10);
                float scale = 0.55F + 0.75F * y / size.Height;   // 아래쪽(가까운 쪽) 꽃이 더 크다
                RectangleF area = new RectangleF(x - 12F, y - 12F, 24F, 24F);
                if (!g.IsVisible(area))
                {
                    continue;
                }

                if (kind == 0)
                {
                    DrawCosmos(g, x, y, 6.5F * scale);
                }
                else
                {
                    DrawPetalDot(g, x, y, 2.6F * scale, kind < 6 ? Flower : Color.FromArgb(0xf0, 0x9a, 0x4a));
                }
            }
        }

        private static void DrawPetalDot(Graphics g, float x, float y, float radius, Color color)
        {
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(190, color)))
            {
                g.FillEllipse(brush, x - radius, y - radius * 0.7F, radius * 2F, radius * 1.4F);
            }
        }

        // 배포 페이지 풀숲에 핀 흰 코스모스
        private static void DrawCosmos(Graphics g, float x, float y, float radius)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(x, y);
            g.ScaleTransform(1F, 0.75F);
            using (SolidBrush petal = new SolidBrush(Color.FromArgb(235, 255, 253, 246)))
            using (SolidBrush center = new SolidBrush(Color.FromArgb(0xec, 0xc1, 0x3a)))
            {
                for (int i = 0; i < 8; i++)
                {
                    g.FillEllipse(petal, radius * 0.15F, -radius * 0.27F, radius * 0.9F, radius * 0.54F);
                    g.RotateTransform(45F);
                }

                g.FillEllipse(center, -radius * 0.28F, -radius * 0.28F, radius * 0.56F, radius * 0.56F);
            }

            g.Restore(state);
        }

        // 나무 상단 막대
        public static void DrawWoodBar(Graphics g, Rectangle bar)
        {
            using (LinearGradientBrush wood = new LinearGradientBrush(bar, Wood, WoodDeep, LinearGradientMode.Vertical))
            {
                g.FillRectangle(wood, bar);
            }
        }

        // 상단 막대 아래의 피아노 건반 띠 (배포 페이지의 .keys)
        public static void DrawPianoKeys(Graphics g, Rectangle band)
        {
            const int whiteWidth = 20;
            using (SolidBrush white = new SolidBrush(Color.FromArgb(0xff, 0xfa, 0xf0)))
            using (SolidBrush black = new SolidBrush(Color.FromArgb(0x1a, 0x14, 0x10)))
            using (SolidBrush gap = new SolidBrush(Color.FromArgb(0x8c, 0x7a, 0x62)))
            using (SolidBrush gold = new SolidBrush(Gold))
            {
                g.FillRectangle(white, band);
                for (int i = 0; i * whiteWidth < band.Width; i++)
                {
                    int x = band.Left + i * whiteWidth;
                    g.FillRectangle(gap, x + whiteWidth - 1, band.Top, 1, band.Height);

                    // 한 옥타브(흰건반 7개)에서 미·시 뒤에는 검은건반이 없다.
                    int note = i % 7;
                    if (note != 2 && note != 6)
                    {
                        g.FillRectangle(black, x + whiteWidth - 6, band.Top, 11, band.Height * 6 / 10);
                    }
                }

                g.FillRectangle(gold, band.Left, band.Top, band.Width, 2);
                g.FillRectangle(gold, band.Left, band.Bottom - 2, band.Width, 2);
            }
        }
    }

    // 본문 바탕: 창 전체로 이어지는 풀밭.
    internal sealed class MeadowLayout : TableLayoutPanel
    {
        public MeadowLayout()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            UiTheme.PaintBackdrop(e.Graphics, this);
        }
    }

    // 금테를 두른 나무 패널 (배포 페이지 .panel). 로그 창은 같은 테두리에 종이색 안쪽을 쓴다 (.notes).
    internal sealed class CardPanel : Panel
    {
        private const float Radius = 10F;
        private const int ShadowDepth = 5;

        public CardPanel(Color fillColor)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = fillColor;
            Padding = new Padding(16, 14, 16, 16 + ShadowDepth);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            UiTheme.PaintBackdrop(e.Graphics, this);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF card = new RectangleF(1F, 1F, Width - 3F, Height - 3F - ShadowDepth);
            RectangleF shadow = card;
            shadow.Offset(0F, ShadowDepth);
            using (GraphicsPath shadowPath = UiTheme.RoundedRectangle(shadow, Radius))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
            {
                e.Graphics.FillPath(shadowBrush, shadowPath);
            }

            // 금색 테두리 → 짙은 나무 선 → 옅은 금색 안쪽 선
            FillRounded(e.Graphics, card, Radius, UiTheme.Gold);
            FillRounded(e.Graphics, RectangleF.Inflate(card, -2F, -2F), Radius - 2F, UiTheme.WoodDark);
            FillRounded(e.Graphics, RectangleF.Inflate(card, -4F, -4F), Radius - 4F, UiTheme.Mix(BackColor, UiTheme.GoldSoft, 0.35F));
            FillRounded(e.Graphics, RectangleF.Inflate(card, -5.5F, -5.5F), Radius - 5F, BackColor);
        }

        private static void FillRounded(Graphics g, RectangleF bounds, float radius, Color color)
        {
            using (GraphicsPath path = UiTheme.RoundedRectangle(bounds, radius))
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
        }
    }

    // 상단 막대 왼쪽의 아이콘 + "트러스티 벨 한글패치" + 버전 (배포 페이지 logo-mini).
    internal sealed class BrandTitle : Control
    {
        private readonly Image icon;
        private readonly Font versionFont;

        public BrandTitle(string title, string version, Image icon)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = title;
            Version = version;
            this.icon = icon;
            Font = UiTheme.TitleFont(17F);
            versionFont = UiTheme.TitleFont(10.5F);
            ForeColor = UiTheme.GoldSoft;
        }

        public string Version { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                versionFont.Dispose();
                if (icon != null)
                {
                    icon.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            UiTheme.DrawWoodBar(e.Graphics, new Rectangle(0, -Top, Width, Parent.ClientSize.Height - Parent.Padding.Bottom));
            UiTheme.PrepareGraphics(e.Graphics);

            float x = 0F;
            if (icon != null)
            {
                float iconHeight = 32F;
                float iconWidth = iconHeight * icon.Width / icon.Height;
                e.Graphics.DrawImage(icon, new RectangleF(x, (Height - iconHeight) / 2F, iconWidth, iconHeight));
                x += iconWidth + 10F;
            }

            SizeF titleSize = e.Graphics.MeasureString(Text, Font);
            float titleTop = (Height - titleSize.Height) / 2F;
            using (SolidBrush titleBrush = new SolidBrush(ForeColor))
            {
                e.Graphics.DrawString(Text, Font, titleBrush, x, titleTop);
            }

            if (!String.IsNullOrEmpty(Version))
            {
                // 버전은 제목 글자 아래쪽 줄에 맞춰 작게 붙인다.
                SizeF versionSize = e.Graphics.MeasureString(Version, versionFont);
                float versionTop = titleTop + titleSize.Height - versionSize.Height - 3F;
                using (SolidBrush versionBrush = new SolidBrush(UiTheme.SubText))
                {
                    e.Graphics.DrawString(Version, versionFont, versionBrush, x + titleSize.Width + 2F, versionTop);
                }
            }
        }
    }

    // 옵션 카드 안의 소제목. 첫 소제목이 아니면 위에 구분선을 긋는다.
    internal sealed class SectionLabel : Control
    {
        public const int DividerSpace = 14;

        public SectionLabel(string text, bool drawDivider)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = text;
            DrawDivider = drawDivider;
            Font = UiTheme.TitleFont(11.5F);
            ForeColor = UiTheme.Heading;
            BackColor = UiTheme.CardBackground;
        }

        public bool DrawDivider { get; private set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            float textTop = 0F;
            if (DrawDivider)
            {
                float lineY = DividerSpace / 2F;
                using (Pen divider = new Pen(UiTheme.Mix(UiTheme.CardBackground, UiTheme.Gold, 0.6F), 2F))
                {
                    divider.DashStyle = DashStyle.Dot;
                    e.Graphics.DrawLine(divider, 0F, lineY, Width, lineY);
                }
                textTop = DividerSpace;
            }

            RectangleF textBounds = new RectangleF(0F, textTop, Width, Height - textTop);
            using (StringFormat format = PillLabel.CreateCenteredFormat())
            using (SolidBrush brush = new SolidBrush(ForeColor))
            {
                format.Alignment = StringAlignment.Near;
                e.Graphics.DrawString(Text, Font, brush, textBounds, format);
            }
        }
    }

    // 카드 머리에 붙는 금색 띠 제목 (배포 페이지의 금색 번호표와 같은 색).
    internal sealed class PillLabel : Control
    {
        public PillLabel(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = text;
            Font = UiTheme.TitleFont(12F);
            ForeColor = UiTheme.Ink;
            BackColor = UiTheme.CardBackground;
            Height = 34;
            Dock = DockStyle.Top;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF bounds = new RectangleF(0F, 0F, Width - 1F, Height - 1F);
            using (GraphicsPath path = UiTheme.RoundedRectangle(bounds, 8F))
            using (LinearGradientBrush brush = new LinearGradientBrush(bounds, UiTheme.GoldSoft, UiTheme.Gold, LinearGradientMode.Vertical))
            {
                e.Graphics.FillPath(brush, path);
            }

            using (StringFormat format = CreateCenteredFormat())
            using (SolidBrush textBrush = new SolidBrush(ForeColor))
            {
                e.Graphics.DrawString(Text, Font, textBrush, bounds, format);
            }
        }

        internal static StringFormat CreateCenteredFormat()
        {
            StringFormat format = new StringFormat();
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;
            format.Trimming = StringTrimming.EllipsisCharacter;
            format.FormatFlags = StringFormatFlags.NoWrap;
            return format;
        }
    }

    internal enum XboxButtonBadge
    {
        A,
        B,
        X,
        Y
    }

    // 금테 두른 나무 버튼 + 게임패드 배지 (배포 페이지 .pad-btn). 상단 막대에서는 배지와 글자만 그린다 (.btn-b).
    internal sealed class XboxButton : Control
    {
        private bool hovering;
        private bool pressing;

        public XboxButton(string text, XboxButtonBadge badge, float fontSize, bool onTopBar)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
            Text = text;
            Badge = badge;
            OnTopBar = onTopBar;
            Font = UiTheme.TitleFont(fontSize);
            ForeColor = UiTheme.Cream;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public XboxButtonBadge Badge { get; private set; }
        public bool OnTopBar { get; private set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovering = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovering = false;
            pressing = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                pressing = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            pressing = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space))
            {
                OnClick(EventArgs.Empty);
            }
            base.OnKeyUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float lift = hovering && Enabled && !pressing ? -1.5F : 0F;
            float badgeSize;
            if (OnTopBar)
            {
                UiTheme.DrawWoodBar(g, new Rectangle(0, -Top, Width, Parent.ClientSize.Height - Parent.Padding.Bottom));
                UiTheme.PrepareGraphics(g);
                badgeSize = Math.Min(Height - 6F, 30F);
            }
            else
            {
                UiTheme.PaintBackdrop(g, this);
                UiTheme.PrepareGraphics(g);
                PaintWoodPlate(g, new RectangleF(1F, 2F + lift, Width - 3F, Height - 9F));
                badgeSize = 34F;
            }

            // 배지와 글자를 한 덩어리로 보고 가운데에 놓는다.
            const float gap = 6F;
            float centerY = OnTopBar ? Height / 2F + lift : 2F + lift + (Height - 9F) / 2F;
            SizeF textSize = g.MeasureString(Text, Font);
            float left = (Width - badgeSize - gap - textSize.Width) / 2F;
            DrawBadge(g, new RectangleF(left, centerY - badgeSize / 2F, badgeSize, badgeSize), Badge, Enabled);

            Color textColor = Enabled ? ForeColor : UiTheme.Mix(ForeColor, UiTheme.WoodDeep, 0.45F);
            using (SolidBrush textBrush = new SolidBrush(textColor))
            {
                g.DrawString(Text, Font, textBrush, left + badgeSize + gap, centerY - textSize.Height / 2F + 1.5F);
            }

            if (Focused && Enabled)
            {
                using (Pen focus = new Pen(UiTheme.Accent, 1.5F))
                {
                    focus.DashStyle = DashStyle.Dot;
                    float inset = OnTopBar ? 1F : 7F;
                    g.DrawRectangle(focus, inset, inset, Width - inset * 2F - 1F, Height - inset * 2F - (OnTopBar ? 1F : 6F));
                }
            }
        }

        private void PaintWoodPlate(Graphics g, RectangleF body)
        {
            const float radius = 10F;
            bool lifted = hovering && Enabled && !pressing;
            RectangleF shadow = body;
            shadow.Offset(0F, lifted ? 5F : 3.5F);
            Color top = lifted ? UiTheme.Mix(UiTheme.Wood, UiTheme.Gold, 0.3F) : Color.FromArgb(0x7a, 0x4f, 0x28);
            Color bottom = lifted ? UiTheme.WoodDeep : UiTheme.WoodDark;
            Color edge = UiTheme.Gold;
            if (!Enabled)
            {
                top = UiTheme.WoodDeep;
                edge = UiTheme.Mix(UiTheme.Gold, UiTheme.WoodDeep, 0.5F);
            }

            using (GraphicsPath shadowPath = UiTheme.RoundedRectangle(shadow, radius))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
            {
                g.FillPath(shadowBrush, shadowPath);
            }

            using (GraphicsPath edgePath = UiTheme.RoundedRectangle(body, radius))
            using (SolidBrush edgeBrush = new SolidBrush(edge))
            {
                g.FillPath(edgeBrush, edgePath);
            }

            RectangleF inner = RectangleF.Inflate(body, -2F, -2F);
            using (GraphicsPath innerPath = UiTheme.RoundedRectangle(inner, radius - 2F))
            using (LinearGradientBrush wood = new LinearGradientBrush(inner, top, bottom, LinearGradientMode.Vertical))
            using (Pen line = new Pen(Color.FromArgb(64, UiTheme.GoldSoft), 1.5F))
            {
                g.FillPath(wood, innerPath);
                using (GraphicsPath linePath = UiTheme.RoundedRectangle(RectangleF.Inflate(inner, -1F, -1F), radius - 3F))
                {
                    g.DrawPath(line, linePath);
                }
            }
        }

        // 검은 테두리 + 위가 밝은 광택 + 짙은 아래쪽 + 흰 글자의 둥근 배지 (배포 페이지의 A/B 버튼).
        internal static void DrawBadge(Graphics graphics, RectangleF bounds, XboxButtonBadge badge, bool enabled)
        {
            Color color = BadgeColor(badge);
            if (!enabled)
            {
                color = UiTheme.Gray(color);
            }

            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
            {
                RectangleF s = bounds;
                s.Offset(0F, 1.5F);
                graphics.FillEllipse(shadow, s);
            }

            using (SolidBrush rim = new SolidBrush(Color.FromArgb(0x1c, 0x14, 0x0c)))
            {
                graphics.FillEllipse(rim, bounds);
            }

            RectangleF inner = RectangleF.Inflate(bounds, -2.2F, -2.2F);
            using (LinearGradientBrush fill = new LinearGradientBrush(inner, UiTheme.Mix(color, Color.White, 0.25F), UiTheme.Mix(color, Color.Black, 0.45F), LinearGradientMode.Vertical))
            {
                graphics.FillEllipse(fill, inner);
            }

            RectangleF gloss = new RectangleF(inner.Left + inner.Width * 0.18F, inner.Top + inner.Height * 0.06F, inner.Width * 0.64F, inner.Height * 0.42F);
            using (LinearGradientBrush shine = new LinearGradientBrush(gloss, Color.FromArgb(170, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
            {
                graphics.FillEllipse(shine, gloss);
            }

            using (Font letterFont = new Font("Segoe UI", bounds.Height * 0.46F, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat format = PillLabel.CreateCenteredFormat())
            using (SolidBrush outline = new SolidBrush(UiTheme.Mix(color, Color.Black, 0.55F)))
            using (SolidBrush letterBrush = new SolidBrush(Color.White))
            {
                RectangleF letterBounds = inner;
                letterBounds.Offset(0F, 0.5F);
                foreach (PointF d in new[] { new PointF(-1F, 0F), new PointF(1F, 0F), new PointF(0F, -1F), new PointF(0F, 1F) })
                {
                    RectangleF o = letterBounds;
                    o.Offset(d);
                    graphics.DrawString(badge.ToString(), letterFont, outline, o, format);
                }
                graphics.DrawString(badge.ToString(), letterFont, letterBrush, letterBounds, format);
            }
        }

        private static Color BadgeColor(XboxButtonBadge badge)
        {
            switch (badge)
            {
                case XboxButtonBadge.B:
                    return Color.FromArgb(214, 40, 33);
                case XboxButtonBadge.X:
                    return Color.FromArgb(40, 112, 214);
                case XboxButtonBadge.Y:
                    return Color.FromArgb(232, 172, 20);
                default:
                    return Color.FromArgb(86, 176, 44);
            }
        }
    }

    // 꽃빛 노랑으로 차오르는 둥근 진행 막대 (금색 테두리).
    internal sealed class ThemedProgressBar : Control
    {
        private int minimum;
        private int maximum = 100;
        private int value;

        public ThemedProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        public int Minimum
        {
            get { return minimum; }
            set { minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return maximum; }
            set { maximum = value; Invalidate(); }
        }

        public int Value
        {
            get { return value; }
            set
            {
                this.value = Math.Max(minimum, Math.Min(maximum, value));
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            UiTheme.PaintBackdrop(e.Graphics, this);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF track = new RectangleF(1F, 3F, Width - 3F, Height - 7F);
            float radius = track.Height / 2F;
            using (GraphicsPath trackPath = UiTheme.RoundedRectangle(track, radius))
            using (SolidBrush trackBrush = new SolidBrush(UiTheme.WoodDark))
            {
                e.Graphics.FillPath(trackBrush, trackPath);
            }

            int range = Math.Max(1, maximum - minimum);
            float ratio = (value - minimum) / (float)range;
            if (ratio > 0F)
            {
                RectangleF fill = RectangleF.Inflate(track, -3F, -3F);
                fill.Width = Math.Max(fill.Height, fill.Width * ratio);
                using (GraphicsPath fillPath = UiTheme.RoundedRectangle(fill, fill.Height / 2F))
                using (LinearGradientBrush fillBrush = new LinearGradientBrush(fill, UiTheme.Flower, UiTheme.Accent, LinearGradientMode.Vertical))
                {
                    e.Graphics.FillPath(fillBrush, fillPath);
                }
            }

            using (GraphicsPath borderPath = UiTheme.RoundedRectangle(track, radius))
            using (Pen border = new Pen(UiTheme.Gold, 2F))
            {
                e.Graphics.DrawPath(border, borderPath);
            }
        }
    }

    // 파일을 끌어다 놓는 점선 영역.
    internal sealed class DropZone : Control
    {
        private readonly Font hintFont;

        public DropZone(string title, string hint)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = title;
            Hint = hint;
            Font = UiTheme.TitleFont(13F);
            hintFont = new Font("Malgun Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = UiTheme.CardBackground;
            Cursor = Cursors.Hand;
        }

        public string Hint { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                hintFont.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF zone = new RectangleF(1F, 1F, Width - 3F, Height - 3F);
            using (GraphicsPath path = UiTheme.RoundedRectangle(zone, 10F))
            using (SolidBrush fill = new SolidBrush(UiTheme.DropZoneBackground))
            using (Pen border = new Pen(UiTheme.Gold, 2F))
            {
                border.DashStyle = DashStyle.Dash;
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            }

            // 제목과 안내 문구를 한 덩어리로 보고 세로 가운데에 놓는다.
            const float gap = 8F;
            float titleHeight = e.Graphics.MeasureString(Text, Font).Height;
            float hintHeight = e.Graphics.MeasureString(Hint, hintFont).Height;
            float top = zone.Top + (zone.Height - titleHeight - gap - hintHeight) / 2F;
            RectangleF titleBounds = new RectangleF(zone.Left + 8F, top, zone.Width - 16F, titleHeight);
            RectangleF hintBounds = new RectangleF(zone.Left + 8F, top + titleHeight + gap, zone.Width - 16F, hintHeight);
            using (StringFormat format = PillLabel.CreateCenteredFormat())
            using (SolidBrush titleBrush = new SolidBrush(UiTheme.GoldSoft))
            using (SolidBrush hintBrush = new SolidBrush(UiTheme.SubText))
            {
                e.Graphics.DrawString(Text, Font, titleBrush, titleBounds, format);
                e.Graphics.DrawString(Hint, hintFont, hintBrush, hintBounds, format);
            }
        }
    }
}
