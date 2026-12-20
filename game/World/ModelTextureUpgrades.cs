using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace VLKT.World;

/// <summary>
/// Texture model WC3 đã nâng cấp cho chế độ semi-realistic (albedo phóng to + normal/roughness), sinh offline bởi
/// tools/terrain/prepare-semi-realistic-model-textures.py vào data/raw/textures/models-semi.
/// Texture gốc nằm nhúng trong GLB và được nhận diện theo tên ảnh (đường dẫn BLP gốc), nên tra theo cùng một khoá.
/// File DDS đã nén BC1/BC3 sẵn kèm mipmap: luồng nền đọc và giải, luồng chính chỉ đẩy lên GPU vài texture mỗi khung hình.
/// Texture normal (nửa độ phân giải) chứa normal xy ở RG và roughness ở B; Godot tự dựng z của normal.
/// </summary>
public sealed class ModelTextureUpgrades
{
    private static readonly Regex KeyUnsafeChars = new(@"[^a-z0-9._-]", RegexOptions.Compiled);

    /// <summary>Số cặp texture tối đa đẩy lên GPU mỗi khung hình, để khung hình không bị kéo dài khi vào vùng mới.</summary>
    private const int MaxUploadsPerFrame = 6;

    private readonly string _dir;
    private readonly HashSet<string> _available;
    // Chỉ truy cập trên luồng chính:
    private readonly Dictionary<string, (Texture2D albedo, Texture2D normal)?> _textures = new();
    private readonly Dictionary<string, List<StandardMaterial3D>> _waiting = new();
    private readonly Dictionary<(ulong, string), StandardMaterial3D> _materials = new();
    private readonly Stopwatch _uploadTimer = new();
    // Luồng nền đọc file + giải DDS rồi đẩy kết quả vào hàng đợi; luồng chính lấy ra trong ApplyLoaded().
    private readonly ConcurrentQueue<(string key, Image? albedo, Image? normal)> _decoded = new();
    private long _decodeTicks;

    private ModelTextureUpgrades(string dir, HashSet<string> available)
    {
        _dir = dir;
        _available = available;
    }

    /// <summary>Số ảnh có bản nâng cấp trong manifest.</summary>
    public int AvailableCount => _available.Count;
    /// <summary>Số cặp texture đã nạp xong (mỗi ảnh nạp một lần, dùng chung giữa các model).</summary>
    public int LoadedCount { get; private set; }
    /// <summary>Số ảnh đang chờ luồng nền đọc hoặc chờ đẩy lên GPU.</summary>
    public int PendingCount => _waiting.Count;
    /// <summary>Tổng thời gian luồng nền đọc file và giải DDS (không chặn khung hình).</summary>
    public double DecodeMilliseconds => TimeSpan.FromTicks(Interlocked.Read(ref _decodeTicks)).TotalMilliseconds;
    /// <summary>Tổng thời gian luồng chính tạo texture GPU từ ảnh đã giải.</summary>
    public double UploadMilliseconds => _uploadTimer.Elapsed.TotalMilliseconds;
    /// <summary>Thời gian luồng chính dành cho texture nâng cấp trong khung hình tốn nhất.</summary>
    public double MaxUploadMillisecondsPerFrame { get; private set; }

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
    /// Bản semi của vật liệu GLB: giữ mọi thiết lập (alpha, cull...), thay albedo, thêm normal và roughness.
    /// Null nếu ảnh không có bản nâng cấp. Vật liệu được dùng lại khi cùng vật liệu gốc và cùng ảnh.
    /// Texture nạp ở luồng nền: trong lúc chờ, vật liệu semi trông y như bản gốc, rồi được gắn texture khi xong.
    /// </summary>
    public StandardMaterial3D? CreateUpgraded(StandardMaterial3D wc3, string imageName)
    {
        string key = ImageKey(imageName);
        if (!_available.Contains(key))
            return null;
        var cacheKey = (wc3.GetInstanceId(), key);
        if (_materials.TryGetValue(cacheKey, out var cached))
            return cached;
        if (_textures.TryGetValue(key, out var done) && done == null)
            return null; // đã thử nạp và hỏng

        var semi = (StandardMaterial3D)wc3.Duplicate();
        _materials[cacheKey] = semi;
        if (done is { } tex)
        {
            ApplyTextures(semi, tex);
        }
        else if (_waiting.TryGetValue(key, out var list))
        {
            list.Add(semi);
        }
        else
        {
            _waiting[key] = new List<StandardMaterial3D> { semi };
            string dir = _dir;
            Task.Run(() => Decode(dir, key));
        }
        return semi;
    }

    /// <summary>Gọi mỗi khung hình trên luồng chính: đẩy một ít texture đã giải lên GPU và gắn vào vật liệu đang chờ.</summary>
    public void ApplyLoaded()
    {
        if (_decoded.IsEmpty)
            return;
        var frameTimer = Stopwatch.StartNew();
        _uploadTimer.Start();
        for (int i = 0; i < MaxUploadsPerFrame && _decoded.TryDequeue(out var item); i++)
        {
            (Texture2D, Texture2D)? tex = item.albedo != null && item.normal != null
                ? (ImageTexture.CreateFromImage(item.albedo), ImageTexture.CreateFromImage(item.normal))
                : null;
            _textures[item.key] = tex;
            if (tex != null)
                LoadedCount++;
            if (_waiting.Remove(item.key, out var mats) && tex is { } t)
            {
                foreach (var m in mats)
                    ApplyTextures(m, t);
            }
        }
        _uploadTimer.Stop();
        MaxUploadMillisecondsPerFrame = Math.Max(MaxUploadMillisecondsPerFrame, frameTimer.Elapsed.TotalMilliseconds);
    }

    private static void ApplyTextures(StandardMaterial3D semi, (Texture2D albedo, Texture2D normal) tex)
    {
        semi.AlbedoTexture = tex.albedo;
        semi.NormalEnabled = true;
        semi.NormalTexture = tex.normal;
        semi.NormalScale = 1f;
        semi.RoughnessTexture = tex.normal;
        semi.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Blue;
        semi.Roughness = 1f; // roughness cuối = hệ số × kênh B của texture normal
    }

    /// <summary>Chạy trên luồng nền: đọc file và giải DDS thành Image (chưa đụng tới GPU).</summary>
    private void Decode(string dir, string key)
    {
        var timer = Stopwatch.StartNew();
        var albedo = ReadDds(Path.Combine(dir, key + "_albedo.dds"));
        var normal = albedo != null ? ReadDds(Path.Combine(dir, key + "_nrm.dds")) : null;
        Interlocked.Add(ref _decodeTicks, timer.Elapsed.Ticks);
        _decoded.Enqueue((key, albedo, normal));
    }

    private static Image? ReadDds(string path)
    {
        try
        {
            var img = new Image();
            if (img.LoadDdsFromBuffer(File.ReadAllBytes(path)) == Error.Ok)
                return img;
        }
        catch (IOException ex)
        {
            GD.PushWarning($"[Models] Không đọc được {path}: {ex.Message}");
            return null;
        }
        GD.PushWarning($"[Models] DDS hỏng: {path}");
        return null;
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
