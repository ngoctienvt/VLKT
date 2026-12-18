using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;

namespace VLKT.World;

/// <summary>
/// Texture model WC3 đã nâng cấp cho chế độ semi-realistic (albedo phóng to + normal/roughness), sinh offline bởi
/// tools/terrain/prepare-semi-realistic-model-textures.py vào data/raw/textures/models-semi.
/// Texture gốc nằm nhúng trong GLB và được nhận diện theo tên ảnh (đường dẫn BLP gốc), nên tra theo cùng một khoá.
/// File DDS đã nén BC1/BC3 sẵn kèm mipmap: nạp thẳng, không nén lại lúc chạy.
/// Texture normal (nửa độ phân giải) chứa normal xy ở RG và roughness ở B; Godot tự dựng z của normal.
/// </summary>
public sealed class ModelTextureUpgrades
{
    private static readonly Regex KeyUnsafeChars = new(@"[^a-z0-9._-]", RegexOptions.Compiled);

    private readonly string _dir;
    private readonly HashSet<string> _available;
    private readonly Dictionary<string, (Texture2D albedo, Texture2D normal)?> _textures = new();
    private readonly Dictionary<(ulong, string), StandardMaterial3D> _materials = new();
    private readonly Stopwatch _loadTimer = new();

    private ModelTextureUpgrades(string dir, HashSet<string> available)
    {
        _dir = dir;
        _available = available;
    }

    /// <summary>Số ảnh có bản nâng cấp trong manifest.</summary>
    public int AvailableCount => _available.Count;
    /// <summary>Số cặp texture đã nạp (mỗi ảnh nạp một lần, dùng chung giữa các model).</summary>
    public int LoadedCount { get; private set; }
    /// <summary>Tổng thời gian đọc và tạo texture từ DDS.</summary>
    public double LoadMilliseconds => _loadTimer.Elapsed.TotalMilliseconds;

    /// <summary>Đọc manifest; null nếu chưa chạy script nâng texture.</summary>
    public static ModelTextureUpgrades? TryLoad(string dir)
    {
        string manifestPath = Path.Combine(dir, "manifest.json");
        if (!File.Exists(manifestPath))
            return null;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
            var keys = new HashSet<string>();
            foreach (var entry in doc.RootElement.GetProperty("images").EnumerateObject())
                keys.Add(entry.Name);
            return new ModelTextureUpgrades(dir, keys);
        }
        catch (Exception ex) when (ex is JsonException or IOException or KeyNotFoundException or InvalidOperationException)
        {
            GD.PushWarning($"[Models] manifest texture model không hợp lệ: {ex.Message}");
            return null;
        }
    }

    /// <summary>Khoá file của một ảnh: cùng quy tắc với image_key() trong script Python.</summary>
    public static string ImageKey(string imageName)
    {
        string key = imageName.Trim().ToLowerInvariant().Replace('\\', '/').Replace("/", "__");
        return KeyUnsafeChars.Replace(key, "_");
    }

    /// <summary>
    /// Bản semi của vật liệu GLB: giữ mọi thiết lập (alpha, cull...) và thay albedo, thêm normal và roughness.
    /// Null nếu ảnh không có bản nâng cấp. Vật liệu được dùng lại khi cùng vật liệu gốc và cùng ảnh.
    /// </summary>
    public StandardMaterial3D? CreateUpgraded(StandardMaterial3D wc3, string imageName)
    {
        string key = ImageKey(imageName);
        if (!_available.Contains(key))
            return null;
        var cacheKey = (wc3.GetInstanceId(), key);
        if (_materials.TryGetValue(cacheKey, out var cached))
            return cached;
        if (LoadTextures(key) is not { } tex)
            return null;

        var semi = (StandardMaterial3D)wc3.Duplicate();
        semi.AlbedoTexture = tex.albedo;
        semi.NormalEnabled = true;
        semi.NormalTexture = tex.normal;
        semi.NormalScale = 1f;
        semi.RoughnessTexture = tex.normal;
        semi.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Blue;
        semi.Roughness = 1f; // roughness cuối = hệ số × kênh B của texture normal
        _materials[cacheKey] = semi;
        return semi;
    }

    private (Texture2D albedo, Texture2D normal)? LoadTextures(string key)
    {
        if (_textures.TryGetValue(key, out var cached))
            return cached;
        _loadTimer.Start();
        var albedo = LoadDds(Path.Combine(_dir, key + "_albedo.dds"));
        var normal = albedo != null ? LoadDds(Path.Combine(_dir, key + "_nrm.dds")) : null;
        _loadTimer.Stop();
        (Texture2D, Texture2D)? result = albedo != null && normal != null ? (albedo, normal) : null;
        _textures[key] = result;
        if (result != null)
            LoadedCount++;
        return result;
    }

    private static Texture2D? LoadDds(string path)
    {
        if (!File.Exists(path))
            return null;
        var img = new Image();
        if (img.LoadDdsFromBuffer(File.ReadAllBytes(path)) != Error.Ok)
        {
            GD.PushWarning($"[Models] Không đọc được {path}");
            return null;
        }
        return ImageTexture.CreateFromImage(img);
    }

    /// <summary>
    /// Tên ảnh albedo của từng vật liệu glTF (theo chỉ số vật liệu), đọc từ JSON chunk của GLB.
    /// Phần tử null = vật liệu không có texture.
    /// </summary>
    public static string?[] ReadMaterialImageNames(string glbPath)
    {
        try
        {
            using var fs = File.OpenRead(glbPath);
            var header = new byte[20];
            if (fs.Read(header, 0, 20) != 20 || BitConverter.ToUInt32(header, 0) != 0x46546C67)
                return Array.Empty<string?>();
            int jsonLen = (int)BitConverter.ToUInt32(header, 12);
            var json = new byte[jsonLen];
            if (fs.Read(json, 0, jsonLen) != jsonLen)
                return Array.Empty<string?>();
            using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(json));
            var root = doc.RootElement;
            if (!root.TryGetProperty("materials", out var mats))
                return Array.Empty<string?>();
            root.TryGetProperty("textures", out var texs);
            root.TryGetProperty("images", out var imgs);
            var names = new string?[mats.GetArrayLength()];
            int i = 0;
            foreach (var m in mats.EnumerateArray())
            {
                names[i++] = m.TryGetProperty("pbrMetallicRoughness", out var pbr)
                             && pbr.TryGetProperty("baseColorTexture", out var bct)
                             && texs.ValueKind == JsonValueKind.Array
                             && texs[bct.GetProperty("index").GetInt32()].TryGetProperty("source", out var src)
                             && imgs.ValueKind == JsonValueKind.Array
                             && imgs[src.GetInt32()].TryGetProperty("name", out var name)
                    ? name.GetString()
                    : null;
            }
            return names;
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException
                                       or IndexOutOfRangeException or KeyNotFoundException)
        {
            GD.PushWarning($"[Models] Không đọc được JSON của {glbPath}: {ex.Message}");
            return Array.Empty<string?>();
        }
    }
}
