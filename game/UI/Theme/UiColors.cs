using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Bảng màu chuẩn của UI. Theme, nameplate, tooltip đều lấy màu từ đây.</summary>
public static class UiColors
{
    // Chữ
    public static readonly Color Text = new(0.92f, 0.94f, 0.90f);
    public static readonly Color TextDim = new(0.62f, 0.70f, 0.68f);
    public static readonly Color Accent = new(1.00f, 0.82f, 0.38f);
    public static readonly Color Good = new(0.45f, 0.92f, 0.52f);
    public static readonly Color Warn = new(1.00f, 0.66f, 0.20f);
    public static readonly Color Error = new(1.00f, 0.40f, 0.36f);
    public static readonly Color Link = new(0.55f, 0.85f, 1.00f);

    // Nền & viền (lấy mẫu từ khung ngọc bích gốc VLKT 2.396)
    public static readonly Color PanelBody = new(24 / 255f, 48 / 255f, 48 / 255f, 0.96f);
    public static readonly Color PanelDark = new(16 / 255f, 34 / 255f, 35 / 255f, 0.97f);
    public static readonly Color PanelHud = new(0.05f, 0.11f, 0.12f, 0.78f);
    public static readonly Color Jade = new(0.33f, 0.66f, 0.58f);
    public static readonly Color JadeDark = new(0.14f, 0.30f, 0.27f);
    public static readonly Color JadeLight = new(0.55f, 0.82f, 0.74f);
    public static readonly Color JadeDeep = new(0.05f, 0.12f, 0.13f, 0.96f);
    public static readonly Color SlotBg = new(0.04f, 0.10f, 0.12f, 0.96f);

    // Nhấn đỏ son (Lực chiến, cảnh báo) & vàng kim
    public static readonly Color Crimson = new(0.84f, 0.21f, 0.16f);
    public static readonly Color CrimsonDark = new(0.38f, 0.06f, 0.05f, 0.88f);
    public static readonly Color GoldBright = new(1.00f, 0.86f, 0.40f);
    public static readonly Color GoldDark = new(0.56f, 0.42f, 0.15f);

    // Phong cách giấy tuyên chỉ & viền gỗ (Bang Hội)
    public static readonly Color Parchment = new(0.94f, 0.89f, 0.79f, 0.98f);
    public static readonly Color ParchmentDark = new(0.87f, 0.80f, 0.68f, 0.98f);
    public static readonly Color WoodBorder = new(0.45f, 0.29f, 0.16f);
    public static readonly Color WoodHeader = new(0.36f, 0.22f, 0.11f);
    public static readonly Color InkText = new(0.17f, 0.12f, 0.08f);
    public static readonly Color InkDim = new(0.38f, 0.30f, 0.22f);
    public static readonly Color InkRed = new(0.68f, 0.14f, 0.11f);
    public static readonly Color InkBlue = new(0.12f, 0.25f, 0.56f);

    // Thanh sát thương theo ngũ hành: có lợi, trung tính, bất lợi
    public static readonly Color ElementAdvantage = new(0.30f, 0.76f, 0.38f);
    public static readonly Color ElementNeutral = new(0.56f, 0.60f, 0.62f);
    public static readonly Color ElementDisadvantage = new(0.86f, 0.28f, 0.24f);

    // Thanh chỉ số
    public static readonly Color Hp = new(0.84f, 0.16f, 0.14f);
    public static readonly Color Mp = new(0.16f, 0.45f, 0.90f);
    public static readonly Color Exp = new(0.80f, 0.62f, 0.14f);
    public static readonly Color BarBg = new(0.03f, 0.06f, 0.07f, 0.9f);

    // 6 màu phẩm chất: Trắng, Xanh lá, Xanh lam, Tím, Hoàng Kim, Bạch Kim
    public static readonly Color[] Rarity =
    {
        new(0.92f, 0.92f, 0.92f),
        new(0.40f, 0.90f, 0.45f),
        new(0.35f, 0.65f, 1.00f),
        new(0.75f, 0.45f, 1.00f),
        new(1.00f, 0.78f, 0.20f),
        new(0.45f, 0.98f, 0.95f),
    };

    public static Color ForRarity(ItemRarity r) => Rarity[System.Math.Clamp((int)r, 0, Rarity.Length - 1)];

    public static string Hex(Color c) => c.ToHtml(false);
}
